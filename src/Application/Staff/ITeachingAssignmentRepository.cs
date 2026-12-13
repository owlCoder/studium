using Domain.Staff;

namespace Application.Staff;

public interface ITeachingAssignmentRepository
{
    Task<TeachingAssignment?> GetActiveAsync(Guid offeringId, Guid userId, CancellationToken cancellationToken = default);
    Task<IReadOnlyList<TeachingAssignment>> ListActiveByOfferingAsync(Guid offeringId, CancellationToken cancellationToken = default);

    /// <summary>Atomično dodavanje: vraća false ako korisnik već ima aktivno angažovanje na izvođenju.</summary>
    Task<bool> TryAddAsync(TeachingAssignment assignment, CancellationToken cancellationToken = default);

    /// <summary>Vraća false ako angažovanje ne postoji.</summary>
    Task<bool> UpdateAsync(TeachingAssignment assignment, CancellationToken cancellationToken = default);
}
