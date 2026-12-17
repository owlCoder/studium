using Application.Submissions;

namespace Infrastructure.Submissions;

public sealed class SubmissionClock(TimeProvider time) : IClock
{
    public DateTimeOffset UtcNow => time.GetUtcNow();
}
