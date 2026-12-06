using NUnit.Framework;
using Studium.Domain.Reviews;

namespace Studium.Tests.Domain;

/// <summary>ST-014: invarijante modela ReviewDraft (primedbe sa PR #144).</summary>
[TestFixture]
public class ReviewDraftTests
{
    [Test]
    public void Kreiranje_BezIdPredaje_Odbija() =>
        Assert.Throws<ArgumentException>(() =>
            new ReviewDraft(Guid.NewGuid(), Guid.Empty, Guid.NewGuid(), "Komentar", "Approved"));

    [TestCase("")]
    [TestCase("   ")]
    [TestCase(null)]
    public void UpdateDraft_PrazanKomentar_OdbijaINeMenjaNacrt(string? prazanKomentar)
    {
        var draft = new ReviewDraft(Guid.NewGuid(), Guid.NewGuid(), Guid.NewGuid(), "Stari", "Approved");

        Assert.Throws<ArgumentException>(() => draft.UpdateDraft(prazanKomentar!, "Rejected"));
        Assert.That(draft.Comment, Is.EqualTo("Stari"));
        Assert.That(draft.Outcome, Is.EqualTo("Approved"));
    }

    [Test]
    public void Publish_DoradaBezRoka_OdbijaIOstajeNacrt()
    {
        var draft = new ReviewDraft(Guid.NewGuid(), Guid.NewGuid(), Guid.NewGuid(), "Doradi", ReviewDraft.NeedsRevisionOutcome);

        Assert.Throws<InvalidOperationException>(() => draft.Publish());
        Assert.That(draft.IsPublished, Is.False);
    }

    [Test]
    public void Publish_Prihvacen_Objavljuje()
    {
        var draft = new ReviewDraft(Guid.NewGuid(), Guid.NewGuid(), Guid.NewGuid(), "Odlično", "Approved");

        draft.Publish();

        Assert.That(draft.IsPublished, Is.True);
    }
}
