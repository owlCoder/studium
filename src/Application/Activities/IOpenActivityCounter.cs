using Domain.Common;

namespace Application.Activities;

/// <summary>
/// US-7.3: broj otvorenih aktivnosti studenta na jednom izvođenju.
/// Neuspeh (prazan ID, otkazan zahtev) vraća se kao Result sa kodom iz
/// <see cref="OpenActivityErrorCodes"/> i vrednošću 0, bez izuzetka.
/// </summary>
public interface IOpenActivityCounter
{
    Task<Result<int>> CountOpenAsync(Guid studentId, Guid offeringId, CancellationToken cancellationToken = default);
}
