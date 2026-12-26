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
public sealed class JsonStaffOfferingsReaderTests
{
    private static readonly Guid Teacher = Guid.NewGuid();
    private static readonly Guid Assistant = Guid.NewGuid();
    private static readonly Guid Admin = Guid.NewGuid();
    private static readonly DateTimeOffset RemovedAt = new(2026, 10, 1, 8, 0, 0, TimeSpan.Zero);

    private static readonly Course Ers = new(Guid.NewGuid(), "ERS", "Elementi razvoja softvera");
    private static readonly Course Oib = new(Guid.NewGuid(), "OIB", "Osnove informacione bezbednosti");

    private static readonly Offering ErsOffering = new(Guid.NewGuid(), Ers.Id, "2026/27");
    private static readonly Offering OibOffering = new(Guid.NewGuid(), Oib.Id, "2026/27");

    private string _path = string.Empty;

    [SetUp]
    public void SetUp()
    {
        _path = Path.Combine(Path.GetTempPath(), "angazovanja-" + Guid.NewGuid().ToString("N") + ".json");
    }

    [TearDown]
    public void TearDown()
    {
        File.Delete(_path);
    }


    private JsonStaffOfferingsReader Reader(params TeachingAssignment[] assignments)
    {
        StaffOfferingsJsonFile.EnsureCreated(_path, StaffOfferingsJsonFile.FromDomain(new[] { Ers, Oib }, new[] { ErsOffering, OibOffering }, assignments));
        return new JsonStaffOfferingsReader(_path);


    }

    private static TeachingAssignment Assign(Guid userId, Offering offering, Responsibility role) =>
        new(Guid.NewGuid(), offering.Id, userId, role);



    [Test]
    public async Task ListActive_WhenUserHasAssignments_ReturnsOfferingsWithRole()
    {
        // Arrange
        var reader = Reader(Assign(Teacher, ErsOffering, Responsibility.ResponsibleTeacher), Assign(Assistant, OibOffering, Responsibility.Assistant));

        // Act
        var result = await reader.ListActiveForUserAsync(Teacher);

        // Assert
        Assert.Multiple(() =>
        {
            Assert.That(result, Has.Count.EqualTo(1));
            Assert.That(result[0].OfferingId, Is.EqualTo(ErsOffering.Id));
            Assert.That(result[0].CourseName, Is.EqualTo("Elementi razvoja softvera"));
            Assert.That(result[0].AcademicYear, Is.EqualTo("2026/27"));
            Assert.That(result[0].Role, Is.EqualTo(Responsibility.ResponsibleTeacher));
        });
    }

    [Test] 
    public async Task ListActive_WhenAssignmentIsRemoved_SkipsItButKeepsItInFile()
    {
        var removed = new TeachingAssignment(Guid.NewGuid(), ErsOffering.Id, Assistant, Responsibility.Assistant, Admin, RemovedAt);
        var reader = Reader(removed, Assign(Assistant, OibOffering, Responsibility.Assistant));

        var result = await reader.ListActiveForUserAsync(Assistant);
        var stored = StaffOfferingsJsonFile.Read(_path);

        Assert.Multiple(() =>
        {
            Assert.That(result.Select(row => row.OfferingId), Is.EqualTo(new[] { OibOffering.Id }));
            Assert.That(stored.Assignments, Has.Count.EqualTo(2));
            Assert.That(stored.Assignments.Single(row => row.Id == removed.Id).RemovedBy, Is.EqualTo(Admin));
        });
    }

    [Test]
    public async Task ListActive_WhenUserHasNoAssignments_ReturnsEmptyList()
    {
        var reader = Reader(Assign(Teacher, ErsOffering, Responsibility.Teacher));

        var result = await reader.ListActiveForUserAsync(Assistant);

        Assert.That(result, Is.Empty);
    }


    [Test]
    public async Task ListActive_WhenAssignmentIsInvalid_SkipsIt()
    {

        var reader = Reader(Assign(Teacher, ErsOffering, Responsibility.Unknown), Assign(Teacher, OibOffering, Responsibility.Teacher));

        var result = await reader.ListActiveForUserAsync(Teacher);

        Assert.That(result.Select(row => row.OfferingId), Is.EqualTo(new[] { OibOffering.Id }));
    }



    [Test]
    public async Task ListActive_WhenOfferingIsUnknown_SkipsIt()
    {
        var unknownOffering = new Offering(Guid.NewGuid(), Ers.Id, "2026/27");
        var reader = Reader(Assign(Teacher, unknownOffering, Responsibility.Teacher), Assign(Teacher, ErsOffering, Responsibility.Teacher));

        var result = await reader.ListActiveForUserAsync(Teacher);

        Assert.That(result.Select(row => row.OfferingId), Is.EqualTo(new[] { ErsOffering.Id }));
    }

    [Test]
    public async Task ListActive_WhenFileIsMissing_ReturnsEmptyList()
    {
        var reader = new JsonStaffOfferingsReader(_path);

        var result = await reader.ListActiveForUserAsync(Teacher);

        Assert.That(result, Is.Empty);
    }

    [Test] 
    public async Task EnsureCreated_WhenFileExists_DoesNotOverwriteIt()
    {

        Reader(Assign(Teacher, ErsOffering, Responsibility.Teacher));


        var reader = Reader(Assign(Teacher, OibOffering, Responsibility.Teacher));
        var result = await reader.ListActiveForUserAsync(Teacher);

        Assert.Multiple(() =>
        {
            Assert.That(File.Exists(_path), Is.True);
            Assert.That(result.Select(row => row.OfferingId), Is.EqualTo(new[] { ErsOffering.Id }));
        });
    }



    [TestCase("{ ovo nije json")]
    [TestCase("{\"version\":1,\"courses\":null,\"offerings\":null,\"assignments\":null}")]
    [TestCase("{\"version\":99,\"courses\":[],\"offerings\":[],\"assignments\":[]}")]
    public async Task ListActive_WhenFileIsDamaged_ReturnsEmptyList(string json)
    {
        File.WriteAllText(_path, json);
        var reader = new JsonStaffOfferingsReader(_path);

        var result = await reader.ListActiveForUserAsync(Teacher);

        Assert.That(result, Is.Empty);
    }

    [Test] 
    public void EnsureCreated_WhenFileIsDamaged_DoesNotOverwriteIt()
    {
        File.WriteAllText(_path, "{ ovo nije json");

        Reader(Assign(Teacher, ErsOffering, Responsibility.Teacher));

        Assert.That(File.ReadAllText(_path), Is.EqualTo("{ ovo nije json"));
    }

    [Test] 
    public async Task ListActive_WhenTableHasNullRow_SkipsItAndReturnsTheRest()
    {
        Reader(Assign(Teacher, ErsOffering, Responsibility.Teacher));
        File.WriteAllText(_path, File.ReadAllText(_path).Replace("\"assignments\": [", "\"assignments\": [ null,"));
        var reader = new JsonStaffOfferingsReader(_path);

        var result = await reader.ListActiveForUserAsync(Teacher);

        Assert.That(result.Select(row => row.OfferingId), Is.EqualTo(new[] { ErsOffering.Id }));
    }



}

