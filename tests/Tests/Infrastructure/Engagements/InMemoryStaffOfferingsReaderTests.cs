using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using Domain.Courses;
using Domain.Offerings;
using Domain.Staff;
using Infrastructure.Engagements;
using NUnit.Framework;

namespace Tests.Infrastructure.Engagements;

[TestFixture]
public sealed class InMemoryStaffOfferingsReaderTests
{
    private static readonly Guid Ana = Guid.NewGuid();    // asistentkinja
    private static readonly Guid Marko = Guid.NewGuid();  // nastavnik
    private static readonly Guid Admin = Guid.NewGuid();  // ko uklanja saradnika
    private static readonly DateTimeOffset RemovedAt = new(2026, 10, 1, 8, 0, 0, TimeSpan.Zero);

    private readonly Course _ers = new(Guid.NewGuid(), "ERS", "Elementi razvoja softvera");
    private readonly Course _oib = new(Guid.NewGuid(), "OIB", "Osnove informacione bezbednosti");
    private readonly Course _bp = new(Guid.NewGuid(), "BP", "Baze podataka");

    private Offering _ersOffering = new(Guid.Empty, Guid.Empty, string.Empty);
    private Offering _oibOffering = new(Guid.Empty, Guid.Empty, string.Empty);
    private Offering _bpOffering = new(Guid.Empty, Guid.Empty, string.Empty);

    [SetUp]
    public void SetUp()
    {
        _ersOffering = new Offering(Guid.NewGuid(), _ers.Id, "2026/27");
        _oibOffering = new Offering(Guid.NewGuid(), _oib.Id, "2026/27");
        _bpOffering = new Offering(Guid.NewGuid(), _bp.Id, "2026/27");
    }

    private InMemoryStaffOfferingsReader Reader(params TeachingAssignment[] assignments) =>
        new(new[] { _ers, _oib, _bp }, new[] { _ersOffering, _oibOffering, _bpOffering }, assignments);

    private static TeachingAssignment Assign(Guid userId, Offering offering, Responsibility role) =>
        new(Guid.NewGuid(), offering.Id, userId, role);

    [Test] // Test iz zadatka US-7.2
    public async Task ListActive_WhenAssistantIsNotOnOffering_DoesNotReturnIt()
    {

        var reader = Reader(
            Assign(Ana, _oibOffering, Responsibility.Assistant),
            Assign(Marko, _ersOffering, Responsibility.ResponsibleTeacher));


        var result = await reader.ListActiveForUserAsync(Ana);


        Assert.Multiple(() =>
        {
            Assert.That(result.Select(x => x.OfferingId), Is.EqualTo(new[] { _oibOffering.Id }));
            Assert.That(result.Select(x => x.OfferingId), Does.Not.Contain(_ersOffering.Id));
        });
    }

    [Test]
    public async Task ListActive_WhenUserIsAssigned_ReturnsRoleCourseNameAndAcademicYear()
    {

        var reader = Reader(
            Assign(Marko, _ersOffering, Responsibility.ResponsibleTeacher),
            Assign(Marko, _oibOffering, Responsibility.Teacher),
            Assign(Ana, _oibOffering, Responsibility.Assistant));


        var marko = await reader.ListActiveForUserAsync(Marko);
        var ana = await reader.ListActiveForUserAsync(Ana);


        var ers = marko.Single(x => x.OfferingId == _ersOffering.Id);
        Assert.Multiple(() =>
        {
            Assert.That(marko, Has.Count.EqualTo(2));
            Assert.That(ers.Role, Is.EqualTo(Responsibility.ResponsibleTeacher));
            Assert.That(ers.CourseName, Is.EqualTo("Elementi razvoja softvera"));
            Assert.That(ers.AcademicYear, Is.EqualTo("2026/27"));
            Assert.That(marko.Single(x => x.OfferingId == _oibOffering.Id).Role, Is.EqualTo(Responsibility.Teacher));
            Assert.That(ana.Single().Role, Is.EqualTo(Responsibility.Assistant));
        });
    }

    [Test]
    public async Task ListActive_WhenAssignmentWasRemoved_OmitsThatOffering()
    {
        var removed = new TeachingAssignmentService().Remove(Assign(Ana, _bpOffering, Responsibility.Assistant), Admin, RemovedAt).Value is TeachingAssignment value ? value : new TeachingAssignment();
        var reader = Reader(Assign(Ana, _oibOffering, Responsibility.Assistant), removed);

        var result = await reader.ListActiveForUserAsync(Ana);


        Assert.That(result.Select(x => x.OfferingId), Is.EqualTo(new[] { _oibOffering.Id }));
    }

    [Test]
    public async Task ListActive_WhenUserHasNoAssignments_ReturnsEmptyList()
    {
 
        var reader = Reader(Assign(Marko, _ersOffering, Responsibility.Teacher));

        var result = await reader.ListActiveForUserAsync(Ana);

        Assert.That(result, Is.Empty);
    }

    [Test] // Isti ID izvođenja dvaput u podacima ne ruši čitač; zadržava se prvi zapis.
    public async Task Constructor_WhenOfferingIdIsDuplicated_KeepsFirstWithoutException()
    {
        var duplicate = new Offering(_ersOffering.Id, _oib.Id, "2026/27");
        var reader = new InMemoryStaffOfferingsReader(
            new[] { _ers, _oib },
            new[] { _ersOffering, duplicate },
            new[] { Assign(Ana, _ersOffering, Responsibility.Assistant) });

        var result = await reader.ListActiveForUserAsync(Ana);


        Assert.That(result.Select(x => x.CourseName), Is.EqualTo(new[] { "Elementi razvoja softvera" }));
    }

    [Test]
    public async Task ListActive_WhenOfferingIsUnknown_SkipsOnlyThatAssignment()
    {
        var unknown = new Offering(Guid.NewGuid(), _ers.Id, "2026/27");
        var reader = Reader(Assign(Ana, unknown, Responsibility.Assistant), Assign(Ana, _oibOffering, Responsibility.Assistant));

        var result = await reader.ListActiveForUserAsync(Ana);

        Assert.That(result.Select(x => x.OfferingId), Is.EqualTo(new[] { _oibOffering.Id }));
    }

    [Test] // Čitanje iz memorije je trenutno; otkazan zahtev ne izaziva izuzetak.
    public async Task ListActive_WhenRequestIsCancelled_DoesNotThrow()
    {

        var reader = Reader(Assign(Ana, _oibOffering, Responsibility.Assistant));
        using var source = new CancellationTokenSource();
        source.Cancel();

        var result = await reader.ListActiveForUserAsync(Ana, source.Token);

        Assert.That(result, Has.Count.EqualTo(1));
    }

    [Test] // Angažovanje bez poznate uloge ne prolazi Validate, pa se ne prikazuje.
    public async Task ListActive_WhenAssignmentIsInvalid_SkipsIt()
    {
        // Arrange
        var reader = Reader(
            Assign(Ana, _oibOffering, Responsibility.Assistant),
            Assign(Ana, _bpOffering, Responsibility.Unknown));

        // Act
        var result = await reader.ListActiveForUserAsync(Ana);

        // Assert
        Assert.That(result.Select(x => x.OfferingId), Is.EqualTo(new[] { _oibOffering.Id }));
    }
}
