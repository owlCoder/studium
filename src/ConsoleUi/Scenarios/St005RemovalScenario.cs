using Application.Access;
using Application.Staff;
using Domain.Academic;
using Domain.Common;
using Domain.Staff;
using Infrastructure.Persistence;
using Infrastructure.Staff;

namespace ConsoleUi.Scenarios;

/// <summary>
/// ST-005 (saradnici): usklađeno uklanjanje nastavnog osoblja, uz čuvanje u SQLite bazi.
/// Pokazuje ko sme koga da ukloni i da uklonjeni zapis ostaje sačuvan i posle ponovnog otvaranja baze.
/// Baza je privremena i briše se na kraju, podaci su sintetički.
/// Pokretanje: <c>dotnet run --project src/ConsoleUi -- st-005-uklanjanje</c>.
/// </summary>
public static class St005RemovalScenario
{
    public static async Task RunAsync()
    {
        Console.WriteLine("STUDIUM | ST-005: Uklanjanje nastavnog osoblja (SQLite, sintetički podaci)");

        var path = Path.Combine(Path.GetTempPath(), $"studium-st005-uklanjanje-{Guid.NewGuid():N}.db");
        await RunAsync(path);
        File.Delete(path);
    }

    private static async Task RunAsync(string path)
    {
        var opened = SqliteStore.Create(path);
        if (opened.IsFailure)
        {
            Console.WriteLine($"Baza nije dostupna: {opened.Error}");
            return;
        }

        var store = opened.Value!;
        var offerings = new SqliteCourseOfferingRepository(store);
        var assignments = new SqliteTeachingAssignmentRepository(store);
        var offering = await AddActiveOfferingAsync(store, offerings);
        if (offering.IsFailure)
        {
            Console.WriteLine($"Priprema nije uspela: {offering.Error}");
            return;
        }

        var users = new InMemoryUserDirectory();
        var names = new Dictionary<Guid, string>();
        var admin = AddUser(users, names, "Admin", UserRole.Administrator);
        var petar = AddUser(users, names, "Petar", UserRole.Teacher);
        var ana = AddUser(users, names, "Ana", UserRole.Teacher);
        var ivan = AddUser(users, names, "Ivan", UserRole.Teacher);
        var marko = AddUser(users, names, "Marko", UserRole.Assistant);

        var queries = new TeachingStaffQueries(assignments, users);
        var add = new AddCollaboratorHandler(offerings, assignments, users, queries);
        var remove = new RemoveCollaboratorHandler(offerings, assignments, queries, TimeProvider.System);

        Task<Result<StaffMemberDto>> Add(Guid actor, Guid user, Responsibility responsibility) =>
            add.HandleAsync(new AddCollaboratorCommand(actor, offering.Value, user, responsibility));
        Task<Result> Remove(Guid actor, Guid user) =>
            remove.HandleAsync(new RemoveCollaboratorCommand(actor, offering.Value, user));

        // Priprema: odgovornog nastavnika dodeljuje administrator (drugi deo ST-005), ovde se samo upisuje.
        await assignments.TryAddAsync(
            new TeachingAssignment(Guid.NewGuid(), offering.Value, petar, Responsibility.ResponsibleTeacher));

        Print("Petar dodaje asistenta Marka", await Add(petar, marko, Responsibility.Assistant));
        Print("Petar dodaje nastavnika Ivana", await Add(petar, ivan, Responsibility.Teacher));
        await PrintStaffAsync("Početno osoblje", assignments, offering.Value, names);

        Print("Petar uklanja asistenta Marka", await Remove(petar, marko));
        Print("Admin pokušava da ukloni nastavnika Ivana", await Remove(admin, ivan));
        Print("Petar pokušava da ukloni sebe, a jedini je odgovorni", await Remove(petar, petar));
        Print("Admin pokušava da ukloni Petra, jedinog odgovornog", await Remove(admin, petar));

        // Drugog odgovornog nastavnika dodeljuje administrator (drugi deo ST-005), ovde se samo upisuje.
        await assignments.TryAddAsync(
            new TeachingAssignment(Guid.NewGuid(), offering.Value, ana, Responsibility.ResponsibleTeacher));

        Print("Petar pokušava da ukloni Anu, drugog odgovornog", await Remove(petar, ana));
        Print("Admin uklanja Petra, jer postoji drugi odgovorni", await Remove(admin, petar));

        // "Ponovno pokretanje": nova veza nad istim fajlom, ništa se ne čita iz memorije.
        var reopened = SqliteStore.Create(path);
        if (reopened.IsFailure)
        {
            Console.WriteLine($"Baza nije dostupna: {reopened.Error}");
            return;
        }

        await PrintStaffAsync("Posle ponovnog otvaranja baze",
            new SqliteTeachingAssignmentRepository(reopened.Value!), offering.Value, names);
    }

    // pravi aktivno izvođenje (sa školskom godinom) i upisuje ga u bazu
    private static async Task<Result<Guid>> AddActiveOfferingAsync(
        SqliteStore store, SqliteCourseOfferingRepository offerings)
    {
        var year = AcademicYear.Create(
            Guid.NewGuid(), "2026/2027", new DateTime(2026, 10, 1), new DateTime(2027, 9, 30));
        if (year.IsFailure)
            return Result<Guid>.Failure(year.Error);

        var offering = CourseOffering.Create(Guid.NewGuid(), Guid.NewGuid(), year.Value!.Id);
        if (offering.IsFailure)
            return Result<Guid>.Failure(offering.Error);

        var activated = offering.Value!.ChangeState(OfferingState.Active);
        if (activated.IsFailure)
            return Result<Guid>.Failure(activated.Error);

        var saved = await new SqliteAcademicYearRepository(store).TryAddAsync(year.Value)
            && await offerings.TryAddAsync(offering.Value);

        return saved
            ? Result<Guid>.Success(offering.Value.Id)
            : Result<Guid>.Failure("Godina i izvođenje nisu upisani.");
    }

    private static Guid AddUser(
        InMemoryUserDirectory users, Dictionary<Guid, string> names, string name, UserRole role)
    {
        var user = new UserInfo(Guid.NewGuid(), name.ToLowerInvariant(), name, "Test", role, IsActive: true);
        users.Add(user);
        names[user.Id] = name;
        return user.Id;
    }

    // ispisuje ishod jedne radnje i objašnjenje ako je odbijena
    private static void Print(string description, Result result)
    {
        Console.WriteLine($"> {description}: {(result.IsSuccess ? "OK" : "ODBIJENO")}");
        if (result.IsFailure)
            Console.WriteLine($"    Objašnjenje: {result.Error}");
    }

    // ispisuje sve zapise izvođenja, i aktivne i uklonjene, sa podatkom ko je uklonio
    private static async Task PrintStaffAsync(
        string title, SqliteTeachingAssignmentRepository assignments, Guid offeringId, Dictionary<Guid, string> names)
    {
        Console.WriteLine($"  {title}:");
        foreach (var a in await assignments.ListAllByOfferingAsync(offeringId))
        {
            var status = a.IsActive ? "aktivan" : $"uklonjen (zapis sačuvan, uklonio: {names[a.RemovedBy]})";
            Console.WriteLine($"    {names[a.UserId],-6} {Name(a.Responsibility),-20} {status}");
        }
    }

    private static string Name(Responsibility responsibility) => responsibility switch
    {
        Responsibility.ResponsibleTeacher => "odgovorni nastavnik",
        Responsibility.Teacher => "nastavnik",
        Responsibility.Assistant => "asistent",
        _ => responsibility.ToString()
    };
}
