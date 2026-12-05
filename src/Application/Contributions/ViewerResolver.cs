using Application.Engagements;
using Domain.Staff;

namespace Application.Contributions;

/// <summary>
/// Pravi <see cref="ContributionViewer"/> iz ID-a korisnika koji je već proveren sesijom (Api sloj) i iz
/// njegovih aktivnih angažovanja (US-7.2, <see cref="IStaffOfferingsReader"/>).
/// Uloga se nikad ne uzima iz zahteva: nastavno osoblje je samo ko je stvarno angažovan na izvođenju.
/// </summary>
public sealed class ViewerResolver
{
    private readonly IStaffOfferingsReader _staff;

    public ViewerResolver(IStaffOfferingsReader staff) => _staff = staff;

    public async Task<ContributionViewer> ResolveAsync(Guid userId, CancellationToken cancellationToken = default)
    {
        if (userId == Guid.Empty)
            return ContributionViewer.Student(Guid.Empty);

        var engagements = await _staff.ListActiveForUserAsync(userId, cancellationToken);

        var offeringIds = engagements
            .Where(e => e.Role != Responsibility.Unknown)
            .Select(e => e.OfferingId)
            .Distinct()
            .ToArray();

        return new ContributionViewer(userId, offeringIds);
    }
}
