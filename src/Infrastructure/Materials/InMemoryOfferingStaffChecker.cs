using Application.Materials;

namespace Infrastructure.Materials;

/// <summary>
/// Privremeni memorijski adapter za proveru nastavnog osoblja izvođenja
/// dok se ne integriše ST-005. Bez zadatih angažovanja odbija sve korisnike
/// (podrazumevano zabranjeno). Zameniti adapterom nad servisom tima ST-005.
/// </summary>
public sealed class InMemoryOfferingStaffChecker : IOfferingStaffChecker
{
    private readonly HashSet<(Guid UserId, Guid OfferingId)> _assignments;

    /// <summary>Bez angažovanja: odbija sve korisnike.</summary>
    public InMemoryOfferingStaffChecker()
        : this([])
    {
    }

    public InMemoryOfferingStaffChecker(IEnumerable<(Guid UserId, Guid OfferingId)> assignments)
    {
        _assignments = new HashSet<(Guid, Guid)>(assignments);
    }

    public Task<bool> IsStaffOnOfferingAsync(
        Guid userId,
        Guid offeringId,
        CancellationToken cancellationToken = default)
    {
        // Ranije ThrowIfCancellationRequested(). Bez izuzetka (ADR-0005) otkazan zahtev
        // se tretira kao odbijen pristup (podrazumevano zabranjeno), pa se ništa ne kreira.
        // Port ostaje Task<bool> jer ima isti potpis kao ugovor tima ST-005.
        if (cancellationToken.IsCancellationRequested)
            return Task.FromResult(false);

        return Task.FromResult(_assignments.Contains((userId, offeringId)));
    }
}
