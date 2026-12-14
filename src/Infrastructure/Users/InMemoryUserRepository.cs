using System;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using Application.Users;
using Domain.Users;
using System.Linq;
using Domain.Common;

namespace Infrastructure.Users;

public sealed class InMemoryUserRepository : IUserRepository
{
    private readonly object _gate = new();
    private readonly Dictionary<Guid, User> _usersById = new();
    private readonly Dictionary<string, Guid> _idsByUsername = new();

    public InMemoryUserRepository(IEnumerable<User>? initialUsers = null)
    {
        if (initialUsers == null) { return; }

        foreach (var user in initialUsers)
        {
            AddCore(user);
        }
    }

    public Task<User?> GetByIdAsync(Guid id, CancellationToken cancellationToken = default)
    {
        lock (_gate)
        {
            _usersById.TryGetValue(id, out var user);
            return Task.FromResult(user);
        }
    }

    public Task<User?> GetByUsernameAsync(string username, CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(username))
        {
            return Task.FromResult<User?>(null);
        }

        var normalized = User.NormalizeUsername(username);

        lock (_gate)
        {
            if (_idsByUsername.TryGetValue(normalized, out var id))
            {
                return Task.FromResult<User?>(_usersById[id]);
            }
            return Task.FromResult<User?>(null);
        }
    }

    public Task AddAsync(User user, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(user);

        lock (_gate)
        {
            AddCore(user);
        }

        return Task.CompletedTask;
    }

    public Task UpdateAsync(User user, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(user);

        lock (_gate)
        {
            if (!_usersById.TryGetValue(user.Id, out var existing))
            {
                throw new InvalidOperationException("Korisnik ne postoji.");
            }
            if (_idsByUsername.TryGetValue(user.Username, out var ownerId) && ownerId != user.Id)
            {
                throw new InvalidOperationException("Korisničko ime je već zauzeto.");
            }
            _idsByUsername.Remove(existing.Username);
            _usersById[user.Id] = user;
            _idsByUsername[user.Username] = user.Id;
        }

        return Task.CompletedTask;
    }

    public Task<Result> TryDeactivateAsync(
        Guid actorId,
        Guid targetUserId,
        CancellationToken cancellationToken = default)
    {
        if (cancellationToken.IsCancellationRequested)
        {
            return Task.FromResult(
                Result.Failure(UserErrors.RequestCancelled));
        }

        lock (_gate)
        {
            if (cancellationToken.IsCancellationRequested)
            {
                return Task.FromResult(
                    Result.Failure(UserErrors.RequestCancelled));
            }

            // Provera aktera se namerno ponavlja unutar lock (_gate) bloka radi atomičnosti
            // i sprečavanja race condition-a između provere u AdministratorGuard i same deaktivacije.
            if (actorId == Guid.Empty ||
                !_usersById.TryGetValue(actorId, out var actor))
            {
                return Task.FromResult(
                    Result.Failure(UserErrors.ActorNotAuthenticated));
            }

            if (actor.Role != UserRole.Administrator || !actor.IsActive)
            {
                return Task.FromResult(
                    Result.Failure(UserErrors.ActorNotAuthorized));
            }

            if (targetUserId == Guid.Empty)
            {
                return Task.FromResult(
                    Result.Failure(UserErrors.InvalidTargetUserId));
            }

            if (!_usersById.TryGetValue(targetUserId, out var target))
            {
                return Task.FromResult(
                    Result.Failure(UserErrors.UserNotFound));
            }

            if (target.Status == UserStatus.Inactive)
            {
                return Task.FromResult(
                    Result.Failure(UserErrors.UserAlreadyInactive));
            }

            if (target.Role == UserRole.Administrator && target.IsActive)
            {
                var activeAdministratorCount = _usersById.Values.Count(user =>
                    user.Role == UserRole.Administrator && user.IsActive);

                if (activeAdministratorCount <= 1)
                {
                    return Task.FromResult(
                        Result.Failure(UserErrors.LastActiveAdministrator));
                }
            }

            var deactivationResult = target.TryDeactivate();

            return Task.FromResult(deactivationResult);
        }
    }

    private void AddCore(User user)
    {
        if (_usersById.ContainsKey(user.Id))
        {
            throw new InvalidOperationException("Korisnik sa istim ID-em već postoji.");
        }
        if (_idsByUsername.ContainsKey(user.Username))
        {
            throw new InvalidOperationException("Korisničko ime je već zauzeto.");
        }
        _usersById[user.Id] = user;
        _idsByUsername[user.Username] = user.Id;
    }
}
