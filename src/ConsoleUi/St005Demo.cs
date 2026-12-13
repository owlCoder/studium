using Application.Access;
using Application.Staff;
using Domain.Academic;
using Domain.Common;
using Domain.Staff;
using Infrastructure.Academic;
using Infrastructure.Staff;

namespace ConsoleUi;

/// <summary>
/// Demo scenario za ST-005 (saradnici): dodavanje, spisak i uklanjanje saradnika.
/// Greške se prikazuju iz Result-a, bez try/catch.
/// Pokretanje: dotnet run --project src/ConsoleUi -- --demo-st005
/// </summary>
public static class St005Demo
{
    public static async Task RunAsync()
    {
        Console.WriteLine();
        Console.WriteLine("--- Demo ST-005: saradnici na predmetu ---");

        var offerings = new InMemoryCourseOfferingRepository();
        var assignments = new InMemoryTeachingAssignmentRepository();
        var users = new InMemoryUserDirectory();
        var queries = new TeachingStaffQueries(assignments, users);

        var addHandler = new AddCollaboratorHandler(offerings, assignments, users, queries);
        var listHandler = new ListStaffHandler(offerings, assignments, users, queries);
        var removeHandler = new RemoveCollaboratorHandler(offerings, assignments, queries, TimeProvider.System);

        var petar = AddUser(users, "petar", UserRole.Teacher);
        var ana = AddUser(users, "ana", UserRole.Teacher);
        var asistent = AddUser(users, "asistent", UserRole.Assistant);
        var student = AddUser(users, "marko", UserRole.Student);

        // Priprema: aktivno izvođenje i odgovorni nastavnik (njega dodeljuje administrator, drugi deo ST-005).
        var created = CourseOffering.Create(Guid.NewGuid(), Guid.NewGuid(), Guid.NewGuid());
        if (created.IsFailure)
        {
            Console.WriteLine($"   Priprema nije uspela: {created.Error}");
            return;
        }

        var offering = created.Value!;
        var activated = offering.ChangeState(OfferingState.Active);
        if (activated.IsFailure)
        {
            Console.WriteLine($"   Priprema nije uspela: {activated.Error}");
            return;
        }

        await offerings.TryAddAsync(offering);
        await assignments.TryAddAsync(new TeachingAssignment(
            Guid.NewGuid(), offering.Id, petar.Id, Responsibility.ResponsibleTeacher));

        Console.WriteLine($"Izvođenje {offering.Id}, odgovorni nastavnik: {petar.Username}");

        Console.WriteLine("1. Petar (odgovorni nastavnik) dodaje asistenta");
        var added = await addHandler.HandleAsync(
            new AddCollaboratorCommand(petar.Id, offering.Id, asistent.Id, Responsibility.Assistant));
        Print(added, "Asistent je dodat.");

        Console.WriteLine("2. Spisak osoblja");
        await PrintListAsync(listHandler, petar, offering.Id);

        Console.WriteLine("3. Petar pokušava da ponovo doda istog asistenta");
        var duplicate = await addHandler.HandleAsync(
            new AddCollaboratorCommand(petar.Id, offering.Id, asistent.Id, Responsibility.Assistant));
        Print(duplicate, "Asistent je dodat.");

        Console.WriteLine("4. Petar pokušava da doda studenta kao asistenta");
        var byRole = await addHandler.HandleAsync(
            new AddCollaboratorCommand(petar.Id, offering.Id, student.Id, Responsibility.Assistant));
        Print(byRole, "Student je dodat.");

        Console.WriteLine("5. Ana (nastavnik sa drugog izvođenja) pokušava da doda saradnika");
        var byOther = await addHandler.HandleAsync(
            new AddCollaboratorCommand(ana.Id, offering.Id, asistent.Id, Responsibility.Assistant));
        Print(byOther, "Saradnik je dodat.");

        Console.WriteLine("6. Petar uklanja asistenta");
        var removed = await removeHandler.HandleAsync(
            new RemoveCollaboratorCommand(petar.Id, offering.Id, asistent.Id));
        Print(removed, "Asistent je uklonjen.");

        Console.WriteLine("7. Spisak posle uklanjanja (samo aktivni saradnici)");
        await PrintListAsync(listHandler, petar, offering.Id);

        Console.WriteLine("8. Zapis uklonjenog asistenta ostaje (očuvano autorstvo)");
        var all = await assignments.ListAllByOfferingAsync(offering.Id);
        foreach (var row in all.Where(a => !a.IsActive))
        {
            var member = await users.GetByIdAsync(row.UserId);
            var by = await users.GetByIdAsync(row.RemovedBy);
            Console.WriteLine(
                $"   {member?.Username}: uklonio {by?.Username}, {row.RemovedAt:dd.MM.yyyy. HH:mm}");
        }

        Console.WriteLine("9. Uklonjeni asistent pokušava da pogleda spisak");
        await PrintListAsync(listHandler, asistent, offering.Id);
    }

    private static UserInfo AddUser(InMemoryUserDirectory users, string name, UserRole role)
    {
        var user = new UserInfo(Guid.NewGuid(), name, name, "Demo", role, true);
        users.Add(user);
        return user;
    }

    private static async Task PrintListAsync(ListStaffHandler handler, UserInfo actor, Guid offeringId)
    {
        var result = await handler.HandleAsync(new ListStaffQuery(actor.Id, offeringId));
        if (result.IsFailure)
        {
            Console.WriteLine($"   ODBIJENO: {result.Error}");
            return;
        }

        foreach (var member in result.Value!)
        {
            Console.WriteLine($"   - {member.Username} ({RoleName(member.Responsibility)})");
        }
    }

    private static void Print(Result result, string successMessage)
    {
        Console.WriteLine(result.IsSuccess
            ? $"   {successMessage}"
            : $"   ODBIJENO: {result.Error}");
    }

    private static string RoleName(Responsibility responsibility) => responsibility switch
    {
        Responsibility.ResponsibleTeacher => "odgovorni nastavnik",
        Responsibility.Teacher => "nastavnik",
        Responsibility.Assistant => "asistent",
        _ => responsibility.ToString()
    };
}
