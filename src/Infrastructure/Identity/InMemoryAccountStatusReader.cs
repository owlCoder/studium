using System.Collections.Concurrent;
using Application.Identity;
using Application.Users;
using Domain.Common;

namespace Infrastructure.Identity;

/// <summary>
/// Čita status stvarnih korisničkih naloga iz IUserRepository.
/// Za demo identitete koji ne postoje u IUserRepository zadržava
/// postojeću memorijsku evidenciju.
/// </summary>
public sealed class InMemoryAccountStatusReader : IAccountStatusReader
{
    private readonly ConcurrentDictionary<Guid, bool> _isActiveByUser = new();
    private readonly IUserRepository? _users;

    public InMemoryAccountStatusReader(IUserRepository? users = null)
    {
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

        if (_users is not null)
        {
            var user = await _users.GetByIdAsync(userId, cancellationToken);

            if (cancellationToken.IsCancellationRequested)
            {
                return false;
            }

            if (user is not null)
            {
                return user.IsActive;
            }
        }

        return !cancellationToken.IsCancellationRequested &&
            _isActiveByUser.TryGetValue(userId, out var isActive) &&
            isActive;
    }

    private Result SetActive(Guid userId, bool isActive)
    {
        if (userId == Guid.Empty)
        {
            return Result.Failure(SessionErrorCodes.UserRequired);
        }

        _isActiveByUser[userId] = isActive;

        return Result.Success();
    }
}