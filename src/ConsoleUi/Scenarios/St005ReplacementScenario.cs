using Application.Access;
using Application.Staff;
using Domain.Academic;
using Domain.Common;
using Domain.Staff;
using Infrastructure.Persistence;
using Infrastructure.Staff;

namespace ConsoleUi.Scenarios;

/// <summary>
/// ST-005: administrator dodjeljuje i mijenja odgovornog nastavnika, uz čuvanje u SQLite bazi.
/// Baza je privremena i briše se na kraju, pa svako pokretanje daje isti ispis. Podaci su sintetički.
/// Pokretanje: <c>dotnet run --project src/ConsoleUi -- st-005-zamjena</c>.
/// </summary>
public static class St005ReplacementScenario
{
    public static async Task RunAsync()
    {
        Console.WriteLine("STUDIUM | ST-005: Dodjela i zamjena odgovornog nastavnika (SQLite, sintetički podaci)");

        var path = Path.Combine(Path.GetTempPath(), $"studium-st005-{Guid.NewGuid():N}.db");
        await RunAsync(path);
        File.Delete(path);
    }

    private static async Task RunAsync(string path)
    {
        var opened = SqliteStore.Create(path);
        if (opened.IsFailure || opened.Value is null)
        {
            Console.WriteLine($"Baza nije dostupna: {opened.Error}");
            return;
        }

        var offerings = new SqliteCourseOfferingRepository(opened.Value);
        var assignments = new SqliteTeachingAssignmentRepository(opened.Value);
        var offering = await AddActiveOfferingAsync(opened.Value, offerings);
        if (offering.IsFailure)
        {
            Console.WriteLine($"Priprema nije uspjela: {offering.Error}");
            return;
        }

        var users = new InMemoryUserDirectory();
        var names = new Dictionary<Guid, string>();
        var admin = new UserContext(AddUser(users, names, "Admin", UserRole.Administrator), UserRole.Administrator);
        var petar = AddUser(users, names, "Petar", UserRole.Teacher);
        var ana = AddUser(users, names, "Ana", UserRole.Teacher);
        var ivan = AddUser(users, names, "Ivan", UserRole.Teacher);
        var marko = AddUser(users, names, "Marko", UserRole.Assistant);

        var assign = new AssignResponsibleTeacherHandler(offerings, assignments, users);
        var replace = new ReplaceResponsibleTeacherHandler(offerings, assignments, users, TimeProvider.System);

        Task<Result> Assign(UserContext requestedBy, Guid user) =>
            assign.HandleAsync(new AssignResponsibleTeacherCommand(requestedBy, offering.Value, user));
        Task<Result> Replace(Guid current, Guid next) =>
            replace.HandleAsync(new ReplaceResponsibleTeacherCommand(admin, offering.Value, current, next));

        Print("Petar (nastavnik) pokušava sebe da dodijeli",
            await Assign(new UserContext(petar, UserRole.Teacher), petar));
        Print("Admin dodjeljuje Petra", await Assign(admin, petar));

        // Saradnike dodaje drugi dio ST-005; ovdje se samo priprema stanje.
        await assignments.TryAddAsync(
            new TeachingAssignment(Guid.NewGuid(), offering.Value, ana, Responsibility.Teacher));
        await assignments.TryAddAsync(
            new TeachingAssignment(Guid.NewGuid(), offering.Value, marko, Responsibility.Assistant));
        await PrintStaffAsync("Početno osoblje", assignments, offering.Value, names);

        Print("Admin mijenja Petra asistentom Markom", await Replace(petar, marko));
        Print("Admin mijenja Petra Anom, koja je već nastavnik na izvođenju", await Replace(petar, ana));
        Print("Admin mijenja Anu Ivanom, koji nije na izvođenju", await Replace(ana, ivan));

        // "Ponovno pokretanje": nova veza nad istim fajlom, ništa se ne čita iz memorije.
        var reopened = SqliteStore.Create(path);
        if (reopened.IsFailure || reopened.Value is null)
        {
            Console.WriteLine($"Baza nije dostupna: {reopened.Error}");
            return;
        }

        await PrintStaffAsync("Poslije ponovnog otvaranja baze",
            new SqliteTeachingAssignmentRepository(reopened.Value), offering.Value, names);
    }

    private static async Task<Result<Guid>> AddActiveOfferingAsync(
        SqliteStore store, SqliteCourseOfferingRepository offerings)
    {
        var year = AcademicYear.Create(
            Guid.NewGuid(), "2026/2027", new DateTime(2026, 10, 1), new DateTime(2027, 9, 30));
        if (year.IsFailure || year.Value is null)
            return Result<Guid>.Failure(year.Error);

        var offering = CourseOffering.Create(Guid.NewGuid(), Guid.NewGuid(), year.Value.Id);
        if (offering.IsFailure || offering.Value is null)
            return Result<Guid>.Failure(offering.Error);

        var activated = offering.Value.ChangeState(OfferingState.Active);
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

    private static void Print(string description, Result result)
    {
        Console.WriteLine($"> {description}: {(result.IsSuccess ? "OK" : "ODBIJENO")}");
        if (result.IsFailure)
            Console.WriteLine($"    Objašnjenje: {result.Error}");
    }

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
