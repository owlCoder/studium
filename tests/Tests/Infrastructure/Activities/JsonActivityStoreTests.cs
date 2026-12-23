using Application.Activities;
using Domain.Activities;
using Infrastructure.Activities;
using NUnit.Framework;

namespace Tests.Infrastructure.Activities;

// US-7.3, US-7.9: trajno skladište aktivnosti u JSON fajlu. Svaki test ima svoj fajl, koji se na kraju briše.
[TestFixture]
public sealed class JsonActivityStoreTests
{
    private static readonly DateTimeOffset Now = new(2026, 12, 1, 10, 0, 0, TimeSpan.Zero);

    private readonly Guid _offering = Guid.NewGuid();
    private readonly Guid _student = Guid.NewGuid();
    private string _path = string.Empty;

    [SetUp]
    public void SetUp()
    {
        _path = Path.Combine(Path.GetTempPath(), "aktivnosti-" + Guid.NewGuid().ToString("N") + ".json");
    }

    [TearDown]
    public void TearDown()
    {
        File.Delete(_path);
    }

    private Activity Task(Guid offeringId) =>
        new(Guid.NewGuid(), offeringId, "assignment", isPublished: true, deadline: Now.AddDays(7));

    [Test] // Trajno: drugi primerak skladišta nad istim fajlom vidi upisane podatke
    public async Task AddActivity_WhenValid_IsReadByNewStoreOnSameFile()
    {
        // Arrange
        var activity = Task(_offering);
        new JsonActivityStore(_path).AddActivity(activity);

        // Act
        var read = await new JsonActivityStore(_path).ListForOfferingAsync(_offering);

        // Assert
        Assert.Multiple(() =>
        {
            Assert.That(read, Has.Count.EqualTo(1));
            Assert.That(read[0].Id, Is.EqualTo(activity.Id));
            Assert.That(read[0].ActivityType, Is.EqualTo("assignment"));
            Assert.That(read[0].Deadline, Is.EqualTo(activity.Deadline));
        });
    }

    [Test]
    public async Task AddActivity_WhenIdIsMissing_ReturnsCodeAndStoresNothing()
    {
        // Arrange
        var store = new JsonActivityStore(_path);

        // Act
        var result = store.AddActivity(new Activity(Guid.Empty, _offering, "assignment", true, Now));

        // Assert
        Assert.Multiple(async () =>
        {
            Assert.That(result.Error, Is.EqualTo(ActivityErrorCodes.ActivityRequired));
            Assert.That(await store.ListForOfferingAsync(_offering), Is.Empty);
        });
    }

    [Test]
    public void AddSubmission_WhenActivityDoesNotExist_ReturnsActivityNotFound()
    {
        // Arrange
        var store = new JsonActivityStore(_path);

        // Act
        var result = store.AddSubmission(new ActivitySubmission(Guid.NewGuid(), Guid.NewGuid(), _student));

        // Assert
        Assert.That(result.Error, Is.EqualTo(OpenActivityErrorCodes.ActivityNotFound));
    }

    [Test]
    public async Task ListForStudentAsync_WhenOthersHaveSubmissions_ReturnsOnlyThatStudentOnThatOffering()
    {
        // Arrange
        var store = new JsonActivityStore(_path);
        var mine = Task(_offering);
        var otherOffering = Task(Guid.NewGuid());
        store.AddActivity(mine);
        store.AddActivity(otherOffering);
        store.AddSubmission(new ActivitySubmission(Guid.NewGuid(), mine.Id, _student));
        store.AddSubmission(new ActivitySubmission(Guid.NewGuid(), mine.Id, Guid.NewGuid()));
        store.AddSubmission(new ActivitySubmission(Guid.NewGuid(), otherOffering.Id, _student));

        // Act
        var submissions = await store.ListForStudentAsync(_student, _offering);

        // Assert
        Assert.Multiple(() =>
        {
            Assert.That(submissions, Has.Count.EqualTo(1));
            Assert.That(submissions[0].ActivityId, Is.EqualTo(mine.Id));
        });
    }

    [Test] // Stanje predaje se čuva: povučena predaja posle čitanja i dalje ne važi
    public async Task AddSubmission_WhenWithdrawn_IsReadBackAsNotValid()
    {
        // Arrange
        var store = new JsonActivityStore(_path);
        var activity = Task(_offering);
        store.AddActivity(activity);
        store.AddSubmission(new ActivitySubmission(Guid.NewGuid(), activity.Id, _student, ActivitySubmissionState.Withdrawn));

        // Act
        var submissions = await new JsonActivityStore(_path).ListForStudentAsync(_student, _offering);

        // Assert
        Assert.Multiple(() =>
        {
            Assert.That(submissions[0].State, Is.EqualTo(ActivitySubmissionState.Withdrawn));
            Assert.That(submissions[0].IsValid, Is.False);
        });
    }

    [Test] // US-7.9: drugi rok za istog studenta i aktivnost zamenjuje prvi
    public async Task SetIndividualDeadline_WhenSetTwice_KeepsOnlyNewest()
    {
        // Arrange
        var store = new JsonActivityStore(_path);
        var activity = Task(_offering);
        store.AddActivity(activity);
        store.SetIndividualDeadline(new IndividualDeadline(activity.Id, _student, Now.AddDays(9)));

        // Act
        store.SetIndividualDeadline(new IndividualDeadline(activity.Id, _student, Now.AddDays(12)));
        var deadlines = await store.ListIndividualDeadlinesAsync(_student, _offering);

        // Assert
        Assert.Multiple(() =>
        {
            Assert.That(deadlines, Has.Count.EqualTo(1));
            Assert.That(deadlines[0].Deadline, Is.EqualTo(Now.AddDays(12)));
        });
    }

    [Test] // Migracija ne briše postojeće podatke
    public async Task EnsureCreated_WhenFileExists_DoesNotOverwriteData()
    {
        // Arrange
        var activity = Task(_offering);
        new JsonActivityStore(_path).AddActivity(activity);

        // Act
        ActivitiesJsonFile.EnsureCreated(_path, new ActivitiesJsonFile.Content());
        var read = await new JsonActivityStore(_path).ListForOfferingAsync(_offering);

        // Assert
        Assert.That(read, Has.Count.EqualTo(1));
    }

    [Test]
    public async Task ListForOfferingAsync_WhenFileDoesNotExist_ReturnsEmptyList()
    {
        // Act
        var read = await new JsonActivityStore(_path).ListForOfferingAsync(_offering);

        // Assert
        Assert.That(read, Is.Empty);
    }
}
