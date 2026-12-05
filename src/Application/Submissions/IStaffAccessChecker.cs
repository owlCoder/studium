namespace Application.Submissions;

/// <summary>
/// ST-013: da li korisnik ima aktivno angažovanje nastavnog osoblja na izvođenju.
/// Izvor podataka je evidencija angažovanja (ST-005); vidi EngagementStaffAccessChecker.
/// </summary>
public interface IStaffAccessChecker
{
    Task<bool> IsStaffAssignedToCourseAsync(Guid staffId, Guid courseId);
}
