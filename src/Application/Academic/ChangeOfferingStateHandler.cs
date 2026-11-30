using Domain.Academic;

namespace Application.Academic;

/// <summary>
/// Promena stanja izvođenja (ST-004). Pravila prelaza proverava domen,
/// a handler pronalazi izvođenje i čuva ga samo ako je promena uspela.
/// </summary>
public sealed class ChangeOfferingStateHandler
{
    private readonly ICourseOfferingRepository _offerings;

    public ChangeOfferingStateHandler(ICourseOfferingRepository offerings)
    {
        _offerings = offerings;
    }

    public async Task<OfferingResult> HandleAsync(
        ChangeOfferingStateCommand command,
        CancellationToken cancellationToken = default)
    {
        var offering = await _offerings.GetByIdAsync(command.OfferingId, cancellationToken);
        if (offering is null)
        {
            return OfferingResult.Failure("Izvođenje ne postoji.");
        }

        var result = offering.ChangeState(command.NewState);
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
