using Domain.Academic;

namespace Application.Academic;

/// <summary>
/// Ugovor koji ST-004 nudi drugim delovima sistema (npr. ST-006 upis studenata):
/// da li izvođenje postoji i u kom je stanju.
/// Vraća praznu listu ako izvođenje ne postoji (nikad null).
/// </summary>
public interface IOfferingStateReader
{
    Task<IReadOnlyList<OfferingState>> ListStateAsync(Guid offeringId, CancellationToken cancellationToken = default);
}
