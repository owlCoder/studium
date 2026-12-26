using Domain.Common;
namespace Application.Identity;


public interface ISessionReader
{
    Task<Result<Guid>> FindUserIdAsync(
        string sessionToken,
        CancellationToken cancellationToken = default);
}
