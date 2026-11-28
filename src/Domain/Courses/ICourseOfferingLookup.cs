namespace Domain.Courses;

/// <summary>
/// Ugovor tima ST-003 (isti kao na grani main).
/// ST-003 pita da li predmet ima aktivna izvođenja; odgovor daje ST-004.
/// </summary>
public interface ICourseOfferingLookup
{
    bool HasActiveOfferings(Guid courseId);
}
