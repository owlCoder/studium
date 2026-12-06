namespace Application.Submissions;

/// <summary>
/// ST-013: da li korisnik ima aktivno angažovanje nastavnog osoblja na konkretnom izvođenju
/// (ne na predmetu iz kataloga: isti predmet u drugoj godini je drugo izvođenje).
/// Izvor podataka je evidencija angažovanja (ST-005); vidi EngagementStaffAccessChecker.
/// </summary>
public interface IStaffAccessChecker
{
    Task<bool> IsStaffAssignedToOfferingAsync(
        Guid userId,
        Guid offeringId,
        CancellationToken cancellationToken = default);
}