using Domain.Academic;

namespace Application.Academic;

/// <summary>
/// Skladište izvođenja predmeta (ST-004). Operacije upisa vraćaju true/false umesto izuzetka.
/// </summary>
public interface ICourseOfferingRepository
{
    Task<bool> ExistsAsync(Guid courseId, Guid academicYearId, CancellationToken cancellationToken = default);
    /// <summary>Izvođenje sa datim Id-jem. Lista je prazna ako ne postoji (nikad null).</summary>
    Task<IReadOnlyList<CourseOffering>> ListByIdAsync(Guid id, CancellationToken cancellationToken = default);
    /// <summary>Sva izvođenja jedne akademske godine. Prazna lista ako ih nema (nikad null).</summary>
    Task<IReadOnlyList<CourseOffering>> ListByYearAsync(Guid academicYearId, CancellationToken cancellationToken = default);
    /// <summary>Izvođenja u zadatom stanju. Arhivirana se uključuju samo ako je includeArchived true. Prazna lista ako ih nema (nikad null).</summary>
    Task<IReadOnlyList<CourseOffering>> ListByStateAsync(OfferingState state, bool includeArchived, CancellationToken cancellationToken = default);
    /// <summary>Upisuje izvođenje ako par (predmet, godina) ne postoji. Vraća false za duplikat.</summary>
    Task<bool> TryAddAsync(CourseOffering offering, CancellationToken cancellationToken = default);

    /// <summary>Čuva izmenjeno izvođenje. Vraća false ako izvođenje ne postoji.</summary>
    Task<bool> UpdateAsync(CourseOffering offering, CancellationToken cancellationToken = default);
}
