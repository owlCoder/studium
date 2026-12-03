using Application.TeamActivities;

namespace Infrastructure.TeamActivities;

/// <summary>
/// Privremeni memorijski adapter za proveru nastavnog osoblja izvođenja iz ugla
/// timskih aktivnosti (ST-021), dok se ne integriše ST-005. Bez zadatih angažovanja
/// odbija sve korisnike (podrazumevano zabranjeno). Namerno je odvojen od adaptera
/// koji koriste nastavni materijali (ST-009). Zameniti adapterom nad servisom ST-005.
/// </summary>
public sealed class InMemoryTeamActivityStaffChecker : ITeamActivityStaffChecker
{
    private readonly HashSet<(Guid UserId, Guid OfferingId)> _assignments;

    public InMemoryTeamActivityStaffChecker(
        IEnumerable<(Guid UserId, Guid OfferingId)>? assignments = null)
    {
        _assignments = new HashSet<(Guid, Guid)>(assignments ?? []);
    }

    public Task<bool> IsStaffOnOfferingAsync(
        Guid userId,
        Guid offeringId,
        CancellationToken cancellationToken = default)
    {
        // Otkazan zahtev se tretira kao odbijen pristup; slučaj upotrebe ga ipak
        // prijavljuje kao 499, jer proverava token pre i posle ove provere.
        if (cancellationToken.IsCancellationRequested)
        {
            return Task.FromResult(false);
        }

        return Task.FromResult(_assignments.Contains((userId, offeringId)));
    }
}
