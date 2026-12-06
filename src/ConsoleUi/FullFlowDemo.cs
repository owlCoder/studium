using Application.Academic;
using Application.Access;
using Application.Staff;
using Domain.Academic;
using Domain.Common;
using Domain.Staff;
using Infrastructure.Academic;
using Infrastructure.Demo;
using Infrastructure.Staff;

namespace ConsoleUi;

/// <summary>
/// Demo celog toka pripreme predmeta za novu godinu (ST-004 + ST-005):
/// akademska godina → izvođenje → odgovorni nastavnik → aktiviranje → saradnici.
/// Koristi postojeće handlere i pravila drugih članova tima, bez izmena u njima.
/// Greške se prikazuju iz Result-a, bez try/catch.
/// Pokretanje: dotnet run --project src/ConsoleUi -- --tok
/// </summary>
public static class FullFlowDemo
{
    public static async Task RunAsync()
    {
        Console.WriteLine();
        Console.WriteLine("--- Demo: priprema predmeta za novu godinu ---");

        // Skladišta u memoriji
        var courseReader = DemoData.CreateCourseReader();
        var years = new InMemoryAcademicYearRepository();
        var offerings = new InMemoryCourseOfferingRepository();
        var assignments = new InMemoryTeachingAssignmentRepository();
        var users = new InMemoryUserDirectory();
        var staff = new TeachingStaffQueries(assignments, users);

        // Handleri: ST-004 (godina, izvođenje, stanje) i ST-005 (saradnici)
        var createYear = new CreateAcademicYearHandler(years);
        var createOffering = new CreateCourseOfferingHandler(offerings, years, courseReader);
        var changeState = new ChangeOfferingStateHandler(offerings);
        var addCollaborator = new AddCollaboratorHandler(offerings, assignments, users, staff);
        var removeCollaborator = new RemoveCollaboratorHandler(offerings, assignments, staff, TimeProvider.System);
        var listStaff = new ListStaffHandler(offerings, assignments, users, staff);

        // Sintetički korisnici
        var admin = new UserContext(Guid.NewGuid(), UserRole.Administrator);
        var petar = new UserInfo(Guid.NewGuid(), "petar", "Petar", "Petrović", UserRole.Teacher, true);
        var ana = new UserInfo(Guid.NewGuid(), "ana", "Ana", "Anić", UserRole.Assistant, true);
        var marko = new UserInfo(Guid.NewGuid(), "marko", "Marko", "Marković", UserRole.Teacher, true);
        users.Add(petar);
        users.Add(ana);
        users.Add(marko);

        var course = (await courseReader.ListAsync()).First(c => c.IsActive);

        Console.WriteLine("1. Administrator otvara akademsku godinu 2026/2027");
        var year = await createYear.HandleAsync(new CreateAcademicYearCommand(
           admin, "2026/2027", new DateTime(2026, 10, 1), new DateTime(2027, 9, 30)));
        Print(year, "Godina otvorena.");
        if (year.IsFailure)
        {
            return;
        }

        Console.WriteLine($"2. Administrator otvara izvođenje predmeta {course.Code}");
        var offering = await createOffering.HandleAsync(
            new CreateCourseOfferingCommand(admin, course.Id, year.Value));
        Print(offering, "Izvođenje otvoreno, stanje: U pripremi.");
        if (offering.IsFailure)
        {
            return;
        }

        var offeringId = offering.Value;

        Console.WriteLine("3. Administrator dodeljuje Petra kao odgovornog nastavnika");
        Print(await AssignResponsibleAsync(assignments, offeringId, petar.Id),
            "Petar je odgovorni nastavnik.");

        Console.WriteLine("4. Administrator aktivira izvođenje");
        Print(await changeState.HandleAsync(
                new ChangeOfferingStateCommand(admin, offeringId, OfferingState.Active)),
            "Izvođenje je Aktivno.");

        Console.WriteLine("5. Petar dodaje Anu kao asistenta");
        Print(await addCollaborator.HandleAsync(
                new AddCollaboratorCommand(petar.Id, offeringId, ana.Id, Responsibility.Assistant)),
            "Ana je asistent.");

        Console.WriteLine("6. Petar dodaje Marka kao nastavnika");
        Print(await addCollaborator.HandleAsync(
                new AddCollaboratorCommand(petar.Id, offeringId, marko.Id, Responsibility.Teacher)),
            "Marko je nastavnik.");

        Console.WriteLine("7. Ana (asistent) pokušava da doda saradnika");
        Print(await addCollaborator.HandleAsync(
                new AddCollaboratorCommand(ana.Id, offeringId, marko.Id, Responsibility.Teacher)),
            "Saradnik dodat.");

        Console.WriteLine("8. Petar ponovo dodaje Anu");
        Print(await addCollaborator.HandleAsync(
                new AddCollaboratorCommand(petar.Id, offeringId, ana.Id, Responsibility.Assistant)),
            "Ana dodata.");

        Console.WriteLine("9. Petar pokušava da ukloni sebe");
        var active = await assignments.ListActiveByOfferingAsync(offeringId);
        var petarAssignment = active.FirstOrDefault(a => a.UserId == petar.Id);
        var selfRemoval = ResponsibleTeacherRules.CheckRemoval(active, petarAssignment, offeringIsActive: true);
        Print(selfRemoval.IsFailure
                ? Result.Failure("Aktivno izvođenje mora imati bar jednog odgovornog nastavnika.")
                : selfRemoval,
            "Petar može biti uklonjen.");

        Console.WriteLine("10. Petar uklanja Marka");
        Print(await removeCollaborator.HandleAsync(
                new RemoveCollaboratorCommand(petar.Id, offeringId, marko.Id)),
            "Marko uklonjen (zapis ostaje sačuvan).");

        Console.WriteLine("11. Spisak nastavnog osoblja");
        var list = await listStaff.HandleAsync(new ListStaffQuery(petar.Id, offeringId));
        if (list.IsFailure)
        {
            Console.WriteLine($"   ODBIJENO: {list.Error}");
            return;
        }

        foreach (var member in list.Value!)
        {
            Console.WriteLine($"   {member.FirstName} {member.LastName} - {Name(member.Responsibility)}");
        }
    }

    // Za dodelu odgovornog nastavnika još ne postoji handler (ST-005),
    // pa demo koristi pravilo ResponsibleTeacherRules i skladište direktno.
    private static async Task<Result> AssignResponsibleAsync(
        InMemoryTeachingAssignmentRepository assignments, Guid offeringId, Guid userId)
    {
        var active = await assignments.ListActiveByOfferingAsync(offeringId);
        var check = ResponsibleTeacherRules.CheckAssignment(active, offeringId, userId);
        if (check.IsFailure)
        {
            return check;
        }

        var added = await assignments.TryAddAsync(
            new TeachingAssignment(Guid.NewGuid(), offeringId, userId, Responsibility.ResponsibleTeacher));

        return added
            ? Result.Success()
            : Result.Failure("Korisnik je već angažovan na ovom izvođenju.");
    }

    private static void Print(Result result, string successMessage)
    {
        Console.WriteLine(result.IsSuccess
            ? $"   {successMessage}"
            : $"   ODBIJENO: {result.Error}");
    }

    private static string Name(Responsibility responsibility) => responsibility switch
    {
        Responsibility.ResponsibleTeacher => "odgovorni nastavnik",
        Responsibility.Teacher => "nastavnik",
        Responsibility.Assistant => "asistent",
        _ => responsibility.ToString()
    };
}
