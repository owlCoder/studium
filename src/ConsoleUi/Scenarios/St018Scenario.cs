using Application.Access;
using Application.Search;
using Domain.Search;
using Infrastructure.Access;
using Infrastructure.Demo;
using Infrastructure.Repositories;
using Infrastructure.Search;

namespace ConsoleUi.Scenarios;

/// <summary>
/// Demonstracija ST-018 (pretraga sadržaja) nad demo podacima u memoriji:
/// nastavnik i student traže "kolokvijum" (primer iz specifikacije), sužavanje po vrsti
/// i predmetu, prazan upit i prekinut upis.
/// Pokretanje: <c>dotnet run --project src/ConsoleUi -- st-018</c>.
/// </summary>
public static class St018Scenario
{
    private static readonly Guid DemoEnrollmentId = Guid.Parse("eeeeeeee-0000-0000-0000-000000000001");

    public static async Task RunAsync()
    {
        Console.WriteLine("STUDIUM | ST-018: pretraga sadržaja (demo podaci u memoriji)");
        Console.WriteLine();

        var enrollments = new EnrollmentRepository(DemoData.CreateEnrollments());
        var memberships = new EnrollmentMembershipReader(enrollments, DemoData.CreateOfferingAccessReader());
        var search = new SearchContentHandler(
            new ISearchableContentSource[]
            {
                new OfferingSearchSource(DemoData.CreateCourseReader()),
                new AssignmentSearchSource(new InMemoryAssignmentListReader(SearchDemoCatalog.CreateAssignments())),
                new InMemoryMaterialSearchSource(SearchDemoCatalog.CreateMaterials()),
                SearchDemoData.CreateAnnouncementSource()
            },
            new ContentAccessPolicy(memberships));

        var teacher = new UserContext(DemoData.ErsTeacherId, UserRole.Teacher);
        var student = new UserContext(DemoData.DemoStudentId, UserRole.Student);

        Console.WriteLine("1) Nastavnik ERS-a traži \"kolokvijum\": vidi i svoje nacrte.");
        await PrintAsync(search, new SearchContentRequest(teacher, "kolokvijum"));

        Console.WriteLine("2) Student traži isto: nacrti se ne vide, ni u broju pogodaka.");
        await PrintAsync(search, new SearchContentRequest(student, "kolokvijum"));

        Console.WriteLine("3) Nastavnik traži samo zadatke.");
        await PrintAsync(search, new SearchContentRequest(teacher, "kolokvijum", Types: new[] { ContentType.Assignment }));

        Console.WriteLine("4) Student traži samo na predmetu OIB.");
        await PrintAsync(search, new SearchContentRequest(student, "a", DemoData.OibId));

        Console.WriteLine("5) Prazan upit: poruka umesto rezultata.");
        await PrintAsync(search, new SearchContentRequest(student, "   "));

        Console.WriteLine("6) Studentu se prekida upis na ERS: rezultati sa ERS-a odmah nestaju.");
        (await enrollments.GetByIdAsync(DemoEnrollmentId))?.Terminate();
        await PrintAsync(search, new SearchContentRequest(student, "kolokvijum"));
    }

    private static async Task PrintAsync(SearchContentHandler search, SearchContentRequest request)
    {
        var result = await search.HandleAsync(request);
        if (!result.IsValid)
        {
            Console.WriteLine($"   Neispravan upit: {result.Error}");
            Console.WriteLine();
            return;
        }

        Console.WriteLine($"   Pogodaka: {result.TotalCount}");
        foreach (var item in result.Items)
            Console.WriteLine($"   - [{item.Type}] {item.Title}  ->  {item.Link}");
        Console.WriteLine();
    }
}
