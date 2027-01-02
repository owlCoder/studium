using Application.Access;
using Application.Staff;
using Domain.Academic;
using Domain.Staff;
using Infrastructure.Academic;
using Infrastructure.Staff;
using NUnit.Framework;

namespace Tests.Staff;

// testovi za dodavanje, uklanjanje i pregled saradnika (ST-005)
[TestFixture]
public class CollaboratorTests
{
    private static readonly DateTimeOffset Now = new(2026, 12, 1, 10, 0, 0, TimeSpan.Zero);

    // Fiksno vreme: jedan izvor vremena, test ne zavisi od sistemskog sata.
    private sealed class FixedTimeProvider : TimeProvider
    {
        private readonly DateTimeOffset _now;

        public FixedTimeProvider(DateTimeOffset now)
        {
            _now = now;
        }

        public override DateTimeOffset GetUtcNow() => _now;
    }

    // prazan korisnik, služi samo kao početna vrednost polja, SetUp ga odmah menja pravim
    private static readonly UserInfo NoUser = new(Guid.Empty, "", "", "", UserRole.Student, false);

    // polja dobijaju prave objekte odmah, a SetUp ih pravi iznova za svaki test
    private InMemoryCourseOfferingRepository _offerings = new();
    private InMemoryTeachingAssignmentRepository _assignments = new();
    private InMemoryUserDirectory _users = new();
    private TeachingStaffQueries _queries = new(new InMemoryTeachingAssignmentRepository(), new InMemoryUserDirectory());
    private FixedTimeProvider _clock = new(DateTimeOffset.UnixEpoch);

    private UserInfo _petar = NoUser;     // odgovorni nastavnik
    private UserInfo _ana = NoUser;       // nastavnik sa drugog izvođenja
    private UserInfo _asistent = NoUser;
    private UserInfo _marko = NoUser;     // student
    private UserInfo _admin = NoUser;     // administrator

    // pre svakog testa pravi sve iznova, da testovi ne utiču jedan na drugi
    [SetUp]
    public void SetUp()
    {
        _offerings = new InMemoryCourseOfferingRepository();
        _assignments = new InMemoryTeachingAssignmentRepository();
        _users = new InMemoryUserDirectory();
        _queries = new TeachingStaffQueries(_assignments, _users);
        _clock = new FixedTimeProvider(Now);

        _petar = AddUser("petar", UserRole.Teacher);
        _ana = AddUser("ana", UserRole.Teacher);
        _asistent = AddUser("asistent", UserRole.Assistant);
        _marko = AddUser("marko", UserRole.Student);
        _admin = AddUser("admin", UserRole.Administrator);
    }

    // pravi nalog sa zadatim imenom i ulogom i ubacuje ga u imenik
    private UserInfo AddUser(string name, UserRole role, bool active = true)
    {
        var user = new UserInfo(Guid.NewGuid(), name, name, "Test", role, active);
        _users.Add(user);
        return user;
    }

    // da li korisnik ima aktivno angažovanje na izvođenju (gleda listu aktivnih)
    private async Task<bool> IsActiveAsync(Guid offering, UserInfo user)
    {
        var active = await _assignments.ListActiveByOfferingAsync(offering);
        return active.Any(a => a.UserId == user.Id);
    }

    // pravi izvođenje u traženom stanju, upisuje ga u skladište i vraća njegov id
    private async Task<Guid> CreateOfferingAsync(OfferingState state = OfferingState.Active)
    {
        var created = CourseOffering.Create(Guid.NewGuid(), Guid.NewGuid(), Guid.NewGuid());
        Assert.That(created.IsSuccess, Is.True, created.Error);
        var offering = created.Value!;

        if (state is OfferingState.Active or OfferingState.Completed)
        {
            var activated = offering.ChangeState(OfferingState.Active);
            Assert.That(activated.IsSuccess, Is.True, activated.Error);
        }

        if (state == OfferingState.Completed)
        {
            var completed = offering.ChangeState(OfferingState.Completed);
            Assert.That(completed.IsSuccess, Is.True, completed.Error);
        }

        var added = await _offerings.TryAddAsync(offering);
        Assert.That(added, Is.True);
        return offering.Id;
    }

    // Odgovorni nastavnik se dodeljuje u delu ST-005 koji radi drugi član tima;
    // ovde se samo priprema stanje.
    private async Task SeedResponsibleAsync(Guid offering, UserInfo user)
    {
        var added = await _assignments.TryAddAsync(new TeachingAssignment(
            Guid.NewGuid(), offering, user.Id, Responsibility.ResponsibleTeacher));
        Assert.That(added, Is.True);
    }

    // pomoćne metode koje prave handlere nad skladištima ovog testa
    private AddCollaboratorHandler Add() => new(_offerings, _assignments, _users, _queries);
    private ListStaffHandler List() => new(_offerings, _assignments, _users, _queries);
    private RemoveCollaboratorHandler Remove() => new(_offerings, _assignments, _queries, _clock);

    // Priprema stanja: dodavanje/uklanjanje koje mora da uspe.
    private async Task AddOkAsync(Guid offering, UserInfo actor, UserInfo user, Responsibility responsibility)
    {
        var result = await Add().HandleAsync(new(actor.Id, offering, user.Id, responsibility));
        Assert.That(result.IsSuccess, Is.True, result.Error);
    }

    private async Task RemoveOkAsync(Guid offering, UserInfo actor, UserInfo user)
    {
        var result = await Remove().HandleAsync(new(actor.Id, offering, user.Id));
        Assert.That(result.IsSuccess, Is.True, result.Error);
    }

    // ---------- pozitivni scenariji ----------

    // odgovorni nastavnik dodaje asistenta, a spisak posle toga prikazuje oboje
    [Test]
    public async Task Responsible_teacher_adds_assistant_and_list_shows_both()
    {
        var offering = await CreateOfferingAsync();
        await SeedResponsibleAsync(offering, _petar);

        var added = await Add().HandleAsync(new(_petar.Id, offering, _asistent.Id, Responsibility.Assistant));
        var list = await List().HandleAsync(new(_petar.Id, offering));

        Assert.That(added.IsSuccess, Is.True);
        Assert.That(added.Value!.Responsibility, Is.EqualTo(Responsibility.Assistant));
        Assert.That(list.IsSuccess, Is.True);
        Assert.That(list.Value!.Count, Is.EqualTo(2));
    }

    // isti korisnik se ne može dodati dvaput, poruka je jasna i ne nastaje drugi red
    [Test]
    public async Task Duplicate_add_is_rejected_with_clear_message_and_creates_no_second_row()
    {
        var offering = await CreateOfferingAsync();
        await SeedResponsibleAsync(offering, _petar);
        await AddOkAsync(offering, _petar, _asistent, Responsibility.Assistant);

        var second = await Add().HandleAsync(new(_petar.Id, offering, _asistent.Id, Responsibility.Assistant));

        Assert.That(second.IsSuccess, Is.False);
        Assert.That(second.Error, Does.Contain("već angažovan"));
        Assert.That(second.Error, Does.Contain("asistent"));

        // u skladištu asistent ima tačno jedan aktivan red
        var active = await _assignments.ListActiveByOfferingAsync(offering);
        Assert.That(active.Count(a => a.UserId == _asistent.Id), Is.EqualTo(1));
    }

    // poruka o duplikatu navodi ulogu koju korisnik već ima
    [Test]
    public async Task Already_assigned_user_gets_message_with_current_role()
    {
        var offering = await CreateOfferingAsync();
        await SeedResponsibleAsync(offering, _petar);
        await AddOkAsync(offering, _petar, _ana, Responsibility.Teacher);

        var result = await Add().HandleAsync(new(_petar.Id, offering, _ana.Id, Responsibility.Assistant));

        Assert.That(result.IsSuccess, Is.False);
        Assert.That(result.Error, Does.Contain("nastavnik"));
    }

    // 20 istovremenih zahteva za istog korisnika daju tačno jedan uspeh
    [Test]
    public async Task Concurrent_adds_of_same_user_create_exactly_one_assignment()
    {
        var offering = await CreateOfferingAsync();
        await SeedResponsibleAsync(offering, _petar);

        var tasks = Enumerable.Range(0, 20).Select(_ => Task.Run(
            () => Add().HandleAsync(new(_petar.Id, offering, _asistent.Id, Responsibility.Assistant))));
        var results = await Task.WhenAll(tasks);

        Assert.That(results.Count(r => r.IsSuccess), Is.EqualTo(1));
        var active = await _assignments.ListActiveByOfferingAsync(offering);
        Assert.That(active.Count(a => a.UserId == _asistent.Id), Is.EqualTo(1));
    }

    // ---------- negativni scenariji ----------

    // nastavnik sa drugog izvođenja ne sme da dodaje saradnike na ovo izvođenje
    [Test]
    public async Task Teacher_of_other_offering_cannot_add_collaborator()
    {
        var ers = await CreateOfferingAsync();
        var other = await CreateOfferingAsync();
        await SeedResponsibleAsync(ers, _petar);
        await SeedResponsibleAsync(other, _ana);

        var result = await Add().HandleAsync(new(_ana.Id, ers, _asistent.Id, Responsibility.Assistant));

        Assert.That(result.IsSuccess, Is.False);
        Assert.That(result.Error, Does.Contain("Samo odgovorni nastavnik"));

        // odbijena operacija ne menja podatke
        var active = await _assignments.ListActiveByOfferingAsync(ers);
        Assert.That(active.Count, Is.EqualTo(1));
    }

    // asistent ne sme da dodaje saradnike
    [Test]
    public async Task Assistant_cannot_add_collaborator()
    {
        var offering = await CreateOfferingAsync();
        await SeedResponsibleAsync(offering, _petar);
        await AddOkAsync(offering, _petar, _asistent, Responsibility.Assistant);

        var result = await Add().HandleAsync(new(_asistent.Id, offering, _ana.Id, Responsibility.Teacher));

        Assert.That(result.IsSuccess, Is.False);
        Assert.That(result.Error, Does.Contain("Samo odgovorni nastavnik"));
    }

    // student ne može da bude saradnik
    [Test]
    public async Task Student_cannot_be_added_as_collaborator()
    {
        var offering = await CreateOfferingAsync();
        await SeedResponsibleAsync(offering, _petar);

        var result = await Add().HandleAsync(new(_petar.Id, offering, _marko.Id, Responsibility.Assistant));

        Assert.That(result.IsSuccess, Is.False);
        Assert.That(result.Error, Does.Contain("Uloga naloga"));
    }

    // deaktiviran nalog ne može da se doda
    [Test]
    public async Task Deactivated_account_cannot_be_added()
    {
        var offering = await CreateOfferingAsync();
        await SeedResponsibleAsync(offering, _petar);
        var inactive = AddUser("neaktivan", UserRole.Assistant, active: false);

        var result = await Add().HandleAsync(new(_petar.Id, offering, inactive.Id, Responsibility.Assistant));

        Assert.That(result.IsSuccess, Is.False);
        Assert.That(result.Error, Does.Contain("deaktiviran"));
    }

    // ulogu odgovornog nastavnika ovaj tok ne daje, to radi administrator
    [Test]
    public async Task Responsible_role_cannot_be_given_through_collaborator_flow()
    {
        var offering = await CreateOfferingAsync();
        await SeedResponsibleAsync(offering, _petar);

        var result = await Add().HandleAsync(new(_petar.Id, offering, _ana.Id, Responsibility.ResponsibleTeacher));

        Assert.That(result.IsSuccess, Is.False);
        Assert.That(result.Error, Does.Contain("administrator"));
    }

    // završeno izvođenje ne prima nove saradnike
    [Test]
    public async Task Completed_offering_rejects_adding()
    {
        var offering = await CreateOfferingAsync(OfferingState.Completed);
        await SeedResponsibleAsync(offering, _petar);

        var result = await Add().HandleAsync(new(_petar.Id, offering, _asistent.Id, Responsibility.Assistant));

        Assert.That(result.IsSuccess, Is.False);
        Assert.That(result.Error, Does.Contain("Završeno"));
    }

    // izvođenje koje ne postoji daje poruku da ne postoji
    [Test]
    public async Task Unknown_offering_is_not_found()
    {
        var result = await Add().HandleAsync(new(_petar.Id, Guid.NewGuid(), _asistent.Id, Responsibility.Assistant));

        Assert.That(result.IsSuccess, Is.False);
        Assert.That(result.Error, Does.Contain("ne postoji"));
    }

    // prazan id se odbija kao neispravan unos
    [Test]
    public async Task Empty_identifiers_are_rejected_as_invalid_input()
    {
        var offering = await CreateOfferingAsync();
        await SeedResponsibleAsync(offering, _petar);

        var result = await Add().HandleAsync(new(_petar.Id, offering, Guid.Empty, Responsibility.Assistant));

        Assert.That(result.IsSuccess, Is.False);
        Assert.That(result.Error, Does.Contain("moraju biti zadati"));
    }

    // neko ko nije u osoblju ne može da vidi spisak
    [Test]
    public async Task Non_staff_cannot_list_staff()
    {
        var offering = await CreateOfferingAsync();
        await SeedResponsibleAsync(offering, _petar);

        var result = await List().HandleAsync(new(_marko.Id, offering));

        Assert.That(result.IsSuccess, Is.False);
        Assert.That(result.Error, Does.Contain("članovi osoblja"));
    }

    // ---------- regresija (ST-004 repozitorijum ostaje nepromenjen) ----------

    // dodavanje saradnika ne menja samo izvođenje
    [Test]
    public async Task Offering_is_unchanged_after_adding_collaborator()
    {
        var offeringId = await CreateOfferingAsync();
        await SeedResponsibleAsync(offeringId, _petar);

        // stanje izvođenja čitam preko liste, jedan red znači da izvođenje postoji
        var before = await _offerings.ListStatusesAsync(new[] { offeringId });
        Assert.That(before.Count, Is.EqualTo(1));
        var stateBefore = before[0].State;

        await AddOkAsync(offeringId, _petar, _asistent, Responsibility.Assistant);

        // isto čitanje posle dodavanja, id i stanje moraju biti isti kao pre
        var after = await _offerings.ListStatusesAsync(new[] { offeringId });
        Assert.That(after.Count, Is.EqualTo(1));
        Assert.That(after[0].OfferingId, Is.EqualTo(offeringId));
        Assert.That(after[0].State, Is.EqualTo(stateBefore));
    }

    // ---------- uklanjanje saradnika (soft delete) ----------

    // posle uklanjanja asistent nestaje iz spiska
    [Test]
    public async Task Responsible_teacher_removes_assistant_and_list_hides_him()
    {
        var offering = await CreateOfferingAsync();
        await SeedResponsibleAsync(offering, _petar);
        await AddOkAsync(offering, _petar, _asistent, Responsibility.Assistant);

        await RemoveOkAsync(offering, _petar, _asistent);

        var list = await List().HandleAsync(new(_petar.Id, offering));
        Assert.That(list.IsSuccess, Is.True);
        Assert.That(list.Value!.Count, Is.EqualTo(1));
        Assert.That(await IsActiveAsync(offering, _asistent), Is.False);
    }

    // uklonjeni saradnik može ponovo da se doda
    [Test]
    public async Task Removed_collaborator_can_be_added_again()
    {
        var offering = await CreateOfferingAsync();
        await SeedResponsibleAsync(offering, _petar);
        await AddOkAsync(offering, _petar, _asistent, Responsibility.Assistant);
        await RemoveOkAsync(offering, _petar, _asistent);

        await AddOkAsync(offering, _petar, _asistent, Responsibility.Assistant);

        var list = await List().HandleAsync(new(_petar.Id, offering));
        Assert.That(list.Value!.Count, Is.EqualTo(2));
    }

    // asistent ne sme da uklanja saradnike
    [Test]
    public async Task Assistant_cannot_remove_collaborator()
    {
        var offering = await CreateOfferingAsync();
        await SeedResponsibleAsync(offering, _petar);
        await AddOkAsync(offering, _petar, _asistent, Responsibility.Assistant);
        await AddOkAsync(offering, _petar, _ana, Responsibility.Teacher);

        var result = await Remove().HandleAsync(new(_asistent.Id, offering, _ana.Id));

        Assert.That(result.IsSuccess, Is.False);
        Assert.That(result.Error, Does.Contain("Samo odgovorni nastavnik"));

        // Ana je i dalje aktivna, odbijeno uklanjanje ništa ne menja
        Assert.That(await IsActiveAsync(offering, _ana), Is.True);
    }

    // nastavnik sa drugog izvođenja ne sme da uklanja saradnike sa ovog
    [Test]
    public async Task Teacher_of_other_offering_cannot_remove_collaborator()
    {
        var ers = await CreateOfferingAsync();
        var other = await CreateOfferingAsync();
        await SeedResponsibleAsync(ers, _petar);
        await SeedResponsibleAsync(other, _ana);
        await AddOkAsync(ers, _petar, _asistent, Responsibility.Assistant);

        var result = await Remove().HandleAsync(new(_ana.Id, ers, _asistent.Id));

        Assert.That(result.IsSuccess, Is.False);
        Assert.That(result.Error, Does.Contain("Samo odgovorni nastavnik"));
        Assert.That(await IsActiveAsync(ers, _asistent), Is.True);
    }

    // odgovorni nastavnik ne može da ukloni sebe dok je jedini odgovorni, a poruka je ista kao svuda
    [Test]
    public async Task Responsible_teacher_cannot_remove_self_while_only_responsible()
    {
        var offering = await CreateOfferingAsync();
        await SeedResponsibleAsync(offering, _petar);

        var result = await Remove().HandleAsync(new(_petar.Id, offering, _petar.Id));

        Assert.That(result.IsSuccess, Is.False);
        Assert.That(result.Error,
            Is.EqualTo(ResponsibleTeacherMessages.Explain(ResponsibleTeacherErrorCodes.CannotRemoveSelf)));
        Assert.That(await _queries.IsResponsibleTeacherAsync(_petar.Id, offering), Is.True);
    }

    // ni administrator ne može da ukloni jedinog odgovornog nastavnika
    [Test]
    public async Task Administrator_cannot_remove_the_only_responsible_teacher()
    {
        var offering = await CreateOfferingAsync();
        await SeedResponsibleAsync(offering, _petar);

        var result = await Remove().HandleAsync(new(_admin.Id, offering, _petar.Id));

        Assert.That(result.IsSuccess, Is.False);
        Assert.That(result.Error,
            Is.EqualTo(ResponsibleTeacherMessages.Explain(ResponsibleTeacherErrorCodes.LastResponsibleTeacher)));
        Assert.That(await _queries.IsResponsibleTeacherAsync(_petar.Id, offering), Is.True);
    }

    // administrator uklanja odgovornog nastavnika kad na izvođenju postoji još jedan odgovorni
    [Test]
    public async Task Administrator_removes_responsible_teacher_when_another_exists()
    {
        var offering = await CreateOfferingAsync();
        await SeedResponsibleAsync(offering, _petar);
        await SeedResponsibleAsync(offering, _ana);

        await RemoveOkAsync(offering, _admin, _petar);

        Assert.That(await IsActiveAsync(offering, _petar), Is.False);
        Assert.That(await IsActiveAsync(offering, _ana), Is.True);

        // uklonjeni zapis ostaje, sa podatkom ko ga je i kada uklonio
        var all = await _assignments.ListAllByOfferingAsync(offering);
        var removed = all.Single(a => a.UserId == _petar.Id);
        Assert.That(removed.RemovedBy, Is.EqualTo(_admin.Id));
        Assert.That(removed.RemovedAt, Is.EqualTo(Now));
    }

    // odgovorni nastavnik ne može da ukloni drugog odgovornog, to radi samo administrator
    [Test]
    public async Task Responsible_teacher_cannot_remove_another_responsible_teacher()
    {
        var offering = await CreateOfferingAsync();
        await SeedResponsibleAsync(offering, _petar);
        await SeedResponsibleAsync(offering, _ana);

        var result = await Remove().HandleAsync(new(_petar.Id, offering, _ana.Id));

        Assert.That(result.IsSuccess, Is.False);
        Assert.That(result.Error, Is.EqualTo(ResponsibleTeacherMessages.Explain(ResponsibleTeacherErrorCodes.OnlyAdministratorRemoves)));
        Assert.That(await IsActiveAsync(offering, _ana), Is.True);
    }

    // uklanjanje nekoga ko nije saradnik daje poruku da nije angažovan
    [Test]
    public async Task Removing_user_who_is_not_collaborator_is_not_found()
    {
        var offering = await CreateOfferingAsync();
        await SeedResponsibleAsync(offering, _petar);

        var result = await Remove().HandleAsync(new(_petar.Id, offering, _asistent.Id));

        Assert.That(result.IsSuccess, Is.False);
        Assert.That(result.Error, Does.Contain("nije angažovan"));
    }

    // završeno izvođenje ne dozvoljava uklanjanje
    [Test]
    public async Task Completed_offering_rejects_removal()
    {
        var offering = await CreateOfferingAsync(OfferingState.Completed);
        await SeedResponsibleAsync(offering, _petar);

        // asistenta upisujem direktno u skladište, jer dodavanje na završeno izvođenje nije dozvoljeno
        var added = await _assignments.TryAddAsync(new TeachingAssignment(
            Guid.NewGuid(), offering, _asistent.Id, Responsibility.Assistant));
        Assert.That(added, Is.True);

        var result = await Remove().HandleAsync(new(_petar.Id, offering, _asistent.Id));

        Assert.That(result.IsSuccess, Is.False);
        Assert.That(result.Error, Does.Contain("Završeno"));
        Assert.That(await IsActiveAsync(offering, _asistent), Is.True);
    }

    // uklanjanje na izvođenju koje ne postoji daje poruku da ne postoji
    [Test]
    public async Task Removal_on_unknown_offering_is_not_found()
    {
        var result = await Remove().HandleAsync(new(_petar.Id, Guid.NewGuid(), _asistent.Id));

        Assert.That(result.IsSuccess, Is.False);
        Assert.That(result.Error, Does.Contain("ne postoji"));
    }

    // uklonjeni red ostaje sačuvan sa podatkom ko ga je i kada uklonio
    [Test]
    public async Task Removed_assignment_keeps_record_and_author()
    {
        var offering = await CreateOfferingAsync();
        await SeedResponsibleAsync(offering, _petar);
        await AddOkAsync(offering, _petar, _asistent, Responsibility.Assistant);

        await RemoveOkAsync(offering, _petar, _asistent);

        // red nije obrisan: ostaje sa podacima ko je i kada uklonjen
        Assert.That(await IsActiveAsync(offering, _asistent), Is.False);
        var all = await _assignments.ListAllByOfferingAsync(offering);
        var removed = all.Single(a => a.UserId == _asistent.Id);
        Assert.That(removed.IsActive, Is.False);
        Assert.That(removed.RemovedBy, Is.EqualTo(_petar.Id));
        Assert.That(removed.RemovedAt, Is.EqualTo(Now));
        Assert.That(removed.OfferingId, Is.EqualTo(offering));

        // nalog uklonjenog saradnika i dalje postoji u imeniku (autorstvo ostaje čitljivo)
        var accounts = await _users.ListByIdAsync(_asistent.Id);
        Assert.That(accounts.Count, Is.EqualTo(1));
    }
}
