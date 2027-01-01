using Application.Access;
using Domain.Academic;
using Domain.Common;

namespace Application.Academic;

/// <summary>
/// ST-004: pretraga izvođenja po stanju. Samo administrator.
/// Greške vraća kroz Result, ne baca izuzetke. Lista nikad nije null.
/// </summary>
public sealed class SearchOfferingsByStateHandler
{
    private readonly ICourseOfferingRepository _offerings;

    public SearchOfferingsByStateHandler(ICourseOfferingRepository offerings)
    {
        _offerings = offerings;
    }

    public async Task<Result<IReadOnlyList<CourseOffering>>> HandleAsync(
        SearchOfferingsByStateQuery query,
        CancellationToken cancellationToken = default)
    {
        if (query is null || query.RequestedBy is null || !query.RequestedBy.IsValid)
        {
            return Result<IReadOnlyList<CourseOffering>>.Failure("Korisnik nije prijavljen.");
        }

        if (query.RequestedBy.Role != UserRole.Administrator)
        {
            return Result<IReadOnlyList<CourseOffering>>.Failure(
                "Samo administrator može pretraživati izvođenja po stanju.");
        }

        if (!Enum.IsDefined(query.State))
        {
            return Result<IReadOnlyList<CourseOffering>>.Failure(
                "Nepoznato stanje izvođenja. Dozvoljena stanja: U pripremi, Aktivno, Završeno.");
        }

        var found = await _offerings.ListByStateAsync(
            query.State, query.IncludeArchived, cancellationToken);

        return Result<IReadOnlyList<CourseOffering>>.Success(found);
    }
}
