using Application.Contributions;
using NUnit.Framework;

namespace Tests.Application;

[TestFixture]
public class ContributionViewerTests
{
    private static readonly Guid UserId = ContributionIds.Of(10);
    private static readonly Guid OfferingId = ContributionIds.Of(500);
    private static readonly Guid OtherOfferingId = ContributionIds.Of(501);

    [Test]
    public void Student_NijeNastavnoOsoblje_INeUcestvujeUNijednomIzvodjenju()
    {
        var viewer = ContributionViewer.Student(UserId);

        Assert.Multiple(() =>
        {
            Assert.That(viewer.UserId, Is.EqualTo(UserId));
            Assert.That(viewer.IsTeachingStaff, Is.False);
            Assert.That(viewer.Teaches(OfferingId), Is.False);
        });
    }

    [Test]
    public void Teaches_SamoIzvodjenjaNaKojimaJeAngazovan()
    {
        var viewer = new ContributionViewer(UserId, new[] { OfferingId });

        Assert.Multiple(() =>
        {
            Assert.That(viewer.IsTeachingStaff, Is.True);
            Assert.That(viewer.Teaches(OfferingId), Is.True);
            Assert.That(viewer.Teaches(OtherOfferingId), Is.False);
        });
    }

    [Test]
    public void Teaches_NepoznatoIzvodjenje_NijeDozvoljeno()
    {
        var viewer = new ContributionViewer(UserId, new[] { OfferingId });

        Assert.That(viewer.Teaches(null), Is.False);
    }

    [Test]
    public void Constructor_BezListeIzvodjenja_TretiraSeKaoStudent()
    {
        var viewer = new ContributionViewer(UserId, null!);

        Assert.That(viewer.IsTeachingStaff, Is.False);
    }
}
