using Application.Activities;
using Application.Engagements;
using Application.Enrollments;
using Application.Home;
using Domain.Courses;
using Domain.Dashboard;
using Domain.Enrollments;
using Domain.Offerings;
using Domain.Staff;
using Infrastructure.Dashboard;
using Infrastructure.Engagements;
using Infrastructure.Enrollments;

namespace Tests.Acceptance;

internal sealed class St007Scenario
{
    public static readonly Guid StudentId = Guid.Parse("bbbbbbbb-0000-0000-0000-000000000001");

    private readonly List<Course> _courses = new();
    private readonly List<Offering> _offerings = new();
    private readonly List<Membership> _memberships = new();

    public MutableActivitySource Activities { get; } = new();

    public Guid AddEnrolledOffering(string code, string courseName, string academicYear = "2026/27")
    {
        var course = new Course(Guid.NewGuid(), code, courseName);
        var offering = new Offering(Guid.NewGuid(), course.Id, academicYear);
        _courses.Add(course);
        _offerings.Add(offering);
        _memberships.Add(new Membership(Guid.NewGuid(), StudentId, offering.Id));
        return offering.Id;
    }

    public GetHomeOverviewHandler CreateHandler(TimeProvider time)
    {
        var registry = new FeatureRegistry(SupportedFeatures.ActivityTypes);
        var students = CreateStudentReader();
        var staff = new InMemoryStaffOfferingsReader(_courses, _offerings, Array.Empty<TeachingAssignment>());
        var counter = new OpenActivityCounter(Activities, Activities, Activities, registry, time);
        var openTasks = new OpenTaskLinkReader(Activities, Activities, Activities, registry, time);

        return new GetHomeOverviewHandler(new ListMyOfferingsHandler(staff, students), counter, registry, openTasks);
    }

    // US-7.1: izvođenja su u JSON fajlu
    public IStudentOfferingsReader CreateStudentReader()
    {
        var path = Path.Combine(Path.GetTempPath(), "st007-izvodjenja-" + Guid.NewGuid().ToString("N") + ".json");
        StudentOfferingsJsonFile.EnsureCreated(path, StudentOfferingsJsonFile.FromDomain(_courses, _offerings, _memberships));
        return new JsonStudentOfferingsReader(path);
    }
}
