using NUnit.Framework;
using Application.Attendance;
using Infrastructure.Attendance;
using Infrastructure.TeachingSessions;

namespace Tests.Application.Attendance;

/// <summary>
/// Spisak za prisustvo za termin koji nije sačuvan (ST-032).
/// </summary>
[TestFixture]
public sealed class GetAttendanceSheetMissingSessionTests
{
    [Test]
    public async Task UnknownSession_HasNoSheet()
    {
        var handler = new GetAttendanceSheetHandler(
            new InMemorySessionRepository(),
            new InMemoryEligibilityProvider(),
            new InMemoryAttendanceRepository());

        var sheet = await handler.HandleAsync(Guid.NewGuid());

        Assert.That(sheet, Is.Null);
    }
}
