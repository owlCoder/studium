using Domain.Enrollments;

namespace Application.CourseEnrollments;

public interface ICourseEnrollmentRepository
{
    /// <summary>
    /// Atomski proverava da student nema aktivno članstvo na izvođenju i tek tada ga dodaje.
    /// Vraća false ako aktivno članstvo već postoji; tada se stanje ne menja.
    /// </summary>
    Task<bool> TryAddActiveEnrollmentAsync(Enrollment enrollment, CancellationToken cancellationToken = default);

    /// <summary>Sva članstva na izvođenju (aktivna i prekinuta), sa datumom upisa i statusom.</summary>
    Task<IReadOnlyList<Enrollment>> GetByOfferingAsync(Guid courseOfferingId, CancellationToken cancellationToken = default);
}
