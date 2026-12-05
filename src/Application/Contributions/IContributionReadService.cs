using Domain.Common;

namespace Application.Contributions;

/// <summary>
/// ST-026 (Read): pregled doprinosa. Ugovor koji koriste Api i konzola; ishod je uvek <see cref="Result{T}"/>
/// sa kodom greške iz <see cref="ContributionErrorCodes"/>, bez izuzetaka i bez null vrednosti.
/// </summary>
public interface IContributionReadService
{
    /// <summary>
    /// Doprinosi koje <paramref name="viewer"/> sme da vidi (najnoviji prvi): autor vidi svoje, nastavno osoblje
    /// vidi doprinose izvođenja na kojima je angažovano. Neuspeh (<see cref="ContributionErrorCodes.UserRequired"/>)
    /// nosi praznu listu.
    /// </summary>
    Result<IReadOnlyList<ContributionSummaryDto>> List(ContributionViewer viewer);

    /// <summary>
    /// Detalji doprinosa sa istorijom verzija. „Ne postoji" i „nemate pravo" daju ISTI neuspeh
    /// (<see cref="ContributionErrorCodes.NotAvailable"/>).
    /// </summary>
    Result<ContributionDetailsDto> GetDetails(ContributionViewer viewer, Guid contributionId);
}
