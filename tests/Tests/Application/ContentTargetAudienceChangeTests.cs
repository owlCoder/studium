using Domain.Entities;
using NUnit.Framework;

namespace Tests.Application;

/* Priča AO: domenska metoda Change */

[TestFixture]
public class ContentTargetAudienceChangeTests
{
    private static readonly Guid G1 = Guid.NewGuid();
    private static readonly Guid G2 = Guid.NewGuid();

    [Test]
    public void Change_ToWholeExecution_ClearsGroups()
    {
        var audience = new ContentTargetAudience(Guid.NewGuid(), false, new List<Guid> { G1 });

        audience.Change(true, new[] { G2 });

        Assert.That(audience.IsForWholeCourseExecution, Is.True);
        Assert.That(audience.TargetGroupIds, Is.Empty);
    }

    [Test]
    public void Change_ToGroups_ReplacesAndDeduplicates()
    {
        var audience = new ContentTargetAudience(Guid.NewGuid(), true);

        audience.Change(false, new[] { G1, G2, G1 });

        Assert.That(audience.IsForWholeCourseExecution, Is.False);
        Assert.That(audience.TargetGroupIds, Is.EquivalentTo(new[] { G1, G2 }));
        Assert.That(audience.TargetGroupIds.Count, Is.EqualTo(2));
    }

    [Test]
    public void Change_ToNoGroups_Throws_AndKeepsPreviousState()
    {
        var audience = new ContentTargetAudience(Guid.NewGuid(), false, new List<Guid> { G1 });

        Assert.Throws<InvalidOperationException>(() => audience.Change(false, new List<Guid>()));
        Assert.Throws<InvalidOperationException>(() => audience.Change(false, null));

        Assert.That(audience.IsForWholeCourseExecution, Is.False);
        Assert.That(audience.TargetGroupIds, Is.EqualTo(new[] { G1 }));
    }

    [Test]
    public void Constructor_DeduplicatesGroups()
    {
        var audience = new ContentTargetAudience(Guid.NewGuid(), false, new List<Guid> { G1, G1 });

        Assert.That(audience.TargetGroupIds, Is.EqualTo(new[] { G1 }));
    }
}