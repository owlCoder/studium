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

        var created = User.Create(
            Guid.NewGuid(),
            command.FirstName,
            command.LastName,
            command.Username,
            command.Role,
            command.Email
        );
        if (!created.IsSuccess || created.Value is null)
        {
      
            throw new ArgumentException(created.Error);
        }
        var user = created.Value;

        var existingUser = await _userRepository.GetByUsernameAsync(user.Username, cancellationToken);
        if (existingUser != null)
        {
            throw new InvalidOperationException($"Unos {command.Username} se odbija kao duplikat naloga.");
        }

        var added = await _userRepository.AddAsync(user, cancellationToken);
        if (added is { IsSuccess: false })
        {
            throw new InvalidOperationException($"Unos {command.Username} se odbija kao duplikat naloga.");
        }
        return user;
    }
}
