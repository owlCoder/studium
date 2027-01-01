using Application.Academic;
using Domain.Academic;
using Domain.Courses;

namespace Infrastructure.Academic;

/// <summary>
/// Memorijsko skladište izvođenja (ST-004).
/// Implementira i ugovore za druge timove:
/// - ICourseOfferingLookup (ST-003): da li predmet ima aktivna izvođenja
/// - IOfferingStateReader (ST-006 i ostali): stanje izvođenja
/// - IOfferingStatusReader (ST-007 i ostali): stanje i arhiviranost više izvođenja odjednom
/// Operacije upisa vraćaju true/false umesto izuzetka.
/// </summary>
public sealed class InMemoryCourseOfferingRepository
    : ICourseOfferingRepository, ICourseOfferingLookup, IOfferingStateReader, IOfferingStatusReader
{
    private readonly List<CourseOffering> _offerings = new();
    private readonly object _lock = new();

    public Task<bool> ExistsAsync(Guid courseId, Guid academicYearId, CancellationToken cancellationToken = default)
    {
        lock (_lock)
        {
            var exists = _offerings.Any(o =>
                o.CourseId == courseId && o.AcademicYearId == academicYearId);
            return Task.FromResult(exists);
        }
    }

    public Task<IReadOnlyList<CourseOffering>> ListByIdAsync(Guid id, CancellationToken cancellationToken = default)
    {
        lock (_lock)
        {
            IReadOnlyList<CourseOffering> result = _offerings.Where(o => o.Id == id).ToList();
            return Task.FromResult(result);
        }
    }

    public Task<IReadOnlyList<CourseOffering>> ListByYearAsync(Guid academicYearId, CancellationToken cancellationToken = default)
    {
        lock (_lock)
        {
            IReadOnlyList<CourseOffering> result = _offerings.Where(o => o.AcademicYearId == academicYearId).ToList();
            return Task.FromResult(result);
        }
    }
    public Task<IReadOnlyList<CourseOffering>> ListByStateAsync(OfferingState state, bool includeArchived, CancellationToken cancellationToken = default)
    {
        lock (_lock)
        {
            IReadOnlyList<CourseOffering> result = _offerings
                .Where(o => o.State == state && (includeArchived || !o.IsArchived))
                .ToList();
            return Task.FromResult(result);
        }
    }

    public Task<bool> TryAddAsync(CourseOffering offering, CancellationToken cancellationToken = default)
    {
        lock (_lock)
        {
            if (_offerings.Any(o => o.CourseId == offering.CourseId
                                 && o.AcademicYearId == offering.AcademicYearId))
            {
                return Task.FromResult(false);
            }

            _offerings.Add(offering);
            return Task.FromResult(true);
        }
    }

    // ST-004: čuva izmenjeno izvođenje (promena stanja, arhiviranje). Vraća false ako ne postoji.
    public Task<bool> UpdateAsync(CourseOffering offering, CancellationToken cancellationToken = default)
    {
        lock (_lock)
        {
            var index = _offerings.FindIndex(o => o.Id == offering.Id);
            if (index < 0)
            {
                return Task.FromResult(false);
            }

            _offerings[index] = offering;
            return Task.FromResult(true);
        }
    }

    // ST-003: predmet ima aktivno izvođenje ako je bar jedno izvođenje u stanju Aktivno.
    public bool HasActiveOfferings(Guid courseId)
    {
        lock (_lock)
        {
            return _offerings.Any(o =>
                o.CourseId == courseId && o.State == OfferingState.Active);
        }
    }

    // ST-006 i ostali: stanje izvođenja. Prazna lista ako izvođenje ne postoji (nikad null).
    public Task<IReadOnlyList<OfferingState>> ListStateAsync(Guid offeringId, CancellationToken cancellationToken = default)
    {
        lock (_lock)
        {
            IReadOnlyList<OfferingState> result = _offerings
                .Where(o => o.Id == offeringId)
                .Select(o => o.State)
                .ToList();
            return Task.FromResult(result);
        }
    }


    // ST-007 i ostali: stanje i arhiviranost traženih izvođenja.
    // Nepostojeća izvođenja se preskaču, pa je rezultat uvek lista (nikad null).
    public Task<IReadOnlyList<OfferingStatus>> ListStatusesAsync(
        IReadOnlyCollection<Guid> offeringIds,
        CancellationToken cancellationToken = default)
    {
        lock (_lock)
        {
            IReadOnlyList<OfferingStatus> statuses = _offerings
                .Where(o => offeringIds.Contains(o.Id))
                .Select(o => new OfferingStatus(o.Id, o.State, o.IsArchived))
                .ToList();

            return Task.FromResult(statuses);
        }
    }
}
