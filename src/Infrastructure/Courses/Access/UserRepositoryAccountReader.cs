using Application.Courses.Access;
using Application.Users;
using Domain.Common;
using Domain.Users;

namespace Infrastructure.Courses.Access;

/// <summary>
/// ST-003: čita stanje naloga iz zajedničke evidencije korisnika (ST-001).
/// Jedina veza provere pristupa sa tom evidencijom.
/// </summary>
public sealed class UserRepositoryAccountReader : IAccountReader
{
    private readonly IUserRepository _users;

    public UserRepositoryAccountReader(IUserRepository users)
    {
        _users = users;
    }

    public async Task<Result<AccountInfo>> FindByIdAsync(Guid id, CancellationToken cancellationToken = default)
    {
        var user = await _users.GetByIdAsync(id, cancellationToken);

        return user is null
            ? Result<AccountInfo>.Failure(UserErrorCodes.UserNotFound)
            : Result<AccountInfo>.Success(
                new AccountInfo(user.Id, user.Role, user.IsActive, user.IsActivated));
    }
}
