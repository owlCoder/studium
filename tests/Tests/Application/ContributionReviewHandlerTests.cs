using Application.Contributions;
using Domain.Enums;
using Domain.Models;
using Infrastructure.Contributions;
using NUnit.Framework;

namespace Tests.Application;

[TestFixture]
public class ContributionReviewHandlerTests
{
    private static readonly Guid StudentId = ContributionIds.Of(10);
    private static readonly Guid TeacherId = ContributionIds.Of(99);

    private InMemoryContributionReader _store = null!;
    private ContributionReviewHandler _handler = null!;
    private Guid _contributionId;

    private static readonly Viewer Teacher = new(TeacherId, ViewerRole.Teacher);
    private static readonly Viewer Student = new(StudentId, ViewerRole.Student);

    [SetUp]
    public void SetUp()
    {
        _store = new InMemoryContributionReader();
        var contribution = new Contribution(ContributionIds.Of(7), StudentId, ContributionIds.Of(5), "Opis", Array.Empty<Evidence>());
        _store.Add(contribution);
        _contributionId = contribution.Id;
        _handler = new ContributionReviewHandler(_store);
    }

    [Test]
    public void Confirm_ByTeacher_Succeeds()
    {
        var result = _handler.Confirm(Teacher, _contributionId, "Odobreno");

        Assert.Multiple(() =>
        {
            Assert.That(result.Success, Is.True);
            Assert.That(_store.GetById(_contributionId)!.Status, Is.EqualTo(ContributionStatus.Potvrdjen));
        });
    }

    [Test]
    public void Confirm_ByStudent_IsRejected()
    {
        var result = _handler.Confirm(Student, _contributionId, "Odobreno");

        Assert.Multiple(() =>
        {
            Assert.That(result.Success, Is.False);
            Assert.That(_store.GetById(_contributionId)!.Status, Is.EqualTo(ContributionStatus.Podnet));
        });
    }

    [Test]
    public void Confirm_NonExistingContribution_Fails()
    {
        var result = _handler.Confirm(Teacher, ContributionIds.Of(404), "Odobreno");

        Assert.That(result.Success, Is.False);
    }

    [Test]
    public void Confirm_WithEmptyNote_FailsAndKeepsStatus()
    {
        var result = _handler.Confirm(Teacher, _contributionId, "");

        Assert.Multiple(() =>
        {
            Assert.That(result.Success, Is.False);
            Assert.That(_store.GetById(_contributionId)!.Status, Is.EqualTo(ContributionStatus.Podnet));
        });
    }

    [Test]
    public void ReturnForSupplement_ByTeacher_Succeeds()
    {
        var result = _handler.ReturnForSupplement(Teacher, _contributionId, "Dodaj dokaz");

        Assert.Multiple(() =>
        {
            Assert.That(result.Success, Is.True);
            Assert.That(_store.GetById(_contributionId)!.Status, Is.EqualTo(ContributionStatus.VracenNaDopunu));
        });
    }

    [Test]
    public void ReturnForSupplement_ByStudent_IsRejected()
    {
        var result = _handler.ReturnForSupplement(Student, _contributionId, "Dodaj dokaz");

        Assert.Multiple(() =>
        {
            Assert.That(result.Success, Is.False);
            Assert.That(_store.GetById(_contributionId)!.Status, Is.EqualTo(ContributionStatus.Podnet));
        });
    }

    [Test]
    public void ReturnForSupplement_WithEmptyNote_Fails()
    {
        var result = _handler.ReturnForSupplement(Teacher, _contributionId, " ");

        Assert.That(result.Success, Is.False);
    }
}
