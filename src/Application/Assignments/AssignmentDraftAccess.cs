using Application.Engagements;
using Domain.Staff;

namespace Application.Assignments;

/// <summary>
/// Priprema nacrta koristi aktivno nastavničko/asistentsko angažovanje.
/// Postojeći port CanCreateAsync se ovde koristi za pripremu nacrta;
/// pravila postojećeg POST toka kreiranja ostaju nepromenjena.
/// </summary>
public sealed class AssignmentDraftAccess(
    Guid? currentUserId,
    IStaffOfferingsReader staffOfferings,
    IAssignmentCreationAccess creationAccess) : IAssignmentCreationAccess
{
    public async Task<bool> CanCreateAsync(Guid courseOfferingId,
        CancellationToken cancellationToken = default)
    {
        if (currentUserId is null || currentUserId == Guid.Empty ||
            courseOfferingId == Guid.Empty || cancellationToken.IsCancellationRequested)
            return false;

        // Čuva se postojeći KT1 demo nastavnik i njegova evidencija izvođenja.
        if (await creationAccess.CanCreateAsync(courseOfferingId, cancellationToken))
            return !cancellationToken.IsCancellationRequested;

        var offerings = await staffOfferings.ListActiveForUserAsync(currentUserId.Value, cancellationToken);
        return !cancellationToken.IsCancellationRequested && offerings.Any(offering =>
            offering.OfferingId == courseOfferingId &&
            offering.Role is Responsibility.ResponsibleTeacher or Responsibility.Teacher or Responsibility.Assistant);
    }
}
