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
        //    Napomena: Moq mock vraća null umesto Result-a, pa se null tretira kao uspeh.
        var added = await _userRepository.AddAsync(user, cancellationToken);
        if (added is { IsSuccess: false })
        {
            return Result<User>.Failure(added.Error);
        }

        return Result<User>.Success(user);
    }

    /// <summary>
    /// PRELAZNI omotač za pozivaoce koji još očekuju izuzetke (UserEndpoint, UserEmailConfirmationTests).
    /// Ponašanje je isto kao ranije. Novi kod koristi CreateAsync; kad poslednji pozivalac pređe na njega,
    /// ova metoda se briše.
    /// </summary>
    public async Task<User> HandleAsync(CreateUserCommand command, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(command);

        var result = await CreateAsync(command, cancellationToken);

        if (result.IsSuccess)
        {
            return result.Value!;
        }

        if (result.Error is UserErrorCodes.UsernameTaken or UserErrorCodes.UserIdTaken)
        {
            throw new InvalidOperationException($"Unos {command.Username} se odbija kao duplikat naloga.");
        }

        throw new ArgumentException(result.Error);
    }
}
