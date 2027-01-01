using Application.Access;
using Domain.Common;

namespace Application.Academic;

/// <summary>
/// Promena stanja izvođenja (ST-004). Sme samo administrator (ST-002).
/// Pravila prelaza proverava domen, a handler čuva izvođenje samo ako je promena uspela.
/// </summary>
public sealed class ChangeOfferingStateHandler
{
    private readonly ICourseOfferingRepository _offerings;

    public ChangeOfferingStateHandler(ICourseOfferingRepository offerings)
    {
        _offerings = offerings;
    }

    public async Task<Result> HandleAsync(
        ChangeOfferingStateCommand command,
        CancellationToken cancellationToken = default)
    {
        // ST-002: stanje izvođenja može menjati samo prijavljen administrator.
        if (command.RequestedBy is null || !command.RequestedBy.IsValid)
        {
            return Result.Failure("Korisnik nije prijavljen.");
        }

        if (command.RequestedBy.Role != UserRole.Administrator)
        {
            return Result.Failure("Samo administrator može menjati stanje izvođenja.");
        }

        var found = await _offerings.ListByIdAsync(command.OfferingId, cancellationToken);
        if (found.Count == 0)
        {
            return Result.Failure("Izvođenje ne postoji.");
        }

        var offering = found[0];

        var result = offering.ChangeState(command.NewState);
        if (result.IsFailure)
        {
            return result;
        }

        if (!await _offerings.UpdateAsync(offering, cancellationToken))
        {
            return Result.Failure("Izvođenje ne postoji.");
        }

        return Result.Success();
    }
}
