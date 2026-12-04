using Domain.Common;
using Domain.Staff;

namespace ConsoleUi.Scenarios;

/// <summary>
/// Demonstracija ST-005 (odgovorni nastavnik) nad sintetičkim podacima u memoriji, na zajedničkom modelu
/// <see cref="TeachingAssignment"/>: dodjela odgovornog i asistenta, odbijen pokušaj da odgovorni ukloni sebe,
/// odbijen duplikat, dodjela drugog odgovornog, uspješno uklanjanje i spisak u kome uklonjen zapis ostaje sačuvan.
/// Pokretanje: <c>dotnet run --project src/ConsoleUi -- st-005</c>.
/// Uloga se zadaje ručno; provjera prijave i ovlašćenja (ST-002) nije dio ovog scenarija.
/// </summary>
public static class St005Scenario
{
    public static void Run()
    {
        Console.WriteLine("STUDIUM | ST-005: Odgovorni nastavnik i saradnici na ERS 2026/2027 (sintetički podaci u memoriji)");

        var removedAt = new DateTimeOffset(2026, 10, 31, 8, 0, 0, TimeSpan.Zero);
        var service = new TeachingAssignmentService();
        var offering = Guid.NewGuid();
        var admin = Guid.NewGuid();
        var petar = Guid.NewGuid();
        var ana = Guid.NewGuid();
        var marko = Guid.NewGuid();
        var names = new Dictionary<Guid, string> { [admin] = "Admin", [petar] = "Petar", [ana] = "Ana", [marko] = "Marko" };
        var assignments = new List<TeachingAssignment>();

        Result Assign(Guid user, Responsibility responsibility)
        {
            var check = ResponsibleTeacherRules.CheckAssignment(assignments, offering, user);
            if (check.IsFailure)
                return check;

            var assignment = new TeachingAssignment(Guid.NewGuid(), offering, user, responsibility);
            var valid = assignment.Validate();
            if (valid.IsFailure)
                return valid;

            assignments.Add(assignment);
            Console.Write($"{names[user]} je {Name(responsibility)}. ");
            return Result.Success();
        }

        Result Remove(Guid user, Guid removedBy)
        {
            var assignment = assignments.FirstOrDefault(a => a.IsActive && a.UserId == user);
            var check = ResponsibleTeacherRules.CheckRemoval(assignments, assignment, offeringIsActive: true);
            if (check.IsFailure)
                return check;

            var removal = service.Remove(assignment!, removedBy, removedAt);
            if (removal.IsFailure)
                return removal;

            // TeachingAssignment je nepromjenljiv: uklonjen zapis zamjenjuje stari, ali ostaje u spisku.
            assignments[assignments.IndexOf(assignment!)] = removal.Value!;
            Console.Write($"{names[user]} je uklonjen. ");
            return Result.Success();
        }

        void Attempt(string description, Func<Result> action)
        {
            Console.Write($"> {description}: ");
            var result = action();
            Console.WriteLine(result.IsSuccess ? "OK" : $"ODBIJENO - {Message(result.Error)}");
        }

        void List()
        {
            Console.WriteLine("  Spisak nastavnog osoblja:");
            foreach (var a in assignments)
                Console.WriteLine($"    {names[a.UserId],-6} {Name(a.Responsibility),-20} " +
                                  (a.IsActive ? "aktivan" : $"uklonjen (zapis sačuvan, uklonio: {names[a.RemovedBy]})"));
        }

        Attempt("Admin dodjeljuje Petra kao odgovornog", () => Assign(petar, Responsibility.ResponsibleTeacher));
        Attempt("Petar dodaje Marka kao asistenta", () => Assign(marko, Responsibility.Assistant));
        List();

        Attempt("Petar pokušava ukloniti sebe", () => Remove(petar, petar));
        Attempt("Petar ponovo dodaje Marka", () => Assign(marko, Responsibility.Assistant));

        Attempt("Admin dodjeljuje Anu kao drugog odgovornog", () => Assign(ana, Responsibility.ResponsibleTeacher));
        Attempt("Petar se sada uklanja", () => Remove(petar, petar));
        List();
    }

    private static string Name(Responsibility responsibility) => responsibility switch
    {
        Responsibility.ResponsibleTeacher => "odgovorni nastavnik",
        Responsibility.Teacher => "nastavnik",
        Responsibility.Assistant => "asistent",
        _ => responsibility.ToString()
    };

    private static string Message(string errorCode) => errorCode switch
    {
        ResponsibleTeacherErrorCodes.LastResponsibleTeacher =>
            "Aktivno izvođenje mora imati najmanje jednog odgovornog nastavnika. Prvo odredite drugog odgovornog.",
        ResponsibleTeacherErrorCodes.AlreadyAssigned => "Korisnik je već angažovan na ovom izvođenju.",
        ResponsibleTeacherErrorCodes.AssignmentNotActive => "Angažovanje je već uklonjeno.",
        _ => errorCode
    };
}
