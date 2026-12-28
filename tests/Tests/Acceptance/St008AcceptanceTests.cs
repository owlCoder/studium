using Application.Announcements;
using Domain.Announcements;
using Domain.Courses;
using Domain.Enrollments;
using Domain.Offerings;
using Domain.Staff;
using Infrastructure.Announcements;
using Infrastructure.Engagements;
using Infrastructure.Enrollments;
using Moq;
using NUnit.Framework;

namespace Tests.Acceptance;

[TestFixture]
[Category("Acceptance")]
public sealed class St008AcceptanceTests
{
    private static readonly DateTimeOffset T0 = new(2026, 12, 1, 9, 0, 0, TimeSpan.Zero);

    [Test]
    public async Task NacrtObjavaIzmenaPovlacenje_BeleziVremeSvakogKoraka()
    {
        var s = new Scenario();
        var id = await s.DraftAsync("Kolokvijum", T0);
        var draft = await s.Announcements.FindByIdAsync(id);

        s.Clock.Now = T0.AddHours(1);
        var publish = await s.Publish.HandleAsync(Scenario.Teacher, id);
        var published = await s.Announcements.FindByIdAsync(id);

        s.Clock.Now = T0.AddHours(2);
        var edit = await s.Edit.HandleAsync(Scenario.Teacher, id, "Kolokvijum pomeren", "Novi termin je u petak.");
        var edited = await s.Announcements.FindByIdAsync(id);

        s.Clock.Now = T0.AddHours(3);
        var withdraw = await s.Withdraw.HandleAsync(Scenario.Teacher, id);
        var withdrawn = await s.Announcements.FindByIdAsync(id);

        Assert.Multiple(() =>
        {
            Assert.That(new[] { publish.IsSuccess, edit.IsSuccess, withdraw.IsSuccess }, Is.All.True);

            Assert.That(draft.State, Is.EqualTo(AnnouncementState.Draft));
            Assert.That(draft.CreatedAt, Is.EqualTo(T0));
            Assert.That(draft.IsPublishedAtSet, Is.False);

            Assert.That(published.State, Is.EqualTo(AnnouncementState.Published));
            Assert.That(published.PublishedAt, Is.EqualTo(T0.AddHours(1)));
            Assert.That(published.UpdatedAt, Is.EqualTo(T0.AddHours(1)));

            Assert.That(edited.Title, Is.EqualTo("Kolokvijum pomeren"));
            Assert.That(edited.UpdatedAt, Is.EqualTo(T0.AddHours(2)));
            Assert.That(edited.PublishedAt, Is.EqualTo(T0.AddHours(1)));
            Assert.That(edited.CreatedAt, Is.EqualTo(T0));

            Assert.That(withdrawn.State, Is.EqualTo(AnnouncementState.Withdrawn));
            Assert.That(withdrawn.UpdatedAt, Is.EqualTo(T0.AddHours(3)));
            Assert.That(withdrawn.PublishedAt, Is.EqualTo(T0.AddHours(1)));
        });
    }

    [Test]
    public async Task StudentVidiObjavljenaOdNajnovijeg()
    {
        var s = new Scenario();
        await s.PublishedAsync("Starije", T0);
        await s.PublishedAsync("Novije", T0.AddDays(1));
        await s.DraftAsync("Nacrt", T0.AddDays(2));

        var list = await s.StudentList.HandleAsync(Scenario.ErsStudent);

        Assert.That(list.Select(a => a.Title), Is.EqualTo(new[] { "Novije", "Starije" }));
    }

    [Test]
    public async Task StudentDrugogIzvodjenjaNeVidiObavestenja()
    {
        var s = new Scenario();
        await s.PublishedAsync("Samo za ERS", T0);

        var list = await s.StudentList.HandleAsync(Scenario.OibStudent);

        Assert.That(list, Is.Empty);
    }

    private sealed class Scenario
    {
        public static readonly Guid Teacher = Guid.Parse("aaaaaaaa-0000-0000-0000-000000000008");
        public static readonly Guid ErsStudent = Guid.Parse("bbbbbbbb-0000-0000-0000-000000000008");
        public static readonly Guid OibStudent = Guid.Parse("cccccccc-0000-0000-0000-000000000008");

        private readonly Guid _ers;

        public Clock Clock { get; } = new();
        public IAnnouncementRepository Announcements { get; }
        public CreateAnnouncementDraftHandler Create { get; }
        public PublishAnnouncementHandler Publish { get; }
        public EditAnnouncementHandler Edit { get; }
        public WithdrawAnnouncementHandler Withdraw { get; }
        public ListStudentAnnouncementsHandler StudentList { get; }

        public Scenario()
        {
            var ersCourse = new Course(Guid.NewGuid(), "ERS", "Elementi razvoja softvera");
            var oibCourse = new Course(Guid.NewGuid(), "OIB", "Osnove informacione bezbednosti");
            var ers = new Offering(Guid.NewGuid(), ersCourse.Id, "2026/27");
            var oib = new Offering(Guid.NewGuid(), oibCourse.Id, "2026/27");
            var courses = new[] { ersCourse, oibCourse };
            var offerings = new[] { ers, oib };
            _ers = ers.Id;

            var studentsFile = TempFile("st008-izvodjenja");
            StudentOfferingsJsonFile.EnsureCreated(studentsFile, StudentOfferingsJsonFile.FromDomain(courses, offerings, new[]
            {
                new Membership(Guid.NewGuid(), ErsStudent, ers.Id),
                new Membership(Guid.NewGuid(), OibStudent, oib.Id)
            }));
            var staff = new InMemoryStaffOfferingsReader(courses, offerings, new[]
            {
                new TeachingAssignment(Guid.NewGuid(), ers.Id, Teacher, Responsibility.Teacher)
            });
            // Nastavnik objavljuje bez posebnog prava objave (US-8.4), pa ovaj port ovde ne utiče na ishod.
            var access = new StaffAnnouncementAccess(staff, new Mock<IPublishRightReader>().Object);

            Announcements = new JsonAnnouncementRepository(TempFile("st008-obavestenja"), Array.Empty<Announcement>());
            Create = new CreateAnnouncementDraftHandler(Announcements, access, Clock);
            Publish = new PublishAnnouncementHandler(Announcements, access, Clock);
            Edit = new EditAnnouncementHandler(Announcements, access, Clock);
            Withdraw = new WithdrawAnnouncementHandler(Announcements, access, Clock);
            StudentList = new ListStudentAnnouncementsHandler(new JsonStudentOfferingsReader(studentsFile), Announcements);
        }

        public async Task<Guid> DraftAsync(string title, DateTimeOffset at)
        {
            Clock.Now = at;
            await Create.HandleAsync(Teacher, _ers, title, "Tekst obaveštenja.");
            var saved = await Announcements.ListByOfferingAsync(_ers);
            return saved.Single(a => a.Title == title).Id;
        }

        public async Task PublishedAsync(string title, DateTimeOffset at)
        {
            var id = await DraftAsync(title, at);
            await Publish.HandleAsync(Teacher, id);
        }

        private static string TempFile(string name) =>
            Path.Combine(Path.GetTempPath(), name + "-" + Guid.NewGuid().ToString("N") + ".json");
    }

    // Sat koji test pomera između koraka, da bi se proverilo vreme svakog prelaza.
    private sealed class Clock : TimeProvider
    {
        public DateTimeOffset Now { get; set; }

        public override DateTimeOffset GetUtcNow() => Now;
    }
}
