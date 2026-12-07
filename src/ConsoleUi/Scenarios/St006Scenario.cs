using System.Globalization;
using Application.CourseEnrollments;
using Application.Enrollments;
using Application.Services;
using Domain.Common;
using Infrastructure.CourseEnrollments;
using Infrastructure.Demo;
using Infrastructure.Enrollments;

namespace ConsoleUi.Scenarios;

// ST-006 (tim 4): upis studenata na izvođenje predmeta, spisak članova i prekid članstva.
// Pokretanje: dotnet run --project src/ConsoleUi -- st-006
// Sve ide kroz pravi kod (handler, servis, guard, skladište) nad jednim memorijskim skladištem.
// Studenti su sintetički, a vreme je fiksno da bi ispis bio uvek isti.
public static class St006Scenario
{
    public static readonly Guid AnaId = Guid.Parse("a0060000-0000-0000-0000-000000000001");
    public static readonly Guid MarkoId = Guid.Parse("a0060000-0000-0000-0000-000000000002");
    public static readonly Guid OtherTeacherId = Guid.Parse("a0060000-0000-0000-0000-000000000099");

    private static readonly DateTimeOffset Now = new(2026, 10, 1, 9, 0, 0, TimeSpan.Zero);

    public static async Task RunAsync()
    {
        Console.WriteLine("STUDIUM | ST-006: upis studenata na predmet (sintetički podaci u memoriji)");
        Console.WriteLine("Izvođenje: ERS, nastavnik angažovan na ERS-u.");
        Console.WriteLine();

        // Jedno skladište za upis, spisak, prekid i proveru, kao u Api/Program.cs.
        var store = new InMemoryCourseEnrollmentRepository();
        var access = DemoData.CreateOfferingAccessReader();
        var enroll = new EnrollStudentHandler(store, access, new FixedTime(Now));
        var service = new EnrollmentService(store, store, access);
        var checker = new EnrollmentChecker(new EnrollmentGuard(store));

        var offering = DemoData.ErsId;
        var teacher = DemoData.ErsTeacherId;

        Console.WriteLine("1) Nastavnik upisuje Anu.");
        var ana = await enroll.HandleAsync(new EnrollStudentCommand(teacher, offering, AnaId));
        Print(ana);

        Console.WriteLine("2) Nastavnik ponovo upisuje Anu: ona je već aktivan član.");
        Print(await enroll.HandleAsync(new EnrollStudentCommand(teacher, offering, AnaId)));

        Console.WriteLine("3) Nastavnik koji nije angažovan na ERS-u pokušava da upiše Marka.");
        Print(await enroll.HandleAsync(new EnrollStudentCommand(OtherTeacherId, offering, MarkoId)));

        Console.WriteLine("4) Nastavnik upisuje Marka.");
        Print(await enroll.HandleAsync(new EnrollStudentCommand(teacher, offering, MarkoId)));

        Console.WriteLine("5) Spisak članova izvođenja.");
        await PrintListAsync(service, offering, teacher);

        Console.WriteLine("6) Nastavnik prekida Anino članstvo.");
        var anaEnrollmentId = ana.Value;
        Print(await service.TerminateAsync(offering, anaEnrollmentId, teacher), "Članstvo prekinuto.");

        Console.WriteLine("7) Nastavnik ponovo prekida Anino članstvo.");
        Print(await service.TerminateAsync(offering, anaEnrollmentId, teacher), "Članstvo prekinuto.");

        Console.WriteLine("8) Spisak posle prekida: zapis ostaje, status je Ended.");
        await PrintListAsync(service, offering, teacher);

        Console.WriteLine("9) Provera pre predaje rada (IEnrollmentChecker za ST-012).");
        Console.WriteLine($"   Ana aktivan član: {YesNo(await checker.IsActiveMemberAsync(AnaId, offering))}");
        Console.WriteLine($"   Marko aktivan član: {YesNo(await checker.IsActiveMemberAsync(MarkoId, offering))}");
    }

    private static void Print(Result<Guid> result)
    {
        if (result.IsSuccess)
            Console.WriteLine($"   Upisan (id {result.Value}).");
        else
            Console.WriteLine($"   ODBIJENO: {Explain(result.Error)}");
        Console.WriteLine();
    }

    private static void Print(Result result, string success)
    {
        Console.WriteLine(result.IsSuccess ? $"   {success}" : $"   ODBIJENO: {result.Error}");
        Console.WriteLine();
    }

    private static async Task PrintListAsync(EnrollmentService service, Guid offering, Guid teacher)
    {
        var list = await service.GetEnrollmentsAsync(offering, teacher);
        if (list.IsFailure)
        {
            Console.WriteLine($"   ODBIJENO: {list.Error}");
            Console.WriteLine();
            return;
        }

        foreach (var member in list.Value!.OrderBy(m => Name(m.StudentId), StringComparer.Ordinal))
        {
            var enrolled = member.EnrolledAt.ToString("dd.MM.yyyy. HH:mm", CultureInfo.InvariantCulture);
            Console.WriteLine($"   {Name(member.StudentId)} | upisan {enrolled} UTC | {member.Status}");
        }
        Console.WriteLine();
    }

    // Kodovi iz EnrollStudentHandler-a su stabilni za Api; ovde ih prevodimo za čoveka.
    private static string Explain(string? code) => code switch
    {
        EnrollmentErrorCodes.AlreadyActiveEnrollment => "student je već aktivan član ovog izvođenja.",
        EnrollmentErrorCodes.NotTeacherOfOffering => "nastavnik nije angažovan na ovom izvođenju.",
        EnrollmentErrorCodes.NotAuthenticated => "korisnik nije prijavljen.",
        EnrollmentErrorCodes.InvalidEnrollmentData => "neispravni podaci za upis.",
        _ => code ?? "nepoznat razlog."
    };

    private static string Name(Guid studentId) =>
        studentId == AnaId ? "Ana" : studentId == MarkoId ? "Marko" : studentId.ToString();

    private static string YesNo(bool value) => value ? "da" : "ne";

    private sealed class FixedTime : TimeProvider
    {
        private readonly DateTimeOffset _now;

        public FixedTime(DateTimeOffset now) => _now = now;

        public override DateTimeOffset GetUtcNow() => _now;
    }
}
