using Application.Access;
using Application.Staff;
using Domain.Academic;
using Domain.Common;
using Domain.Staff;
using Infrastructure.Persistence;
using Domain.Users;
using Infrastructure.Staff;
using Infrastructure.Users;
using AccessRole = Application.Access.UserRole;
using AccountRole = Domain.Users.UserRole;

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
        if (opened.IsFailure)
        {
            Console.WriteLine($"Baza nije dostupna: {opened.Error}");
            return;
        }

        var offerings = new SqliteCourseOfferingRepository(opened.Value!);
        var assignments = new SqliteTeachingAssignmentRepository(opened.Value!);
        var offering = await AddActiveOfferingAsync(opened.Value!, offerings);
        if (offering.IsFailure)
        {
            Console.WriteLine($"Priprema nije uspjela: {offering.Error}");
            return;
        }

        // Korisnici su pravi nalozi (ST-001); osoblje ih čita preko UserAccountDirectory.
        var accounts = new InMemoryUserRepository();
        var users = new UserAccountDirectory(accounts);
        var names = new Dictionary<Guid, string>();
        var admin = new UserContext(
            await AddAccountAsync(accounts, names, "Admin", AccountRole.Administrator), AccessRole.Administrator);
        var petar = await AddAccountAsync(accounts, names, "Petar", AccountRole.Nastavnik);
        var ana = await AddAccountAsync(accounts, names, "Ana", AccountRole.Nastavnik);
        var ivan = await AddAccountAsync(accounts, names, "Ivan", AccountRole.Nastavnik);
        var marko = await AddAccountAsync(accounts, names, "Marko", AccountRole.Asistent);
        var jovan = await AddAccountAsync(accounts, names, "Jovan", AccountRole.Nastavnik, deactivated: true);

        var assign = new AssignResponsibleTeacherHandler(offerings, assignments, users);
        var replace = new ReplaceResponsibleTeacherHandler(offerings, assignments, users, TimeProvider.System);

        Task<Result> Assign(UserContext requestedBy, Guid user) =>
            assign.HandleAsync(new AssignResponsibleTeacherCommand(requestedBy, offering.Value, user));
        Task<Result> Replace(Guid current, Guid next) =>
            replace.HandleAsync(new ReplaceResponsibleTeacherCommand(admin, offering.Value, current, next));

        Print("Petar (nastavnik) pokušava sebe da dodijeli",
            await Assign(new UserContext(petar, AccessRole.Teacher), petar));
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
        Print("Admin mijenja Ivana Jovanom, čiji je nalog deaktiviran", await Replace(ivan, jovan));

        // "Ponovno pokretanje": nova veza nad istim fajlom, ništa se ne čita iz memorije.
        var reopened = SqliteStore.Create(path);
        if (reopened.IsFailure)
        {
            Console.WriteLine($"Baza nije dostupna: {reopened.Error}");
            return;
        }

        await PrintStaffAsync("Poslije ponovnog otvaranja baze",
            new SqliteTeachingAssignmentRepository(reopened.Value!), offering.Value, names);
    }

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

        var saved = await new SqliteAcademicYearRepository(store).TryAddAsync(year.Value!)
            && await offerings.TryAddAsync(offering.Value!);

        return saved
            ? Result<Guid>.Success(offering.Value!.Id)
            : Result<Guid>.Failure("Godina i izvođenje nisu upisani.");
    }

    private static async Task<Guid> AddAccountAsync(
        InMemoryUserRepository accounts,
        Dictionary<Guid, string> names,
        string name,
        AccountRole role,
        bool deactivated = false)
    {
        var created = User.Create(Guid.NewGuid(), name, "Test", name.ToLowerInvariant(), role);
        if (created.IsFailure)
            return Guid.Empty;

        var account = created.Value!;
        if (deactivated)
            account.TryDeactivate();

        await accounts.AddAsync(account);
        names[account.Id] = name;
        return account.Id;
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
