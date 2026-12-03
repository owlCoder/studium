
using System.Text;
using Application;
using Application.Courses;
using Application.Groups;
using Infrastructure;
using Infrastructure.Demo;

Console.OutputEncoding = Encoding.UTF8;

if (args.Length > 0 && args[0] == "--st-019")
{
    Console.WriteLine("STUDIUM | ST-019: Grupe studenta");

    var membershipRepository = new InMemoryGroupMembershipRepository();
    var groupRepository = new InMemoryGroupRepository(DemoData.CreateGroups());

    var studentId = DemoData.ActiveStudentId;
    var startDate = DateTime.UtcNow;

    await membershipRepository.AddAsync(
        new Domain.Entities.GroupMembership
        {
            Id = Guid.NewGuid(),
            GroupId = DemoData.LecturesGroupId,
            StudentId = studentId,
            StartDate = startDate
        },
        CancellationToken.None);

    await membershipRepository.AddAsync(
        new Domain.Entities.GroupMembership
        {
            Id = Guid.NewGuid(),
            GroupId = DemoData.ExercisesGroupId,
            StudentId = studentId,
            StartDate = startDate
        },
        CancellationToken.None);

    var handler = new ListStudentGroupsHandler(
        membershipRepository,
        groupRepository);

    var groups = await handler.HandleAsync(
        studentId,
        CancellationToken.None);

    Console.WriteLine($"Student: {studentId}");
    Console.WriteLine("Grupe kojima student pripada:");

    foreach (var group in groups)
    {
        Console.WriteLine($"{group.Name} — {group.Type}");
    }

    return;
}

Console.WriteLine("STUDIUM | Demonstracija čitanja kataloga (nije ST-003)");

var courseHandler = new ListCoursesHandler(DemoData.CreateCourseReader());
var courses = await courseHandler.HandleAsync();

foreach (var course in courses)
    Console.WriteLine($"{course.Code} — {course.Name}");

Console.WriteLine("Sledeći korak: implementirati dodeljene zahteve iz specifikacije.");

