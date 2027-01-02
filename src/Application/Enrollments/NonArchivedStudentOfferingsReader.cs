using Application.Academic;

namespace Application.Enrollments;

/// <summary>
/// US-7.1: lista izvođenja studenta bez arhiviranih izvođenja.
/// Prvo uzima izvođenja iz JSON čitača, zatim od ST-004 (IOfferingStatusReader) saznaje
/// koja su arhivirana i njih izbacuje. Početna strana i zadaci tako dobijaju već očišćenu listu.
/// Završeno, ali nearhivirano izvođenje i izvođenje koje ST-004 ne poznaje ostaju vidljivi.
/// </summary>
public sealed class NonArchivedStudentOfferingsReader : IStudentOfferingsReader
{
    private readonly IStudentOfferingsReader _inner;
    private readonly IOfferingStatusReader _statuses;

    public NonArchivedStudentOfferingsReader(IStudentOfferingsReader inner, IOfferingStatusReader statuses)
    {
        _inner = inner;
        _statuses = statuses;
    }

    public async Task<IReadOnlyList<EnrolledOfferingDto>> ListActiveForStudentAsync(Guid studentId, CancellationToken cancellationToken = default)
    {
        var offerings = await _inner.ListActiveForStudentAsync(studentId, cancellationToken);
        if (offerings.Count == 0)
        {
            return offerings;
        }

        var statuses = await _statuses.ListStatusesAsync(offerings.Select(offering => offering.OfferingId).ToArray(), cancellationToken);
        var archived = statuses.Where(status => status.IsArchived).Select(status => status.OfferingId).ToHashSet();

        return offerings.Where(offering => !archived.Contains(offering.OfferingId)).ToList();
    }
}
