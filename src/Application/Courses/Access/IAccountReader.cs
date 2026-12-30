using Domain.Common;

namespace Application.Courses.Access;

public interface IAccountReader
{
    /// <summary>Neuspeh ako nalog ne postoji.</summary>
    Task<Result<AccountInfo>> FindByIdAsync(Guid id, CancellationToken cancellationToken = default);
}
