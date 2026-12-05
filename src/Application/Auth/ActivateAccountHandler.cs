using Application.Sessions;
using Application.Time;
using Application.Users;
using Domain.Users;

namespace Application.Auth;

/// <summary>
/// Slučaj upotrebe "Aktivacija naloga" (ST-002): korisnik preko jednokratnog,
/// vremenski ograničenog tokena postavlja prvu lozinku.
///  1. prazan unos                                   -> InvalidInput
///  2. prekratka lozinka                             -> InvalidPassword
///  3. nepoznat korisnik / loš / istekao / iskorišćen
///     token / deaktiviran nalog                     -> InvalidToken
///  4. sve u redu                                    -> Success (token poništen)
/// </summary>
public sealed class ActivateAccountHandler
{
    // Isto pravilo kao kod promene lozinke (ChangePasswordHandler).
    private const int MinPasswordLength = 8;

    private readonly IAccountActivationRepository _accounts;
    private readonly IPasswordHasher _passwordHasher;
    private readonly ISessionTokenProvider _tokens;
    private readonly IClock _clock;

    public ActivateAccountHandler(
        IAccountActivationRepository accounts,
        IPasswordHasher passwordHasher,
        ISessionTokenProvider tokens,
        IClock clock)
    {
        _accounts = accounts;
        _passwordHasher = passwordHasher;
        _tokens = tokens;
        _clock = clock;
    }

    public async Task<ActivateAccountResult> HandleAsync(ActivateAccountCommand command,
        CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(command.Username) ||
            string.IsNullOrWhiteSpace(command.Token) ||
            string.IsNullOrEmpty(command.Password))
        {
            return ActivateAccountResult.InvalidInput;
        }

        if (command.Password.Length < MinPasswordLength)
        {
            return ActivateAccountResult.InvalidPassword;
        }

        string normalized = User.NormalizeUsername(command.Username);
        User? user = await _accounts.FindByUsernameAsync(normalized, cancellationToken);

        if (user is null)
        {
            return ActivateAccountResult.InvalidToken;
        }

        // Domen odlučuje: postoji li token, da li je istekao, da li je već iskorišćen.
        string tokenHash = _tokens.Hash(command.Token);
        if (!user.HasValidActivationToken(tokenHash, _clock.UtcNow))
        {
            return ActivateAccountResult.InvalidToken;
        }

        // Deaktiviran nalog ne može da koristi zaštićene funkcije, pa ni aktivaciju.
        if (!user.IsActive)
        {
            return ActivateAccountResult.InvalidToken;
        }

        user.CompleteActivation(_passwordHasher.Hash(command.Password));
        await _accounts.SaveAsync(user, cancellationToken);

        return ActivateAccountResult.Success;
    }
}