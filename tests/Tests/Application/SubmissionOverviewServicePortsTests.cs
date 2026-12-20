namespace Tests.Application;

using global::Application;
using global::Application.Submissions;
using global::Domain;
using global::Domain.Results;
using global::Infrastructure.Demo;
using global::Infrastructure.Submissions;
using Moq;
using NUnit.Framework;

/// <summary>ST-013: servis pregleda nad portovima (bez MockSubmissionOverviewService).</summary>
[TestFixture]
public class SubmissionOverviewServicePortsTests
{
    private static readonly Guid TaskId = Guid.NewGuid();
    private static readonly Guid OfferingId = Guid.NewGuid();
    private static readonly Guid StaffId = Guid.NewGuid();
    private static readonly DateTimeOffset T0 = new(2026, 11, 10, 20, 0, 0, TimeSpan.Zero);

    private InMemorySubmissionReviewStore _store = null!;
    private SubmissionOverviewService _service = null!;

    [SetUp]
    public void SetUp()
    {
        _store = new InMemorySubmissionReviewStore();
        _store.AddTask(new ReviewTask(TaskId, OfferingId, "Zadatak"));
        _store.AddStaff(StaffId, OfferingId);
        _service = SubmissionReviewDemo.CreateService(_store);
    }

    private Guid AddStudent(Guid? offeringId = null)
    {
        var id = Guid.NewGuid();
        _store.AddStudent(offeringId ?? OfferingId, new MemberContract(id, $"Student {id}", "Student"));
        return id;
    }

    private Guid Submit(Guid studentId, DateTimeOffset? at = null, Guid? taskId = null)
    {
        var id = Guid.NewGuid();
        _store.AddSubmission(new SubmittedWork(
            id, taskId ?? TaskId, studentId, "https://example.test/rad", at ?? T0));
        return id;
    }

    private async Task<TaskSubmissionReviewLists> Lists()
    {
        var result = await _service.GetTaskSubmissionReviewAsync(TaskId, StaffId);
        Assert.That(result.IsSuccess, Is.True);
        return result.Value!;
    }
    // --- Pozitivni ---

    [Test]
    public async Task PrimerIzSpecifikacije_TriBezPredaje_TriNepregledana_CetiriPregledana()
    {
        var service = SubmissionReviewDemo.CreateService(SubmissionReviewDemo.CreateStore());
        var counts = (await service.GetStatusCountsForTaskAsync(
            SubmissionReviewDemo.TaskId, SubmissionReviewDemo.StaffId)).Value!;

        Assert.That(
            (counts.WithoutSubmissionCount, counts.UnreviewedCount, counts.ReviewedCount, counts.TotalCount),
            Is.EqualTo((3, 3, 4, 7)));
    }

    [Test]
    public async Task BrojaciSuJednakiDuzinamaListi_IRaspodeliPoStatusu()
    {
        AddStudent();
        Submit(AddStudent());
        foreach (var status in new[]
                 {
                     SubmissionStatus.Accepted, SubmissionStatus.Accepted, SubmissionStatus.Accepted,
                     SubmissionStatus.NeedsRevision, SubmissionStatus.NeedsRevision, SubmissionStatus.Rejected
                 })
            _store.SetStatus(Submit(AddStudent()), status);

        var lists = await Lists();
        var counts = (await _service.GetStatusCountsForTaskAsync(TaskId, StaffId)).Value!;
        var submissions = (await _service.GetSubmissionsForTaskAsync(TaskId, StaffId)).Value!;

        Assert.Multiple(() =>
        {
            Assert.That(counts.WithoutSubmissionCount, Is.EqualTo(lists.WithoutSubmission.Count).And.EqualTo(1));
            Assert.That(counts.UnreviewedCount, Is.EqualTo(lists.Unreviewed.Count).And.EqualTo(1));
            Assert.That(counts.ReviewedCount, Is.EqualTo(lists.Reviewed.Count).And.EqualTo(6));
            Assert.That(counts.TotalCount, Is.EqualTo(submissions.Count).And.EqualTo(7));
            Assert.That(counts.PendingCount, Is.EqualTo(1));
            Assert.That(counts.AcceptedCount, Is.EqualTo(3));
            Assert.That(counts.NeedsRevisionCount, Is.EqualTo(2));
            Assert.That(counts.RejectedCount, Is.EqualTo(1));
        });
    }

    [Test]
    public async Task ZamenjenaPredaja_BrojiSeJednom_IVaziNovija()
    {
        var student = AddStudent();
        var newer = Submit(student, T0.AddHours(1));
        Submit(student, T0);

        var lists = await Lists();

        Assert.That(lists.Unreviewed.Single().ValidSubmission!.SubmissionId, Is.EqualTo(newer));
    }

    [Test]
    public async Task VremeSeUporedjujeKaoTrenutak_ANeKaoLokalniSat()
    {
        var student = AddStudent();
        // 21:00 +02:00 je 19:00 UTC, dakle pre 20:00 UTC.
        Submit(student, new DateTimeOffset(2026, 11, 10, 21, 0, 0, TimeSpan.FromHours(2)));
        var newer = Submit(student, T0);

        var lists = await Lists();

        Assert.That(lists.Unreviewed.Single().ValidSubmission!.SubmissionId, Is.EqualTo(newer));
    }

    [Test]
    public async Task PregledStarePredaje_NeVaziZaNovuPredaju()
    {
        var student = AddStudent();
        _store.SetStatus(Submit(student, T0), SubmissionStatus.NeedsRevision);
        Submit(student, T0.AddHours(1));

        var lists = await Lists();

        Assert.Multiple(() =>
        {
            Assert.That(lists.Unreviewed, Has.Count.EqualTo(1));
            Assert.That(lists.Reviewed, Is.Empty);
        });
    }

    [Test]
    public async Task JednaPredaja_VracaPodatkeIStanje()
    {
        var student = AddStudent();
        var id = Submit(student);
        _store.SetStatus(id, SubmissionStatus.Accepted);

        var overview = await _service.GetSubmissionOverviewAsync(id, StaffId);

        Assert.That(overview.IsSuccess, Is.True);
        Assert.That(overview.Value, Is.EqualTo(new SubmissionOverviewDto(
            id, "Zadatak", $"Student {student}", "https://example.test/rad",
            T0.UtcDateTime, SubmissionStatus.Accepted)));
    }

    // --- Granični ---

    [Test]
    public async Task ZadatakBezStudenata_SveJePrazno()
    {
        var counts = (await _service.GetStatusCountsForTaskAsync(TaskId, StaffId)).Value!;

        Assert.That(counts, Is.EqualTo(new SubmissionStatusCountsDto(0, 0, 0, 0, 0, 0, 0, 0)));
    }

    [Test]
    public async Task DrugoIzvodjenjeIDrugiZadatak_NeUlazeUPregled()
    {
        var student = AddStudent();
        Submit(student, taskId: Guid.NewGuid());
        Submit(AddStudent(offeringId: Guid.NewGuid()));

        var lists = await Lists();

        Assert.Multiple(() =>
        {
            Assert.That(lists.WithoutSubmission.Single().Student.MemberId, Is.EqualTo(student));
            Assert.That(lists.Unreviewed, Is.Empty);
            Assert.That(lists.Reviewed, Is.Empty);
        });
    }

    // --- Negativni ---

    [Test]
    public async Task NepostojeciZadatak_SveMetodeVracajuTaskNotFound()
    {
        var missing = Guid.NewGuid();

        var review = await _service.GetTaskSubmissionReviewAsync(missing, StaffId);
        var counts = await _service.GetStatusCountsForTaskAsync(missing, StaffId);
        var submissions = await _service.GetSubmissionsForTaskAsync(missing, StaffId);

        Assert.Multiple(() =>
        {
            Assert.That(review.Error, Is.EqualTo(SubmissionReviewErrors.TaskNotFound));
            Assert.That(counts.Error, Is.EqualTo(SubmissionReviewErrors.TaskNotFound));
            Assert.That(submissions.Error, Is.EqualTo(SubmissionReviewErrors.TaskNotFound));
            Assert.That(review.Value, Is.Null);
        });
    }

    [Test]
    public async Task NepostojecaPredaja_VracaSubmissionNotFound()
    {
        var result = await _service.GetSubmissionOverviewAsync(Guid.NewGuid(), StaffId);

        Assert.Multiple(() =>
        {
            Assert.That(result.IsSuccess, Is.False);
            Assert.That(result.Error, Is.EqualTo(SubmissionReviewErrors.SubmissionNotFound));
        });
    }

    [Test]
    public async Task NastavnikDrugogIzvodjenja_OdbijaSeUSvimMetodama()
    {
        var otherStaff = Guid.NewGuid();
        _store.AddStaff(otherStaff, Guid.NewGuid());
        var submission = Submit(AddStudent());

        var review = await _service.GetTaskSubmissionReviewAsync(TaskId, otherStaff);
        var counts = await _service.GetStatusCountsForTaskAsync(TaskId, otherStaff);
        var submissions = await _service.GetSubmissionsForTaskAsync(TaskId, otherStaff);
        var overview = await _service.GetSubmissionOverviewAsync(submission, otherStaff);

        Assert.Multiple(() =>
        {
            Assert.That(review.Error, Is.EqualTo(SubmissionAccessPolicy.NotAssignedToOfferingError));
            Assert.That(counts.Error, Is.EqualTo(SubmissionAccessPolicy.NotAssignedToOfferingError));
            Assert.That(submissions.Error, Is.EqualTo(SubmissionAccessPolicy.NotAssignedToOfferingError));
            Assert.That(overview.Error, Is.EqualTo(SubmissionAccessPolicy.AccessDeniedError));
        });
    }

    [Test]
    public async Task PrazanIdentitet_VracaUnauthenticated()
    {
        var review = await _service.GetTaskSubmissionReviewAsync(TaskId, Guid.Empty);
        var overview = await _service.GetSubmissionOverviewAsync(Submit(AddStudent()), Guid.Empty);

        Assert.Multiple(() =>
        {
            Assert.That(review.Error, Is.EqualTo(SubmissionAccessPolicy.UnauthenticatedError));
            Assert.That(overview.Error, Is.EqualTo(SubmissionAccessPolicy.UnauthenticatedError));
        });
    }

    [Test]
    public async Task BezPrava_PodaciOStudentimaIPredajamaSeNeCitaju()
    {
        var students = new Mock<IOfferingStudentReader>(MockBehavior.Strict);
        var works = new Mock<ISubmittedWorkReader>(MockBehavior.Strict);
        var statuses = new Mock<IReviewStatusReader>(MockBehavior.Strict);

        var service = new SubmissionOverviewService(
            _store, students.Object, works.Object, statuses.Object, _store);

        var result = await service.GetTaskSubmissionReviewAsync(TaskId, Guid.NewGuid());

        Assert.That(result.Error, Is.EqualTo(SubmissionAccessPolicy.NotAssignedToOfferingError));
    }

    [Test]
    public async Task GreskaCitacaStanja_PrenosiSeKaoRezultat()
    {
        var submission = Submit(AddStudent());
        var statuses = new Mock<IReviewStatusReader>();
        statuses
            .Setup(r => r.GetStatusesAsync(It.IsAny<IReadOnlyCollection<Guid>>()))
            .ReturnsAsync(Result<IReadOnlyDictionary<Guid, SubmissionStatus>>.Failure(
                SubmissionReviewErrors.UnknownReviewOutcome));
        var service = new SubmissionOverviewService(_store, _store, _store, statuses.Object, _store);

        var review = await service.GetTaskSubmissionReviewAsync(TaskId, StaffId);
        var counts = await service.GetStatusCountsForTaskAsync(TaskId, StaffId);
        var overview = await service.GetSubmissionOverviewAsync(submission, StaffId);

        Assert.Multiple(() =>
        {
            Assert.That(review.Error, Is.EqualTo(SubmissionReviewErrors.UnknownReviewOutcome));
            Assert.That(counts.Error, Is.EqualTo(SubmissionReviewErrors.UnknownReviewOutcome));
            Assert.That(overview.Error, Is.EqualTo(SubmissionReviewErrors.UnknownReviewOutcome));
        });
    }
}
