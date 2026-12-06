using Application.TeachingSessions;

namespace Tests.Api.TeachingSessions;

/// <summary>
/// Zamena za angažovanja u HTTP testovima termina i prisustva: test sam zadaje ko predaje
/// na kom izvođenju. Pravi adapter nad angažovanjima ST-007 proveravaju
/// <c>StaffOfferingsTeachingAccessTests</c> i <c>TeachingAccessDemoApiTests</c>.
/// </summary>
internal sealed class FakeTeachingStaffAccess : ITeachingStaffAccess
{
    private readonly object _gate = new();
    private readonly HashSet<(Guid UserId, Guid OfferingId)> _engagements = new();
    private readonly HashSet<Guid> _onEveryOffering = new();

    /// <summary>Zamena koja pušta svakog prijavljenog korisnika (testovi skladišta).</summary>
    public static FakeTeachingStaffAccess AllowEveryone() => new() { _allowEveryone = true };

    private bool _allowEveryone;

    public void Engage(Guid userId, Guid offeringId)
    {
        lock (_gate)
            _engagements.Add((userId, offeringId));
    }

    public void EngageOnEveryOffering(Guid userId)
    {
        lock (_gate)
            _onEveryOffering.Add(userId);
    }

    public Task<bool> TeachesOfferingAsync(Guid userId, Guid offeringId, CancellationToken cancellationToken = default)
    {
        lock (_gate)
            return Task.FromResult(
                _allowEveryone ||
                _onEveryOffering.Contains(userId) ||
                _engagements.Contains((userId, offeringId)));
    }
}
