using System.Collections.Concurrent;
using Application.Identity;
using Domain.Common;

namespace Infrastructure.Identity;

/// <summary>
/// US-7.5: PRIVREMENI memorijski adapter za stanje naloga, dok se ne integriše ST-001.
/// Nalog je aktivan samo ako je izričito aktiviran; nepoznat nalog se tretira kao neaktivan.
/// </summary>
public sealed class InMemoryAccountStatusReader : IAccountStatusReader
{
    private readonly ConcurrentDictionary<Guid, bool> _isActiveByUser = new();

    public Result Activate(Guid userId)
    {
        return SetActive(userId, true);
    }

    public Result Deactivate(Guid userId)
    {
        return SetActive(userId, false);
    }

    public Task<bool> IsActiveAsync(
        Guid userId,
        CancellationToken cancellationToken = default)
    {
        return Task.FromResult(_isActiveByUser.TryGetValue(userId, out var isActive) && isActive);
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
