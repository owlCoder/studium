using Application.Submissions;

namespace Infrastructure.Submissions;

/// <summary>
/// Pravi sat za predaju i zamenu rada (ST-012).
/// U testovima se umesto njega zadaje tačno vreme preko Mock-a.
/// </summary>
public class SubmissionClock : IClock
{
    public DateTimeOffset UtcNow
    {
        get { return DateTimeOffset.UtcNow; }
    }
}
