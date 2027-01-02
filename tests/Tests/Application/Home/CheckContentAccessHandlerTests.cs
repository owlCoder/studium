using Application.Engagements;
using Application.Enrollments;
using Application.Home;
using Domain.Activities;
using Domain.Dashboard;
using Domain.Staff;
using Infrastructure.Activities;
using Moq;
using NUnit.Framework;

namespace Tests.Application.Home;


[TestFixture]
public sealed class CheckContentAccessHandlerTests
{
    private static readonly DateTimeOffset Deadline = new(2026, 12, 1, 23, 59, 0, TimeSpan.Zero);

    private readonly Guid _student = Guid.NewGuid();
    private readonly Guid _assistant = Guid.NewGuid();
    private readonly Guid _stranger = Guid.NewGuid();
    private readonly Guid _ers = Guid.NewGuid();
    private readonly Guid _oib = Guid.NewGuid();

    private static readonly FeatureRegistry AssignmentsOnly = new(new[]
    {
        new SupportedActivityType("assignment", FunctionalArea.Assignments,
            "/offerings/{offeringId}/assignments/{itemId}")
    });

    private InMemoryActivityStore _store = new();
    private Mock<IStaffOfferingsReader> _staff = new();
    private Mock<IStudentOfferingsReader> _students = new();

    [SetUp]
    public void SetUp()
    {
        _store = new InMemoryActivityStore();
        _staff = new Mock<IStaffOfferingsReader>();
        _students = new Mock<IStudentOfferingsReader>();

        _staff.Setup(x => x.ListActiveForUserAsync(It.IsAny<Guid>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(Array.Empty<TeachingOfferingDto>());
        _students.Setup(x => x.ListActiveForStudentAsync(It.IsAny<Guid>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(Array.Empty<EnrolledOfferingDto>());

        _students.Setup(x => x.ListActiveForStudentAsync(_student, It.IsAny<CancellationToken>()))
            .ReturnsAsync(new[] { new EnrolledOfferingDto(_ers, "Elementi razvoja softvera", "2026/27") });
        _staff.Setup(x => x.ListActiveForUserAsync(_assistant, It.IsAny<CancellationToken>()))
            .ReturnsAsync(new[] { new TeachingOfferingDto(_ers, "Elementi razvoja softvera", "2026/27", Responsibility.Assistant) });
    }

    private CheckContentAccessHandler Handler() =>
        new(new ListMyOfferingsHandler(_staff.Object, _students.Object), _store, _store, AssignmentsOnly);

    private Guid AddTask(Guid offeringId, bool published = true, string type = "assignment")
    {
        var id = Guid.NewGuid();
        _store.AddActivity(new Activity(id, offeringId, type, published, Deadline));
        return id;
    }

    [Test]
    public async Task UpisanStudent_OtvaraSvojPredmet()
    {
        var access = await Handler().ForOfferingAsync(_student, _ers);

        Assert.Multiple(() =>
        {
            Assert.That(access.IsSuccess, Is.True);
            Assert.That(access.Value, Has.Property("CourseName").EqualTo("Elementi razvoja softvera"));
            Assert.That(access.Value, Has.Property("Role").Empty);
        });
    }

    [Test]
    public async Task Saradnik_OtvaraPredmetSaUlogom()
    {
        var access = await Handler().ForOfferingAsync(_assistant, _ers);

        Assert.That(access.Value, Has.Property("Role").EqualTo("Assistant"));
    }

    [Test]
    public async Task KorisnikBezClanstva_NeOtvaraTudjiPredmetNiZadatak()
    {
        var taskId = AddTask(_ers);

        var offering = await Handler().ForOfferingAsync(_stranger, _ers);
        var assignment = await Handler().ForAssignmentAsync(_stranger, _ers, taskId);

        Assert.Multiple(() =>
        {
            Assert.That(offering.Error, Is.EqualTo(HomeErrorCodes.ContentNotFound));
            Assert.That(assignment.Error, Is.EqualTo(HomeErrorCodes.ContentNotFound));
        });
    }

    [Test]
    public async Task UpisanStudent_OtvaraObjavljenZadatak()
    {
        var taskId = AddTask(_ers);

        var access = await Handler().ForAssignmentAsync(_student, _ers, taskId);

        Assert.Multiple(() =>
        {
            Assert.That(access.IsSuccess, Is.True);
            Assert.That(access.Value, Has.Property("ActivityId").EqualTo(taskId));
            Assert.That(access.Value, Has.Property("Deadline").EqualTo(Deadline));
        });
    }

    [Test]
    public async Task StudentNeOtvaraNacrtZadatka_NiPrekoRucnoUpisaneVeze()
    {
        var draft = AddTask(_ers, published: false);

        var access = await Handler().ForAssignmentAsync(_student, _ers, draft);

        Assert.That(access.Error, Is.EqualTo(HomeErrorCodes.ContentNotFound));
    }

    [Test]
    public async Task Saradnik_OtvaraNacrtNaSvomIzvodjenju()
    {
        var draft = AddTask(_ers, published: false);

        var access = await Handler().ForAssignmentAsync(_assistant, _ers, draft);

        Assert.Multiple(() =>
        {
            Assert.That(access.IsSuccess, Is.True);
            Assert.That(access.Value, Has.Property("IsPublished").False);
        });
    }

    [Test]
    public async Task ZadatakDrugogIzvodjenja_SeNeOtvaraPrekoMogPredmeta()
    {
        var otherTask = AddTask(_oib);

        var access = await Handler().ForAssignmentAsync(_student, _ers, otherTask);

        Assert.That(access.Error, Is.EqualTo(HomeErrorCodes.ContentNotFound));
    }

    [Test]
    public async Task NepodrzanaVrsta_SeNeOtvara()
    {
        var quiz = AddTask(_ers, type: "quiz");

        var access = await Handler().ForAssignmentAsync(_student, _ers, quiz);

        Assert.That(access.Error, Is.EqualTo(HomeErrorCodes.ContentNotFound));
    }

    [Test]
    public async Task UpisanStudent_OtvaraPodrzanDeoPredmeta()
    {
        var access = await Handler().ForAreaAsync(_student, _ers, "assignments");

        Assert.Multiple(() =>
        {
            Assert.That(access.IsSuccess, Is.True);
            Assert.That(access.Value, Has.Property("Area").EqualTo("assignments"));
            Assert.That(access.Value, Has.Property("CourseName").EqualTo("Elementi razvoja softvera"));
        });
    }

    [TestCase("materials")]   // postoji kao oblast, ali nije dostupna u ovom registru
    [TestCase("quizzes")]     // ne postoji
    [TestCase("3")]           // broj nije ime oblasti
    public async Task NepodrzanDeoPredmeta_SeNeOtvara(string area)
    {
        var access = await Handler().ForAreaAsync(_student, _ers, area);

        Assert.That(access.Error, Is.EqualTo(HomeErrorCodes.ContentNotFound));
    }

    [Test]
    public async Task KorisnikBezClanstva_NeOtvaraDeoTudjegPredmeta()
    {
        var access = await Handler().ForAreaAsync(_stranger, _ers, "assignments");

        Assert.That(access.Error, Is.EqualTo(HomeErrorCodes.ContentNotFound));
    }


    [Test]
    public async Task PrazniIdentifikatori_VracajuKodGreske()
    {
        var noUser = await Handler().ForOfferingAsync(Guid.Empty, _ers);
        var noOffering = await Handler().ForOfferingAsync(_student, Guid.Empty);
        var noActivity = await Handler().ForAssignmentAsync(_student, _ers, Guid.Empty);

        Assert.Multiple(() =>
        {
            Assert.That(noUser.Error, Is.EqualTo(HomeErrorCodes.UserRequired));
            Assert.That(noOffering.Error, Is.EqualTo(HomeErrorCodes.OfferingRequired));
            Assert.That(noActivity.Error, Is.EqualTo(HomeErrorCodes.ActivityRequired));
            Assert.That(noUser.Value, Has.Property("CourseName").Empty);
            Assert.That(noActivity.Value, Has.Property("ActivityType").Empty);
        });
    }
}
