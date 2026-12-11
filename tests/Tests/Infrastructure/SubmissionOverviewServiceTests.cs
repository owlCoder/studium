namespace Tests.Infrastructure;

using NUnit.Framework;
using Domain;
using Application;
using global::Application.Submissions;
using global::Infrastructure;

[TestFixture]
public class SubmissionOverviewServiceTests
{
    private MockSubmissionOverviewService _service = null!;
    private Guid _authorizedMemberId;
    private Guid _unauthorizedMemberId;
    private Guid _validTaskId;

    [SetUp]
    public void Setup()
    {
        _service = new MockSubmissionOverviewService();
        _authorizedMemberId = _service.DefaultMemberId; // Koristi kreirani autorizovani ID
        _validTaskId = _service.DefaultTaskId;           // Koristi kreirani validni Task ID
        _unauthorizedMemberId = Guid.NewGuid();          // Različit ID koji nije u listi autorizovanih
    }

    [Test]
    public async Task GetSubmissionOverviewAsync_NonExistingId_ReturnsSubmissionNotFound()
    {
        var nonExistingId = Guid.NewGuid();
        var result = await _service.GetSubmissionOverviewAsync(nonExistingId, _authorizedMemberId);
        Assert.That(result.Error, Is.EqualTo(SubmissionReviewErrors.SubmissionNotFound));
    }

    [Test]
    public async Task GetSubmissionOverviewAsync_UnauthorizedUser_ReturnsAccessDenied()
    {
        var result = await _service.GetSubmissionOverviewAsync(Guid.NewGuid(), _unauthorizedMemberId);

        Assert.Multiple(() =>
        {
            Assert.That(result.IsSuccess, Is.False);
            Assert.That(result.Error, Is.EqualTo(SubmissionAccessPolicy.AccessDeniedError));
        });
    }

    [Test]
    public async Task GetStatusCountsForTaskAsync_ReturnsCounts()
    {
        var counts = (await _service.GetStatusCountsForTaskAsync(_validTaskId, _authorizedMemberId)).Value!;
        
        Assert.Multiple(() =>
        {
            Assert.That(counts.TotalCount, Is.GreaterThanOrEqualTo(1));
            Assert.That(counts.PendingCount, Is.EqualTo(1));
        });
    }

    [Test]
    public async Task GetStatusCountsForTaskAsync_BrojiStudenteBezPredaje()
    {
        var counts = (await _service.GetStatusCountsForTaskAsync(_validTaskId, _authorizedMemberId)).Value!;

        Assert.Multiple(() =>
        {
            Assert.That(counts.WithoutSubmissionCount, Is.EqualTo(1));
            Assert.That(counts.UnreviewedCount, Is.EqualTo(1));
            Assert.That(counts.ReviewedCount, Is.EqualTo(1));
            Assert.That(counts.AcceptedCount, Is.EqualTo(1));
        });
    }

    [Test]
    public async Task GetStatusCountsForTaskAsync_TotalJednakDuziniListePredaja()
    {
        var list = (await _service.GetSubmissionsForTaskAsync(_validTaskId, _authorizedMemberId)).Value!;
        var counts = (await _service.GetStatusCountsForTaskAsync(_validTaskId, _authorizedMemberId)).Value!;

        Assert.Multiple(() =>
        {
            Assert.That(counts.TotalCount, Is.EqualTo(list.Count));
            Assert.That(counts.UnreviewedCount, Is.EqualTo(list.Count(s => s.Status == global::Domain.SubmissionStatus.Pending)));
            Assert.That(counts.ReviewedCount, Is.EqualTo(list.Count(s => s.Status != global::Domain.SubmissionStatus.Pending)));
        });
    }

    [Test]
    public async Task GetStatusCountsForTaskAsync_NeovlascenKorisnik_VracaAccessDenied()
    {
        var result = await _service.GetStatusCountsForTaskAsync(_validTaskId, _unauthorizedMemberId);

        Assert.Multiple(() =>
        {
            Assert.That(result.IsSuccess, Is.False);
            Assert.That(result.Error, Is.EqualTo(SubmissionAccessPolicy.AccessDeniedError));
        });
    }

    [Test]
    public async Task NepostojeciZadatak_PrazneListeINulaBrojaci()
    {
        var unknownTaskId = Guid.NewGuid();

        var result = await _service.GetTaskSubmissionReviewAsync(
            unknownTaskId, _authorizedMemberId);

        Assert.That(result.IsSuccess, Is.True);
        var lists = result.Value!;
        var counts = (await _service.GetStatusCountsForTaskAsync(unknownTaskId, _authorizedMemberId)).Value!;

        Assert.Multiple(() =>
        {
            Assert.That(lists.WithoutSubmission, Is.Empty);
            Assert.That(lists.Unreviewed, Is.Empty);
            Assert.That(lists.Reviewed, Is.Empty);
            Assert.That((counts.WithoutSubmissionCount, counts.UnreviewedCount, counts.ReviewedCount, counts.TotalCount),
                Is.EqualTo((0, 0, 0, 0)));
        });
    }
}
