using Application.Academic;
using Application.Access;
using Application.Staff;
using Application.Users;
using Domain.Academic;
using Domain.Common;
using Domain.Staff;
using Infrastructure.Staff;
using AccountRole = Domain.Users.UserRole;
using UserAccount = Domain.Users.User;
using AccountError = Domain.Results.Error;

namespace Infrastructure.Demo;

/// <summary>
/// ST-004 (tim 5): početni podaci za demonstraciju celog toka pripreme predmeta.
/// Upisuju se samo ako u bazi još nema godine 2025/2026, pa ponovno pokretanje
/// ne briše i ne duplira postojeće podatke. Identifikatori su stalni, pa se i posle
/// ponovnog pokretanja zna ko je ko. Podaci su sintetički. Greške idu kroz Result, bez praznih vrednosti.
/// </summary>
public static class InitialAcademicData
{
    public const string PreviousYearLabel = "2025/2026";

    public static readonly Guid PreviousYearId = Guid.Parse("a0000000-0000-0000-0000-000000002025");
    public static readonly Guid ErsPreviousOfferingId = Guid.Parse("b0000000-0000-0000-0000-000000000001");
    public static readonly Guid OibPreviousOfferingId = Guid.Parse("b0000000-0000-0000-0000-000000000002");

    public static readonly Guid AdminId = Guid.Parse("c0000000-0000-0000-0000-000000000001");
    public static readonly Guid PetarId = Guid.Parse("c0000000-0000-0000-0000-000000000002");
    public static readonly Guid AnaId = Guid.Parse("c0000000-0000-0000-0000-000000000003");
    public static readonly Guid MarkoId = Guid.Parse("c0000000-0000-0000-0000-000000000004");

    // Isti trenutak aktivacije kao kod demo naloga tima za naloge (DemoUsers).
    private static readonly DateTimeOffset AccountsActivatedAtUtc = new(2026, 1, 1, 0, 0, 0, TimeSpan.Zero);

    /// <summary>
    /// Korisnici pripadaju ST-001/002, pa se ne čuvaju u našoj bazi.
    /// Svako pokretanje pravi iste korisnike sa istim identifikatorima.
    /// </summary>
    public static InMemoryUserDirectory CreateUsers()
    {
        var users = new InMemoryUserDirectory();
        users.Add(new UserInfo(AdminId, "admin", "Admin", "Studium", UserRole.Administrator, true));
        users.Add(new UserInfo(PetarId, "petar", "Petar", "Petrović", UserRole.Teacher, true));
        users.Add(new UserInfo(AnaId, "ana", "Ana", "Anić", UserRole.Assistant, true));
        users.Add(new UserInfo(MarkoId, "marko", "Marko", "Marković", UserRole.Teacher, true));
        return users;
    }

    /// <summary>
    /// Petar, Ana i Marko kao stvarni nalozi (ST-001), da ih Api prepozna kao osoblje iz početnih podataka.
    /// Upisuje se samo nalog čiji Id još ne postoji, pa ponovno pokretanje ništa ne duplira i ne menja.
    /// Fajlove tima za naloge ne menja: koristi samo njihov IUserRepository.AddAsync.
    /// </summary>
    public static async Task<Result> AddAccountsAsync(
        IUserRepository accounts,
        CancellationToken cancellationToken = default)
    {
        var staff = new[]
        {
            (Id: PetarId, FirstName: "Petar", LastName: "Petrović", Username: "petar", Role: AccountRole.Nastavnik),
            (Id: AnaId, FirstName: "Ana", LastName: "Anić", Username: "ana", Role: AccountRole.Asistent),
            (Id: MarkoId, FirstName: "Marko", LastName: "Marković", Username: "marko", Role: AccountRole.Nastavnik)
        };

        foreach (var person in staff)
        {
            // 1. Nalog već postoji: ne dira se.
            if (await accounts.GetByIdAsync(person.Id, cancellationToken) is UserAccount)
            {
                continue;
            }

            // 2. Novi nalog prolazi kroz ista pravila kao svaki drugi (User.Create, Activate).
            var created = UserAccount.Create(person.Id, person.FirstName, person.LastName, person.Username, person.Role);
            if (created.IsFailure || created.Value is not UserAccount account)
            {
                return Result.Failure(created.Error);
            }

            // Activate je iz modela naloga i vraća njihov Result (Domain.Results), pa se poruka prevodi u naš.
            var activated = account.Activate(AccountsActivatedAtUtc);
            if (!activated.IsSuccess)
            {
                return Result.Failure(activated.Error is AccountError error
                    ? error.Message
                    : "Nalog nije aktiviran.");
            }

            // 3. Upis preko repozitorijuma naloga
            var added = await accounts.AddAsync(account, cancellationToken);
            if (added.IsFailure)
            {
                return added;
            }
        }

        return Result.Success();
    }

    /// <summary>
    /// Upisuje početne podatke ako ih nema. Vraća true ako je upisao, false ako su već postojali.
    /// </summary>
    public static async Task<Result<bool>> SeedAsync(
        IAcademicYearRepository years,
        ICourseOfferingRepository offerings,
        ITeachingAssignmentRepository assignments,
        CancellationToken cancellationToken = default)
    {
        // 1. Ako početni podaci već postoje, ništa se ne upisuje.
        if (await years.ExistsByLabelAsync(PreviousYearLabel, cancellationToken))
        {
            return Result<bool>.Success(false);
        }

        // 2. Prošla akademska godina.
        var year = AcademicYear.Create(
            PreviousYearId, PreviousYearLabel, new DateTime(2025, 10, 1), new DateTime(2026, 9, 30));
        if (year.IsFailure
            || year.Value is not AcademicYear academicYear
            || !await years.TryAddAsync(academicYear, cancellationToken))
        {
            return Result<bool>.Failure("Početna akademska godina nije upisana.");
        }

        // 3. ERS: završeno i arhivirano izvođenje.
        var ers = await AddCompletedOfferingAsync(
            offerings, ErsPreviousOfferingId, DemoData.ErsId, true, cancellationToken);
        if (ers.IsFailure)
        {
            return Result<bool>.Failure(ers.Error);
        }

        // 4. OIB: završeno izvođenje, još nije arhivirano.
        var oib = await AddCompletedOfferingAsync(
            offerings, OibPreviousOfferingId, DemoData.OibId, false, cancellationToken);
        if (oib.IsFailure)
        {
            return Result<bool>.Failure(oib.Error);
        }

        // 5. Petar je bio odgovorni nastavnik na oba izvođenja.
        var ersResponsible = new TeachingAssignment(
            Guid.Parse("d0000000-0000-0000-0000-000000000001"),
            ErsPreviousOfferingId, PetarId, Responsibility.ResponsibleTeacher);
        var oibResponsible = new TeachingAssignment(
            Guid.Parse("d0000000-0000-0000-0000-000000000002"),
            OibPreviousOfferingId, PetarId, Responsibility.ResponsibleTeacher);

        if (!await assignments.TryAddAsync(ersResponsible, cancellationToken)
            || !await assignments.TryAddAsync(oibResponsible, cancellationToken))
        {
            return Result<bool>.Failure("Početni odgovorni nastavnici nisu upisani.");
        }

        return Result<bool>.Success(true);
    }

    // Izvođenje prolazi kroz ista pravila kao u aplikaciji: U pripremi → Aktivno → Završeno (→ arhivirano).
    private static async Task<Result> AddCompletedOfferingAsync(
        ICourseOfferingRepository offerings,
        Guid offeringId,
        Guid courseId,
        bool archive,
        CancellationToken cancellationToken)
    {
        var created = CourseOffering.Create(offeringId, courseId, PreviousYearId);
        if (created.IsFailure || created.Value is not CourseOffering offering)
        {
            return Result.Failure(created.Error);
        }

        var activated = offering.ChangeState(OfferingState.Active);
        if (activated.IsFailure)
        {
            return activated;
        }

        var completed = offering.ChangeState(OfferingState.Completed);
        if (completed.IsFailure)
        {
            return completed;
        }

        if (archive)
        {
            var archived = offering.Archive();
            if (archived.IsFailure)
            {
                return archived;
            }
        }

        return await offerings.TryAddAsync(offering, cancellationToken)
            ? Result.Success()
            : Result.Failure("Početno izvođenje nije upisano.");
    }
}
