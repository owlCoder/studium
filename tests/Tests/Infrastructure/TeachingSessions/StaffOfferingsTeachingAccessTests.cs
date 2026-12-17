using Domain.Courses;
using Domain.Offerings;
using Domain.Staff;
using Infrastructure.Engagements;
using Infrastructure.TeachingSessions;
using NUnit.Framework;

namespace Tests.Infrastructure.TeachingSessions;

/// <summary>
/// Ko predaje na izvođenju, iz angažovanja US-7.2 (ST-031, ST-032): nastavnik i asistent
/// sa aktivnim angažovanjem baš na tom izvođenju.
/// </summary>
[TestFixture]
public sealed class StaffOfferingsTeachingAccessTests
{
    private static readonly Course Ers = new(Guid.NewGuid(), "ERS", "Elementi razvoja softvera");
    private static readonly Offering ErsOffering = new(Guid.NewGuid(), Ers.Id, "2026/27");
    private static readonly Offering OtherOffering = new(Guid.NewGuid(), Ers.Id, "2025/26");

    private static StaffOfferingsTeachingAccess AccessWith(params TeachingAssignment[] assignments) =>
        new(new InMemoryStaffOfferingsReader(new[] { Ers }, new[] { ErsOffering, OtherOffering }, assignments));

    [TestCase(Responsibility.ResponsibleTeacher)]
    [TestCase(Responsibility.Teacher)]
    [TestCase(Responsibility.Assistant)]
    public async Task StaffEngagedOnOffering_Teaches(Responsibility role)
    {
        var user = Guid.NewGuid();
        var access = AccessWith(new TeachingAssignment(Guid.NewGuid(), ErsOffering.Id, user, role));

        Assert.That(await access.TeachesOfferingAsync(user, ErsOffering.Id), Is.True);
    }

    [Test]
    public async Task StaffOfOtherOffering_DoesNotTeach()
    {
        var user = Guid.NewGuid();
        var access = AccessWith(new TeachingAssignment(Guid.NewGuid(), OtherOffering.Id, user, Responsibility.Teacher));

        Assert.That(await access.TeachesOfferingAsync(user, ErsOffering.Id), Is.False);
    }

    [Test]
    public async Task RemovedEngagement_DoesNotTeach()
    {
        var user = Guid.NewGuid();
        var removed = new TeachingAssignment(Guid.NewGuid(), ErsOffering.Id, user, Responsibility.Assistant,
            removedBy: Guid.NewGuid(), removedAt: new DateTimeOffset(2026, 10, 1, 8, 0, 0, TimeSpan.Zero));
        var access = AccessWith(removed);

        Assert.That(await access.TeachesOfferingAsync(user, ErsOffering.Id), Is.False);
    }

    [Test]
    public async Task UserWithoutEngagement_DoesNotTeach()
    {
        var access = AccessWith(new TeachingAssignment(Guid.NewGuid(), ErsOffering.Id, Guid.NewGuid(), Responsibility.Teacher));

        Assert.That(await access.TeachesOfferingAsync(Guid.NewGuid(), ErsOffering.Id), Is.False);
    }

    [Test]
    public async Task EmptyIdentifiers_DoNotTeach()
    {
        var access = AccessWith();

        Assert.That(await access.TeachesOfferingAsync(Guid.Empty, ErsOffering.Id), Is.False);
        Assert.That(await access.TeachesOfferingAsync(Guid.NewGuid(), Guid.Empty), Is.False);
    }

    [Test]
    public void WithoutReader_IsRejected() =>
        Assert.Throws<ArgumentNullException>(() => new StaffOfferingsTeachingAccess(null!));
}
