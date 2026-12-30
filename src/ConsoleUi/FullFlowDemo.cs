using Application.Academic;
using Application.Access;
using Application.Staff;
using Domain.Academic;
using Domain.Common;
using Domain.Staff;
using Infrastructure.Demo;
using Infrastructure.Persistence;

namespace ConsoleUi;

/// <summary>
/// Demo celog toka pripreme predmeta za novu godinu (ST-004 + ST-005), sa trajnim čuvanjem u SQLite bazi:
/// početni podaci → akademska godina → izvođenje → odgovorni nastavnik → aktiviranje → saradnici → pregled godine.
/// Prvo pokretanje prolazi ceo tok, a svako sledeće čita iste podatke iz baze i ništa ne duplira.
/// Koristi postojeće handlere i pravila drugih članova tima, bez izmena u njima.
/// Bazu otvara i praznu puni Tim5Database, isto kao Api.
/// Greške se prikazuju iz Result-a, bez izuzetaka i bez praznih vrednosti.
/// Pokretanje: dotnet run --project src/ConsoleUi -- --tok
/// Novi početak: obriši fajl data/studium-tok.db
/// </summary>
public static class FullFlowDemo
{
    private const string NewYearLabel = "2026/2027";

    // Demo koristi stalni fajl; testovi zadaju svoju privremenu putanju i ne diraju demo bazu.
    public static Task RunAsync() => RunAsync(Path.Combine("data", "studium-tok.db"));

    public static async Task RunAsync(string path)
    {
        Console.WriteLine();
        Console.WriteLine("--- Demo: priprema predmeta za novu godinu ---");

        // Trajno skladište: jedan SQLite fajl
        Console.WriteLine($"Baza: {Path.GetFullPath(path)}");

        // Pre otvaranja pamtimo da li fajl postoji, samo za ispis u koraku 0.
        var isNewDatabase = !File.Exists(path);
        var opened = await Tim5Database.OpenAsync(path);
        if (opened.IsFailure || opened.Value is not SqliteStore store)
        {
            Console.WriteLine($"   Baza nije dostupna: {opened.Error}");
            return;
        }

        var courseReader = DemoData.CreateCourseReader();
        var years = new SqliteAcademicYearRepository(store);
        var offerings = new SqliteCourseOfferingRepository(store);
        var assignments = new SqliteTeachingAssignmentRepository(store);
        var users = InitialAcademicData.CreateUsers();
        var staff = new TeachingStaffQueries(assignments, users);

        // Handleri: ST-004 (godina, izvođenje, stanje, arhiviranje, pregled) i ST-005 (odgovorni, saradnici)
        var createYear = new CreateAcademicYearHandler(years);
        var createOffering = new CreateCourseOfferingHandler(offerings, years, courseReader);
        var changeState = new ChangeOfferingStateHandler(offerings);
        var archive = new ArchiveCourseOfferingHandler(offerings);
        var overview = new GetAcademicYearOverviewHandler(years, offerings, courseReader, assignments, users);
        var assignResponsible = new AssignResponsibleTeacherHandler(offerings, assignments, users);
        var addCollaborator = new AddCollaboratorHandler(offerings, assignments, users, staff);
        var removeCollaborator = new RemoveCollaboratorHandler(offerings, assignments, staff, TimeProvider.System);
        var listStaff = new ListStaffHandler(offerings, assignments, users, staff);

        // Sintetički korisnici sa stalnim identifikatorima (isti pri svakom pokretanju)
        var admin = new UserContext(InitialAcademicData.AdminId, UserRole.Administrator);
        var petar = InitialAcademicData.PetarId;
        var ana = InitialAcademicData.AnaId;
        var marko = InitialAcademicData.MarkoId;

        var activeCourses = (await courseReader.ListAsync()).Where(c => c.IsActive).ToArray();
        if (activeCourses.Length == 0)
        {
            Console.WriteLine("   Nema aktivnog predmeta za demo.");
            return;
        }

        var course = activeCourses[0];

        // Početne podatke je već upisao Tim5Database, ako je baza bila nova.
        Console.WriteLine("0. Početni podaci");
        Console.WriteLine(isNewDatabase
            ? $"   Upisani: godina {InitialAcademicData.PreviousYearLabel} sa izvođenjima ERS (arhivirano) i OIB."
            : "   Već postoje u bazi, ništa nije upisano ponovo.");

        if (await years.ExistsByLabelAsync(NewYearLabel))
        {
            Console.WriteLine($"Godina {NewYearLabel} je sačuvana iz prethodnog pokretanja, tok se ne ponavlja.");

            Console.WriteLine($"1. Administrator ponovo pokušava da otvori godinu {NewYearLabel}");
            Print(await createYear.HandleAsync(new CreateAcademicYearCommand(
                    admin, NewYearLabel, new DateTime(2026, 10, 1), new DateTime(2027, 9, 30))),
                "Godina otvorena.");
        }
        else
        {
            Console.WriteLine($"1. Administrator otvara akademsku godinu {NewYearLabel}");
            var year = await createYear.HandleAsync(new CreateAcademicYearCommand(
               admin, NewYearLabel, new DateTime(2026, 10, 1), new DateTime(2027, 9, 30)));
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

            Console.WriteLine("3. Petar (nastavnik) pokušava sebe da dodeli kao odgovornog");
            Print(await assignResponsible.HandleAsync(
                    new AssignResponsibleTeacherCommand(new UserContext(petar, UserRole.Teacher), offeringId, petar)),
                "Petar je odgovorni nastavnik.");

            Console.WriteLine("4. Administrator dodeljuje Petra kao odgovornog nastavnika");
            Print(await assignResponsible.HandleAsync(
                    new AssignResponsibleTeacherCommand(admin, offeringId, petar)),
                "Petar je odgovorni nastavnik.");

            Console.WriteLine("5. Administrator aktivira izvođenje");
            Print(await changeState.HandleAsync(
                    new ChangeOfferingStateCommand(admin, offeringId, OfferingState.Active)),
                "Izvođenje je Aktivno.");

            Console.WriteLine("6. Administrator pokušava da arhivira aktivno izvođenje");
            Print(await archive.HandleAsync(new ArchiveCourseOfferingCommand(admin, offeringId)),
                "Izvođenje arhivirano.");

            Console.WriteLine("7. Petar dodaje Anu kao asistenta");
            Print(await addCollaborator.HandleAsync(
                    new AddCollaboratorCommand(petar, offeringId, ana, Responsibility.Assistant)),
                "Ana je asistent.");

            Console.WriteLine("8. Petar dodaje Marka kao nastavnika");
            Print(await addCollaborator.HandleAsync(
                    new AddCollaboratorCommand(petar, offeringId, marko, Responsibility.Teacher)),
                "Marko je nastavnik.");

            Console.WriteLine("9. Ana (asistent) pokušava da doda saradnika");
            Print(await addCollaborator.HandleAsync(
                    new AddCollaboratorCommand(ana, offeringId, marko, Responsibility.Teacher)),
                "Saradnik dodat.");

            Console.WriteLine("10. Petar ponovo dodaje Anu");
            Print(await addCollaborator.HandleAsync(
                    new AddCollaboratorCommand(petar, offeringId, ana, Responsibility.Assistant)),
                "Ana dodata.");

            Console.WriteLine("11. Petar pokušava da ukloni sebe");
            Print(await removeCollaborator.HandleAsync(
                    new RemoveCollaboratorCommand(petar, offeringId, petar)),
                "Petar uklonjen.");

            Console.WriteLine("12. Petar uklanja Marka");
            Print(await removeCollaborator.HandleAsync(
                    new RemoveCollaboratorCommand(petar, offeringId, marko)),
                "Marko uklonjen (zapis ostaje sačuvan).");

            Console.WriteLine("13. Petar (nastavnik) pokušava da vidi pregled godine");
            Print(await overview.HandleAsync(
                    new GetAcademicYearOverviewQuery(new UserContext(petar, UserRole.Teacher), year.Value)),
                "Pregled prikazan.");
        }

        // Ovaj deo se vidi i posle ponovnog pokretanja: sve se čita iz baze.
        Console.WriteLine("Pregled akademskih godina (administrator):");
        foreach (var savedYear in (await years.ListAsync()).OrderBy(y => y.StartsAt))
        {
            var result = await overview.HandleAsync(new GetAcademicYearOverviewQuery(admin, savedYear.Id));
            if (result.IsFailure || result.Value is not AcademicYearOverview yearOverview)
            {
                Console.WriteLine($"   ODBIJENO: {result.Error}");
                continue;
            }

            foreach (var line in AcademicYearOverviewText.Format(yearOverview))
            {
                Console.WriteLine($"   {line}");
            }
        }

        Console.WriteLine($"Spisak nastavnog osoblja: {course.Code} {NewYearLabel}");
        var newYears = (await years.ListAsync()).Where(y => y.Label == NewYearLabel).ToArray();
        if (newYears.Length == 0)
        {
            Console.WriteLine($"   Godina {NewYearLabel} nije pronađena.");
            return;
        }

        var newOfferings = (await offerings.ListByYearAsync(newYears[0].Id))
            .Where(o => o.CourseId == course.Id)
            .ToArray();
        if (newOfferings.Length == 0)
        {
            Console.WriteLine($"   Izvođenje {course.Code} {NewYearLabel} nije pronađeno.");
            return;
        }

        var list = await listStaff.HandleAsync(new ListStaffQuery(petar, newOfferings[0].Id));
        if (list.IsFailure || list.Value is not IReadOnlyList<StaffMemberDto> members)
        {
            Console.WriteLine($"   ODBIJENO: {list.Error}");
            return;
        }

        foreach (var member in members)
        {
            Console.WriteLine($"   {member.FirstName} {member.LastName} - {Name(member.Responsibility)}");
        }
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
