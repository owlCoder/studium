using Application.Engagements;
using Application.Materials;
using Domain.Staff;

namespace Infrastructure.Materials;

/// <summary>
/// ST-010, US-07: da li je korisnik nastavno osoblje izvođenja čita se iz evidencije
/// angažovanja (ST-005, US-7.2). Odgovorni nastavnik, nastavnik i asistent su nastavno
/// osoblje; uklonjeno angažovanje i angažovanje na drugom izvođenju ne daju pravo.
/// </summary>
public sealed class EngagementOfferingStaffChecker : IOfferingStaffChecker
{
    private readonly IStaffOfferingsReader _engagements;

    public EngagementOfferingStaffChecker(IStaffOfferingsReader engagements)
    {
        _engagements = engagements;
    }

    public async Task<bool> IsStaffOnOfferingAsync(
        Guid userId,
        Guid offeringId,
        CancellationToken cancellationToken = default)
    {
        // Podrazumevano zabranjeno: otkazan zahtev i nezadat korisnik ili izvođenje ne daju pravo
        // (isto kao InMemoryOfferingStaffChecker), pa se evidencija ni ne čita.
        if (cancellationToken.IsCancellationRequested || userId == Guid.Empty || offeringId == Guid.Empty)
            return false;

        var offerings = await _engagements.ListActiveForUserAsync(userId, cancellationToken);
        return offerings.Any(o => o.OfferingId == offeringId && o.Role != Responsibility.Unknown);
    }
}
