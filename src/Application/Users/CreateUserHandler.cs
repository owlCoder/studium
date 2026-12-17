using System;
using System.Threading;
using System.Threading.Tasks;
using Domain.Users;

namespace Application.Users;

public sealed class CreateUserHandler
{
    private readonly IUserRepository _userRepository;

    public CreateUserHandler(IUserRepository userRepository)
    {
        _userRepository = userRepository ?? throw new ArgumentNullException(nameof(userRepository));
    }

    public async Task<User> HandleAsync(CreateUserCommand command, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(command);

        var user = new User(
            Guid.NewGuid(),
            command.FirstName,
            command.LastName,
            command.Username,
            command.Role,
            command.Email
        );

        var existingUser = await _userRepository.GetByUsernameAsync(user.Username, cancellationToken);
        if (existingUser != null)
        {
            throw new InvalidOperationException($"Unos {command.Username} se odbija kao duplikat naloga.");
        }

        await _userRepository.AddAsync(user, cancellationToken);
        return user;
    }
}
