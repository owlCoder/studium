using Domain.Academic;

namespace Application.Academic;

/// <summary>
/// Arhiviranje izvođenja (ST-004). Pravilo (samo Završeno, jednom) proverava domen,
/// a handler pronalazi izvođenje i čuva ga samo ako je arhiviranje uspelo.
/// </summary>
public sealed class ArchiveCourseOfferingHandler
{
    private readonly ICourseOfferingRepository _offerings;

    public ArchiveCourseOfferingHandler(ICourseOfferingRepository offerings)
    {
        _offerings = offerings;
    }

    public async Task<OfferingResult> HandleAsync(
        ArchiveCourseOfferingCommand command,
        CancellationToken cancellationToken = default)
    {
        var offering = await _offerings.GetByIdAsync(command.OfferingId, cancellationToken);
        if (offering is null)
        {
            return OfferingResult.Failure("Izvođenje ne postoji.");
        }

        var result = offering.Archive();
        if (!result.IsSuccess)
        {
            return result;
        }

        if (!await _offerings.UpdateAsync(offering, cancellationToken))
        {
            return OfferingResult.Failure("Izvođenje ne postoji.");
        }

        return OfferingResult.Success();
    }
}
