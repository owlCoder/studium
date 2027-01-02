using Domain.Entities;
using NUnit.Framework;

namespace Tests.Application;

/* Priča AO: domenska metoda Change (i fabrička metoda Create) vraćaju Result, bez izuzetaka */

[TestFixture]
public class ContentTargetAudienceChangeTests
{
    private static readonly Guid G1 = Guid.NewGuid();
    private static readonly Guid G2 = Guid.NewGuid();

    private static ContentTargetAudience NewAudience(bool wholeExecution, params Guid[] groups)
    {
        var created = ContentTargetAudience.Create(Guid.NewGuid(), wholeExecution, groups.ToList());

        Assert.That(created.IsSuccess, Is.True);
        return created.Value!;
    }

    [Test]
    public void Change_ToWholeExecution_ClearsGroups()
    {
        var audience = NewAudience(false, G1);

        var result = audience.Change(true, new[] { G2 });

        Assert.That(result.IsSuccess, Is.True);
        Assert.That(audience.IsForWholeCourseExecution, Is.True);
        Assert.That(audience.TargetGroupIds, Is.Empty);
    }

    [Test]
    public void Change_ToGroups_ReplacesAndDeduplicates()
    {
        var audience = NewAudience(true);

        var result = audience.Change(false, new[] { G1, G2, G1 });

        Assert.That(result.IsSuccess, Is.True);
        Assert.That(audience.IsForWholeCourseExecution, Is.False);
        Assert.That(audience.TargetGroupIds, Is.EquivalentTo(new[] { G1, G2 }));
        Assert.That(audience.TargetGroupIds.Count, Is.EqualTo(2));
    }

    [Test]
    public void Change_ToNoGroups_ReturnsError_AndKeepsPreviousState()
    {
        var audience = NewAudience(false, G1);

        var emptyList = audience.Change(false, new List<Guid>());
        var nullList = audience.Change(false, null);

        Assert.That(emptyList.IsSuccess, Is.False);
        Assert.That(emptyList.Error!.Code, Is.EqualTo(GroupErrors.InvalidCode));
        Assert.That(nullList.IsSuccess, Is.False);
        Assert.That(nullList.Error!.Code, Is.EqualTo(GroupErrors.InvalidCode));

        Assert.That(audience.IsForWholeCourseExecution, Is.False);
        Assert.That(audience.TargetGroupIds, Is.EqualTo(new[] { G1 }));
    }

    [Test]
    public void Create_DeduplicatesGroups()
    {
        var audience = NewAudience(false, G1, G1);

        Assert.That(audience.TargetGroupIds, Is.EqualTo(new[] { G1 }));
    }

    [Test]
    public void Create_ForGroupsWithoutAnyGroup_ReturnsError()
    {
        var withoutGroups = ContentTargetAudience.Create(Guid.NewGuid(), false);
        var emptyGroups = ContentTargetAudience.Create(Guid.NewGuid(), false, new List<Guid>());

        Assert.That(withoutGroups.IsSuccess, Is.False);
        Assert.That(withoutGroups.Error!.Code, Is.EqualTo(GroupErrors.InvalidCode));
        Assert.That(emptyGroups.IsSuccess, Is.False);
    }
}
