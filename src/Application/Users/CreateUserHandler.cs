using System;
using System.Threading;
using System.Threading.Tasks;
using Domain.Common;
using Domain.Users;

namespace Application.Users;

public sealed class CreateUserHandler
{
    public const string CommandRequiredError = "CommandRequired";

    private readonly IUserRepository _userRepository;

    public CreateUserHandler(IUserRepository userRepository)
    {
        _userRepository = userRepository ?? throw new ArgumentNullException(nameof(userRepository));
    }

    public async Task<Result<User>> CreateAsync(CreateUserCommand command, CancellationToken cancellationToken = default)
    {
        if (command is null)
        {
            return Result<User>.Failure(CommandRequiredError);
        }

        // 1) Validacija (ime, prezime, uloga, korisničko ime, email) obavlja User.Create.
        var created = User.Create(
            Guid.NewGuid(),
            command.FirstName,
            command.LastName,
            command.Username,
            command.Role,
            command.Email);

        if (created.IsFailure)
        {
            return created;
        }

        var user = created.Value!;

        // 2) Provera duplikata po normalizovanom korisničkom imenu.
        var existingUser = await _userRepository.GetByUsernameAsync(user.Username, cancellationToken);
        if (existingUser != null)
        {
            return Result<User>.Failure(UserErrorCodes.UsernameTaken);
        }

        // 3) Upis. Repozitorijum je atomaran i sam vraća Result (UsernameTaken / UserIdTaken).
        var added = await _userRepository.AddAsync(user, cancellationToken);
        if (added.IsFailure)
        {
            return Result<User>.Failure(added.Error);
        }

        return Result<User>.Success(user);
    }

    /// <summary>
    /// PRELAZNI omotač za pozivaoce koji još očekuju izuzetke (UserEndpoint, UserEmailConfirmationTests).
    /// Ponašanje je isto kao ranije: neispravan unos je ArgumentException, a sve ostalo
    /// (duplikat, bilo koja greška repozitorijuma) InvalidOperationException.
    /// Novi kod koristi CreateAsync; kad poslednji pozivalac pređe na njega, ova metoda se briše.
    /// </summary>
    // TODO(ST-001): UserEndpoint (POST /users) i UserEmailConfirmationTests treba da pređu na CreateAsync
    // (UsernameTaken/UserIdTaken -> 409, ostali kodovi iz User.Create -> 400). Posle toga obrisati ovaj omotač.
    public async Task<User> HandleAsync(CreateUserCommand command, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(command);

        var result = await CreateAsync(command, cancellationToken);

        if (result.IsSuccess)
        {
            return result.Value!;
        }

        if (IsInputError(result.Error))
        {
            throw new ArgumentException(result.Error);
        }

        throw new InvalidOperationException($"Unos {command.Username} se odbija kao duplikat naloga.");
    }

    // Kodovi koje vraća User.Create (neispravan unos). Ako User.Create dobije novi kod, dodati ga ovde.
    private static bool IsInputError(string error) =>
        error is CommandRequiredError
            or UserErrorCodes.UserIdRequired
            or UserErrorCodes.FirstNameRequired
            or UserErrorCodes.LastNameRequired
            or UserErrorCodes.UsernameRequired
            or UserErrorCodes.RoleInvalid
            or UserErrorCodes.EmailInvalid;
}
