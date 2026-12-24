using Application.Identity;
using Application.Users;
using Domain.Common;
using Domain.Users;

namespace Infrastructure.Identity;

public sealed class JsonAccountStatusReader : IAccountStatusReader
{
    private readonly string _path;
    private readonly IUserRepository _users;

    public JsonAccountStatusReader(string path, IUserRepository users)
    {
        _path = path;
        _users = users;
    }

    public Result Activate(Guid userId)
    {
        return SetActive(userId, true);
    }

    public Result Deactivate(Guid userId)
    {
        return SetActive(userId, false);
    }

    public async Task<bool> IsActiveAsync(
        Guid userId,
        CancellationToken cancellationToken = default)
    {
        if (cancellationToken.IsCancellationRequested)
        {
            return false;
        }

        if (await _users.GetByIdAsync(userId, cancellationToken) is User user)
        {
            return user.IsActivated && user.IsActive;
        }

        return IdentityJsonFile.Read(_path).Accounts.Any(row => row.UserId == userId && row.IsActive);
    }

    private Result SetActive(Guid userId, bool isActive)
    {
        if (userId == Guid.Empty)
        {
            return Result.Failure(SessionErrorCodes.UserRequired);
        }

        var saved = IdentityJsonFile.Change(_path, content =>
        {
            content.Accounts.RemoveAll(row => row.UserId == userId);
            content.Accounts.Add(new IdentityJsonFile.AccountRow { UserId = userId, IsActive = isActive });
        });
        return saved ? Result.Success() : Result.Failure(SessionErrorCodes.StorageUnavailable);
    }
}
