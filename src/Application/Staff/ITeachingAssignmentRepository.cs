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

    /// <summary>
    /// Zamjena u jednom koraku: staro angažovanje se označava kao uklonjeno, a novi odgovorni se upisuje.
    /// Ako angažovanje novog odgovornog već postoji (isti Id), mijenja mu se uloga; inače se dodaje.
    /// Uspiju oba upisa ili nijedan. Vraća false ako je neko od angažovanja u međuvremenu promijenjeno.
    /// </summary>
    Task<bool> ReplaceAsync(TeachingAssignment removed, TeachingAssignment newResponsible, CancellationToken cancellationToken = default);
}
