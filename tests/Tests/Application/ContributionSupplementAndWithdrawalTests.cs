using Application.Contributions;
using Domain.Enums;
using Domain.Models;
using Infrastructure.Contributions;
using NUnit.Framework;

namespace Tests.Application;

[TestFixture]
public sealed class ContributionSupplementAndWithdrawalTests
{
    private static readonly Guid AuthorId = Guid.NewGuid();
    private static readonly Guid OtherId = Guid.NewGuid();
    private static readonly Guid TeacherId = Guid.NewGuid();
    private static readonly Guid PhaseId = Guid.NewGuid();

    private Contribution _record = null!;
    private InMemoryContributionReader _store = null!;

    [SetUp]
    public void SetUp()
    {
        _record = new Contribution(
            Guid.NewGuid(), AuthorId, PhaseId, "Prvi opis", Array.Empty<Evidence>());
        _store = new InMemoryContributionReader(new[] { _record });
    }

    [Test]
    public void DopunaIPovlacenje_CuvajuObeRevizije()
    {
        VratiNaDopunu();
        var phases = Faze(false);
        var supplement = new SupplementContributionHandler(_store, _store, phases);
        var withdraw = new WithdrawContributionHandler(_store, _store, phases);
        var proof = new Evidence { Link = "https://example.com/dokaz" };

        var updated = supplement.Handle(_record.Id, AuthorId, "Dopunjen opis", new[] { proof });
        Assert.That(updated.IsSuccess, Is.True);
        Assert.That(_record.Status, Is.EqualTo(ContributionStatus.Podnet));

        var withdrawn = withdraw.Handle(_record.Id, AuthorId);
        Assert.That(withdrawn.IsSuccess, Is.True);
        Assert.That(_store.GetAll().Count, Is.EqualTo(1));

        var saved = _store.GetById(_record.Id)!;
        Assert.Multiple(() =>
        {
            Assert.That(saved.Id, Is.EqualTo(_record.Id));
            Assert.That(saved.IsWithdrawn, Is.True);
            Assert.That(saved.Revisions, Has.Count.EqualTo(2));
            Assert.That(saved.Revisions[0].Description, Is.EqualTo("Prvi opis"));
            Assert.That(saved.Revisions[0].ReviewerNote, Is.EqualTo("Dodaj dokaz."));
            Assert.That(saved.Revisions[1].Description, Is.EqualTo("Dopunjen opis"));
            Assert.That(saved.Revisions[1].EvidenceItems.Single().Link, Is.EqualTo(proof.Link));
        });
    }

    [TestCase(false, false, true, TestName = "Dopuna_OdbijaDrugogClana")]
    [TestCase(true, true, true, TestName = "Dopuna_OdbijaZakljucanuFazu")]
    [TestCase(true, false, false, TestName = "Dopuna_TraziDaDoprinosBudeVracen")]
    public void OdbijenaDopuna_CuvaZapis(bool isAuthor, bool isLocked, bool wasReturned)
    {
        if (wasReturned)
            VratiNaDopunu();

        var handler = new SupplementContributionHandler(_store, _store, Faze(isLocked));
        var status = _record.Status;
        var changedAt = _record.ChangedAt;
        var result = handler.Handle(
            _record.Id, isAuthor ? AuthorId : OtherId, "Dopuna", Array.Empty<Evidence>());

        Assert.Multiple(() =>
        {
            Assert.That(result.IsFailure, Is.True);
            Assert.That(_record.Status, Is.EqualTo(status));
            Assert.That(_record.ChangedAt, Is.EqualTo(changedAt));
            Assert.That(_record.Revisions, Has.Count.EqualTo(1));
            Assert.That(_record.CurrentRevision.Description, Is.EqualTo("Prvi opis"));
        });
    }

    [Test]
    public void Dopuna_OdbijaNeispravanLink()
    {
        VratiNaDopunu();
        var handler = new SupplementContributionHandler(_store, _store, Faze(false));
        var changedAt = _record.ChangedAt;

        var result = handler.Handle(
            _record.Id, AuthorId, "Dopuna", new[] { new Evidence { Link = "neispravan-link" } });

        Assert.Multiple(() =>
        {
            Assert.That(result.Error, Is.EqualTo(ContributionCreateErrors.EvidenceInvalidLink));
            Assert.That(_record.Status, Is.EqualTo(ContributionStatus.VracenNaDopunu));
            Assert.That(_record.ChangedAt, Is.EqualTo(changedAt));
            Assert.That(_record.Revisions, Has.Count.EqualTo(1));
        });
    }

    [TestCase(false, false, TestName = "Povlacenje_OdbijaDrugogClana")]
    [TestCase(true, true, TestName = "Povlacenje_OdbijaZakljucanuFazu")]
    public void OdbijenoPovlacenje_CuvaZapis(bool isAuthor, bool isLocked)
    {
        var handler = new WithdrawContributionHandler(_store, _store, Faze(isLocked));
        var changedAt = _record.ChangedAt;
        var result = handler.Handle(_record.Id, isAuthor ? AuthorId : OtherId);

        Assert.Multiple(() =>
        {
            Assert.That(result.IsFailure, Is.True);
            Assert.That(_record.IsWithdrawn, Is.False);
            Assert.That(_record.ChangedAt, Is.EqualTo(changedAt));
            Assert.That(_record.Revisions, Has.Count.EqualTo(1));
            Assert.That(_store.GetAll().Count, Is.EqualTo(1));
        });
    }

    [Test]
    public void Vracanje_OdbijaPraznuNapomenu()
    {
        var review = new ContributionReviewHandler(_store);
        var result = review.ReturnForSupplement(new Viewer(TeacherId, ViewerRole.Teacher), _record.Id, " ");

        Assert.That(result.Success, Is.False);
        Assert.That(_record.Status, Is.EqualTo(ContributionStatus.Podnet));
        Assert.That(_record.CurrentRevision.ReviewerNote, Is.Empty);
    }

    private void VratiNaDopunu()
    {
        Assert.That(_record.ReturnForSupplement(TeacherId, "Dodaj dokaz.", out _), Is.True);
    }

    private static InMemoryPhaseLockChecker Faze(bool isLocked)
    {
        return new InMemoryPhaseLockChecker(isLocked ? new[] { PhaseId } : Array.Empty<Guid>());
    }
}
