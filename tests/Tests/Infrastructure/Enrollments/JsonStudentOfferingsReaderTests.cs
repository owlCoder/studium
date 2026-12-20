using Domain.Courses;
using Domain.Enrollments;
using Domain.Offerings;
using Infrastructure.Enrollments;
using NUnit.Framework;

namespace Tests.Infrastructure.Enrollments;

// US-7.1: izvođenja studenta iz JSON fajla. Svaki test ima svoj fajl, koji se na kraju briše.
[TestFixture]
public sealed class JsonStudentOfferingsReaderTests
{
    private static readonly Guid Student = Guid.NewGuid();
    private static readonly Guid OtherStudent = Guid.NewGuid();

    private static readonly Course Ers = new(Guid.NewGuid(), "ERS", "Elementi razvoja softvera");
    private static readonly Course Oib = new(Guid.NewGuid(), "OIB", "Osnove informacione bezbednosti");

    private static readonly Offering ErsOffering = new(Guid.NewGuid(), Ers.Id, "2026/27");
    private static readonly Offering OibOffering = new(Guid.NewGuid(), Oib.Id, "2026/27");

    private string _path = string.Empty;

    [SetUp]
    public void SetUp()
    {
        _path = Path.Combine(Path.GetTempPath(), "izvodjenja-" + Guid.NewGuid().ToString("N") + ".json");
    }

    [TearDown]
    public void TearDown()
    {
        File.Delete(_path);
    }

    private JsonStudentOfferingsReader Reader(params Membership[] memberships)
    {
        StudentOfferingsJsonFile.EnsureCreated(_path, StudentOfferingsJsonFile.FromDomain(new[] { Ers, Oib }, new[] { ErsOffering, OibOffering }, memberships));
        return new JsonStudentOfferingsReader(_path);
    }

    private static Membership Enroll(Guid studentId, Offering offering, MembershipStatus status = MembershipStatus.Active) =>
        new(Guid.NewGuid(), studentId, offering.Id, status);

    [Test]
    public async Task Student_DobijaSvojaIzvodjenja_SaNazivomIGodinom()
    {
        var reader = Reader(Enroll(Student, ErsOffering), Enroll(OtherStudent, OibOffering));

        var result = await reader.ListActiveForStudentAsync(Student);

        Assert.Multiple(() =>
        {
            Assert.That(result, Has.Count.EqualTo(1));
            Assert.That(result[0].CourseName, Is.EqualTo("Elementi razvoja softvera"));
            Assert.That(result[0].AcademicYear, Is.EqualTo("2026/27"));
        });
    }

    [Test]
    public async Task PrekinutoClanstvo_SeIzostavlja()
    {
        var reader = Reader(Enroll(Student, ErsOffering), Enroll(Student, OibOffering, MembershipStatus.Terminated));

        var result = await reader.ListActiveForStudentAsync(Student);

        Assert.That(result.Select(x => x.OfferingId), Is.EqualTo(new[] { ErsOffering.Id }));
    }

    [Test]
    public async Task DvostrukiUpis_VracaSeJednom()
    {
        var reader = Reader(Enroll(Student, ErsOffering), Enroll(Student, ErsOffering));

        var result = await reader.ListActiveForStudentAsync(Student);

        Assert.That(result, Has.Count.EqualTo(1));
    }

    [Test]
    public async Task StudentBezClanstava_DobijaPraznuListu()
    {
        var reader = Reader(Enroll(OtherStudent, ErsOffering));

        var result = await reader.ListActiveForStudentAsync(Student);

        Assert.That(result, Is.Empty);
    }

    [Test]
    public async Task BezFajla_MigracijaPraviFajl_APostojeciFajlSeNePrepisuje()
    {
        Reader(Enroll(Student, ErsOffering));

        var reader = Reader(Enroll(Student, OibOffering));
        var result = await reader.ListActiveForStudentAsync(Student);

        Assert.Multiple(() =>
        {
            Assert.That(File.Exists(_path), Is.True);
            Assert.That(result.Select(x => x.OfferingId), Is.EqualTo(new[] { ErsOffering.Id }));
        });
    }
}
