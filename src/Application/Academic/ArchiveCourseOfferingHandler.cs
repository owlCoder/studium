using Application.Access;
using Domain.Common;

namespace Application.Academic;

/// <summary>
/// Arhiviranje izvođenja (ST-004). Sme samo administrator (ST-002).
/// Pravilo (samo Završeno, jednom) proverava domen, a handler čuva izvođenje samo ako je arhiviranje uspelo.
/// </summary>
public sealed class ArchiveCourseOfferingHandler
{
    private readonly ICourseOfferingRepository _offerings;

    public ArchiveCourseOfferingHandler(ICourseOfferingRepository offerings)
    {
        _offerings = offerings;
    }

    public async Task<Result> HandleAsync(
        ArchiveCourseOfferingCommand command,
        CancellationToken cancellationToken = default)
    {
        // ST-002: izvođenje može arhivirati samo prijavljen administrator.
        if (command.RequestedBy is null)
        {
            return Result.Failure("Korisnik nije prijavljen.");
        }

        if (command.RequestedBy.Role != UserRole.Administrator)
        {
            return Result.Failure("Samo administrator može arhivirati izvođenje.");
        }

        var offering = await _offerings.GetByIdAsync(command.OfferingId, cancellationToken);
        if (offering is null)
        {
            return Result.Failure("Izvođenje ne postoji.");
        }

        var result = offering.Archive();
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
