using Application.Courses;
using Application.Engagements;
using Application.Enrollments;
using Application.Interfaces;
using Domain.Courses;
using Domain.Enrollments;
using Domain.Offerings;
using Domain.Staff;
using Infrastructure.Courses;
using Infrastructure.Engagements;
using Infrastructure.Enrollments;
using Infrastructure.Repositories;
// Integracija ST-007 i main: Enrollment postoji i u Domain.Entities (ovde) i u Domain.Enrollments (ST-006),
// pa se ovim alijasom jasno bira onaj koji koristi CreateEnrollments.
using Enrollment = Domain.Entities.Enrollment;

namespace Infrastructure.Demo;

public static class DemoData
{
    public static readonly Guid ErsId = Guid.Parse("11111111-1111-1111-1111-111111111111");
    public static readonly Guid OibId = Guid.Parse("22222222-2222-2222-2222-222222222222");

    public static readonly Guid ErsTeacherId = Guid.Parse("33333333-3333-3333-3333-333333333333");

    // ST-019/ST-020: demo identifikatori grupa i studenata.
    public static readonly Guid ErsCourseId = Guid.Parse("11111111-1111-1111-1111-111111111111");
    public static readonly Guid LecturesGroupId = Guid.Parse("aaaaaaaa-aaaa-aaaa-aaaa-aaaaaaaaaaaa");
    public static readonly Guid ExercisesGroupId = Guid.Parse("bbbbbbbb-bbbb-bbbb-bbbb-bbbbbbbbbbbb");
    public static readonly Guid ActiveStudentId = Guid.Parse("cccccccc-cccc-cccc-cccc-cccccccccccc");
    public static readonly Guid InactiveStudentId = Guid.Parse("dddddddd-dddd-dddd-dddd-dddddddddddd");

    public static ICourseReader CreateCourseReader()
    {
        return new InMemoryCourseReader(CreateDemoCourses());
    }

    public static InMemoryCourseStore CreateCourseStore()
    {
        var store = new InMemoryCourseStore();

        foreach (var course in CreateDemoCourses())
        {
            store.CoursesById.Add(course.Id, course);
        }

        return store;
    }

    private static Course[] CreateDemoCourses() => new[]
    {
        new Course(ErsId, "ERS", "Elementi razvoja softvera"),
        new Course(OibId, "OIB", "Osnove informacione bezbednosti")
    };

    public static IOfferingAccessReader CreateOfferingAccessReader()
    {
        return new InMemoryOfferingAccessReader(new[]
        {
            (ErsTeacherId, ErsId)
        });
    }

    public static IEnumerable<Domain.Entities.Group> CreateGroups()
    {
        return new[]
        {
            new Domain.Entities.Group
            {
                Id = LecturesGroupId,
                Name = "Grupa 1",
                Type = Domain.Entities.GroupType.Predavanja,
                CourseId = ErsCourseId
            },

            new Domain.Entities.Group
            {
                Id = ExercisesGroupId,
                Name = "Grupa 2",
                Type = Domain.Entities.GroupType.Vezbe,
                CourseId = ErsCourseId
            }
        };
    }

    public static IReadOnlyDictionary<Guid, bool> CreateStudentStatuses()
    {
        return new Dictionary<Guid, bool>
        {
            [ActiveStudentId] = true,
            [InactiveStudentId] = false
        };
    }

    public static IEnumerable<Enrollment> CreateEnrollments()
    {
        var prekinut = new Enrollment
        {
            OfferingId = ErsId,
            StudentId = Guid.Parse("aaaaaaaa-0000-0000-0000-000000000003")
        };
        prekinut.Terminate();

        return new List<Enrollment>
        {
            new Enrollment
            {
                Id = Guid.Parse("eeeeeeee-0000-0000-0000-000000000001"),
                OfferingId = ErsId,
                StudentId = Guid.Parse("aaaaaaaa-0000-0000-0000-000000000001")
            },
            new Enrollment
            {
                Id = Guid.Parse("eeeeeeee-0000-0000-0000-000000000002"),
                OfferingId = ErsId,
                StudentId = Guid.Parse("aaaaaaaa-0000-0000-0000-000000000002")
            },
            new Enrollment
            {
                Id = Guid.Parse("eeeeeeee-0000-0000-0000-000000000003"),
                OfferingId = OibId,
                StudentId = Guid.Parse("aaaaaaaa-0000-0000-0000-000000000001")
            },
            prekinut
        };
    }

    // ---------------- ST-007 (US-7.1, US-7.2) ----------------

    public static readonly Guid DemoStudentId = Guid.Parse("aaaaaaaa-0000-0000-0000-000000000001");

    // Početni podaci JSON fajla izvođenja (migracija US-7.1).
    public static StudentOfferingsJsonFile.Content CreateStudentOfferingsData()
    {

        var ers = new Course(Guid.Parse("11111111-1111-1111-1111-111111111111"),
            "ERS", "Elementi razvoja softvera");
        var oib = new Course(Guid.Parse("22222222-2222-2222-2222-222222222222"),
            "OIB", "Osnove informacione bezbednosti");

        var ersOffering = new Offering(Guid.Parse("33333333-0000-0000-0000-000000000001"), ers.Id, "2026/27");
        var oibOffering = new Offering(Guid.Parse("33333333-0000-0000-0000-000000000002"), oib.Id, "2026/27");
        var ersPrevious = new Offering(Guid.Parse("33333333-0000-0000-0000-000000000003"), ers.Id, "2025/26");

        return StudentOfferingsJsonFile.FromDomain(
            new[] { ers, oib },
            new[] { ersOffering, oibOffering, ersPrevious },
            new[]
            {

                new Membership(Guid.Parse("44444444-0000-0000-0000-000000000001"), DemoStudentId, ersOffering.Id),
                new Membership(Guid.Parse("44444444-0000-0000-0000-000000000002"), DemoStudentId, oibOffering.Id),
                new Membership(Guid.Parse("44444444-0000-0000-0000-000000000003"), DemoStudentId, ersPrevious.Id,
                    MembershipStatus.Terminated)
            });
    }


    // US-7.2: sintetički nastavnik i asistentkinja, bez stvarnih osoba.
    public static readonly Guid DemoTeacherId = Guid.Parse("aaaaaaaa-0000-0000-0000-000000000002");
    public static readonly Guid DemoAssistantId = Guid.Parse("aaaaaaaa-0000-0000-0000-000000000003");

    // Memorijski čitač sa istim početnim podacima (koriste ga testovi drugih celina).
    public static IStaffOfferingsReader CreateStaffOfferingsReader() =>
        new InMemoryStaffOfferingsReader(StaffCourses(), StaffOfferings(), StaffAssignments());

    // Početni podaci JSON fajla angažovanja (migracija US-7.2).
    public static StaffOfferingsJsonFile.Content CreateStaffOfferingsData() =>
        StaffOfferingsJsonFile.FromDomain(StaffCourses(), StaffOfferings(), StaffAssignments());

    private static Course[] StaffCourses() => new[]
    {
        new Course(Guid.Parse("11111111-1111-1111-1111-111111111111"), "ERS", "Elementi razvoja softvera"),
        new Course(Guid.Parse("22222222-2222-2222-2222-222222222222"), "OIB", "Osnove informacione bezbednosti")
    };

    private static Offering[] StaffOfferings() => new[]
    {
        new Offering(Guid.Parse("33333333-0000-0000-0000-000000000001"), Guid.Parse("11111111-1111-1111-1111-111111111111"), "2026/27"),
        new Offering(Guid.Parse("33333333-0000-0000-0000-000000000002"), Guid.Parse("22222222-2222-2222-2222-222222222222"), "2026/27")
    };

    private static TeachingAssignment[] StaffAssignments() => new[]
    {
        new TeachingAssignment(Guid.Parse("55555555-0000-0000-0000-000000000001"), Guid.Parse("33333333-0000-0000-0000-000000000001"), DemoTeacherId, Responsibility.ResponsibleTeacher),
        new TeachingAssignment(Guid.Parse("55555555-0000-0000-0000-000000000002"), Guid.Parse("33333333-0000-0000-0000-000000000002"), DemoTeacherId, Responsibility.Teacher),
        new TeachingAssignment(Guid.Parse("55555555-0000-0000-0000-000000000003"), Guid.Parse("33333333-0000-0000-0000-000000000002"), DemoAssistantId, Responsibility.Assistant),
        // Asistentkinja je bila na ERS, pa je uklonjena: ERS se njoj više ne vraća, ali zapis ostaje.
        new TeachingAssignment(Guid.Parse("55555555-0000-0000-0000-000000000004"), Guid.Parse("33333333-0000-0000-0000-000000000001"), DemoAssistantId, Responsibility.Assistant, DemoTeacherId, new DateTimeOffset(2026, 10, 1, 8, 0, 0, TimeSpan.Zero))
    };
}
