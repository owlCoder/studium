using Domain.Activities;
using Application.Home;
using Infrastructure.Dashboard;
using NUnit.Framework;
using Tests.Application.Activities;

namespace Tests.Acceptance;

[TestFixture]
[Category("Acceptance")]
public sealed class St007AcceptanceTests
{
    private static readonly DateTimeOffset Now = new(2026, 11, 20, 10, 0, 0, TimeSpan.Zero);

    [Test]
    public async Task StudentIzDvaPredmetaSaJednimOtvorenimZadatkom_VidiObaPredmetaIVezuKaZadatku()
    {
        var scenario = new St007Scenario();
        var ers = scenario.AddEnrolledOffering("ERS", "Elementi razvoja softvera");
        var oib = scenario.AddEnrolledOffering("OIB", "Osnove informacione bezbednosti");
        var taskId = Guid.NewGuid();
        scenario.Activities.Add(new Activity(taskId, ers, SupportedFeatures.Assignment,
            isPublished: true, deadline: Now.AddDays(7)));

        var overview = await Home(scenario.CreateHandler(new FixedTimeProvider(Now)));

        var ersCard = overview.Enrolled.Single(x => x.OfferingId == ers);
        var oibCard = overview.Enrolled.Single(x => x.OfferingId == oib);

        Assert.Multiple(() =>
        {
            Assert.That(overview.Enrolled.Select(x => x.CourseName), Is.EquivalentTo(new[]
            {
                "Elementi razvoja softvera",
                "Osnove informacione bezbednosti"
            }));
            Assert.That(ersCard.OpenActivities, Is.EqualTo(1));
            Assert.That(oibCard.OpenActivities, Is.EqualTo(0));

            // Veza ka zadacima predmeta i veza baš ka otvorenom zadatku (US-7.4, US-7.6, US-7.10).
            Assert.That(ersCard.Links.Select(l => l.Href), Does.Contain($"/offerings/{ers}/assignments"));
            Assert.That(ersCard.OpenTasks.Select(t => t.Href),
                Is.EqualTo(new[] { $"/offerings/{ers}/assignments/{taskId}" }));
            Assert.That(oibCard.OpenTasks, Is.Empty);
        });
    }

    [Test]
    public async Task PromenaRoka_OdmahSeVidiNaPocetnojStrani()
    {
        var scenario = new St007Scenario();
        var ers = scenario.AddEnrolledOffering("ERS", "Elementi razvoja softvera");
        var taskId = Guid.NewGuid();
        scenario.Activities.Add(new Activity(taskId, ers, SupportedFeatures.Assignment, true, Now.AddDays(2)));
        var handler = scenario.CreateHandler(new FixedTimeProvider(Now));

        var before = await Home(handler);
        scenario.Activities.ChangeDeadline(taskId, Now.AddHours(-1));   // rok pomeren u prošlost

        var afterShortening = await Home(handler);

        scenario.Activities.ChangeDeadline(taskId, Now.AddDays(5));     // rok ponovo produžen
        var afterExtension = await Home(handler);

        Assert.Multiple(() =>
        {
            Assert.That(before.Enrolled.Single().OpenActivities, Is.EqualTo(1));
            Assert.That(afterShortening.Enrolled.Single().OpenActivities, Is.EqualTo(0));
            Assert.That(afterExtension.Enrolled.Single().OpenActivities, Is.EqualTo(1));
        });
    }

    [Test]
    public async Task NemaKesa_SvakiZahtevPonovoCitaIzvorneEvidencije()
    {
        var scenario = new St007Scenario();
        var ers = scenario.AddEnrolledOffering("ERS", "Elementi razvoja softvera");
        var handler = scenario.CreateHandler(new FixedTimeProvider(Now));

        var empty = await Home(handler);
        var readsAfterFirst = scenario.Activities.ActivityReads;
        scenario.Activities.Add(new Activity(Guid.NewGuid(), ers, SupportedFeatures.Assignment, true, Now.AddDays(1)));
        var withTask = await Home(handler);

        Assert.Multiple(() =>
        {
            Assert.That(empty.Enrolled.Single().OpenActivities, Is.EqualTo(0));
            Assert.That(withTask.Enrolled.Single().OpenActivities, Is.EqualTo(1));
            Assert.That(scenario.Activities.ActivityReads, Is.GreaterThan(readsAfterFirst), "Drugi zahtev mora ponovo pročitati izvor.");
        });
    }

    // Početni pregled iz rezultata; ako ga nema, prazan pregled, pa provera padne.
    private static async Task<HomeOverviewDto> Home(GetHomeOverviewHandler handler) =>
        (await handler.HandleAsync(St007Scenario.StudentId)).Value is HomeOverviewDto home ? home : new HomeOverviewDto();
}
