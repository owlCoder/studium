
using System;
using System.Threading;
using System.Threading.Tasks;
using Domain.Users;

namespace Application.Users;

public sealed class CreateUserHandler
{
    private readonly IUserRepository _repository;

    public CreateUserHandler(IUserRepository repository)
    {
        _repository = repository;
    }

    public async Task<Guid> HandleAsync(
        CreateUserCommand command,
        CancellationToken cancellationToken = default)
    {
        var user = new User(
            Guid.NewGuid(),
            command.FirstName,
            command.LastName,
            command.Username,
            command.Role);

        var existingUser = await _repository.GetByUsernameAsync(
            user.Username,
            cancellationToken);

        if (existingUser is not null)
        {
            throw new InvalidOperationException(
                $"Korisničko ime '{user.Username}' je već zauzeto.");
        }

        await _repository.AddAsync(user, cancellationToken);

        return user.Id;
    }
}
