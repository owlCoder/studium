using Domain.Users;

namespace Application.Users;

public sealed class SetUserEmailHandler
{
    private readonly IUserRepository _userRepository;

    public SetUserEmailHandler(IUserRepository userRepository)
    {
        _userRepository = userRepository ?? throw new ArgumentNullException(nameof(userRepository));
    }

    public async Task<User> HandleAsync(
        SetUserEmailCommand command,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(command);

        if (command.UserId == Guid.Empty)
        {
            throw new ArgumentException("ID korisnika je obavezan.", nameof(command));
        }

        if (string.IsNullOrWhiteSpace(command.Email))
        {
            throw new ArgumentException("Adresa elektronske pošte je obavezna.", nameof(command));
        }

        var user = await _userRepository.GetByIdAsync(command.UserId, cancellationToken);
        if (user is null)
        {
            throw new KeyNotFoundException("Registrovani korisnik ne postoji.");
        }

        user.UpdateEmail(command.Email);
        await _userRepository.UpdateAsync(user, cancellationToken);

        return user;
    }
}
