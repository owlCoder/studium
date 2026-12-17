using Domain.Academic;

namespace Application.Academic;

/// <summary>
/// Ugovor koji ST-004 nudi drugim delovima sistema (npr. ST-006 upis studenata):
/// da li izvođenje postoji i u kom je stanju.
/// Vraća null ako izvođenje ne postoji.
/// </summary>
public interface IOfferingStateReader
{
    Task<OfferingState?> GetStateAsync(Guid offeringId, CancellationToken cancellationToken = default);
}
