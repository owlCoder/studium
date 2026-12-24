using Application.Access;
using Domain.Common;

namespace Application.Academic;

/// <summary>
/// ST-004: stanje i arhiviranost traženih izvođenja (veb ulaz nad ugovorom IOfferingStatusReader).
/// Vidi ga samo administrator. Greške vraća kroz Result, ne baca izuzetke i ne vraća null:
/// izvođenje koje ne postoji jednostavno nije u listi.
/// </summary>
public sealed class GetOfferingStatusesHandler
{
    public const int MaxOfferingsPerRequest = 100;

    private readonly IOfferingStatusReader _statuses;

    public GetOfferingStatusesHandler(IOfferingStatusReader statuses)
    {
        _statuses = statuses;
    }

    public async Task<Result<IReadOnlyList<OfferingStatus>>> HandleAsync(
        GetOfferingStatusesQuery query,
        CancellationToken cancellationToken = default)
    {
        if (!query.RequestedBy.IsValid)
        {
            return Result<IReadOnlyList<OfferingStatus>>.Failure("Korisnik nije prijavljen.");
        }

        if (query.RequestedBy.Role != UserRole.Administrator)
        {
            return Result<IReadOnlyList<OfferingStatus>>.Failure(
                "Samo administrator može videti stanje izvođenja.");
        }

        if (query.OfferingIds.Count == 0)
        {
            return Result<IReadOnlyList<OfferingStatus>>.Failure(
                "Navedite bar jedno izvođenje.");
        }

        if (query.OfferingIds.Contains(Guid.Empty))
        {
            return Result<IReadOnlyList<OfferingStatus>>.Failure(
                "Identifikator izvođenja nije ispravan.");
        }

        var distinctIds = query.OfferingIds.Distinct().ToList();
        if (distinctIds.Count > MaxOfferingsPerRequest)
        {
            return Result<IReadOnlyList<OfferingStatus>>.Failure(
                $"Najviše {MaxOfferingsPerRequest} izvođenja po zahtevu.");
        }

        var statuses = await _statuses.ListStatusesAsync(distinctIds, cancellationToken);

        return Result<IReadOnlyList<OfferingStatus>>.Success(statuses);
    }
}
