using System;
using System.Threading;
using System.Threading.Tasks;
using Domain.Common;
using Domain.Users;

namespace Application.Users;

public interface IUserRepository
{
    Task<User?> GetByIdAsync(
        Guid id,
        CancellationToken cancellationToken = default);

    Task<User?> GetByUsernameAsync(
        string username,
        CancellationToken cancellationToken = default);

    Task<Result> AddAsync(
        User user,
        CancellationToken cancellationToken = default);

    Task<Result> UpdateAsync(
        User user,
        CancellationToken cancellationToken = default);

    Task<Result> TryDeactivateAsync(
        Guid actorId,
        Guid targetUserId,
        CancellationToken cancellationToken = default);
}
