using Application.Access;
using Application.Staff;
using Domain.Academic;
using Domain.Staff;
using Infrastructure.Academic;
using Infrastructure.Staff;
using NUnit.Framework;

namespace Tests.Staff;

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

    private InMemoryCourseOfferingRepository _offerings = null!;
    private InMemoryTeachingAssignmentRepository _assignments = null!;
    private InMemoryUserDirectory _users = null!;
    private TeachingStaffQueries _queries = null!;
    private FixedTimeProvider _clock = null!;

    private UserInfo _petar = null!;     // odgovorni nastavnik
    private UserInfo _ana = null!;       // nastavnik sa drugog izvođenja
    private UserInfo _asistent = null!;
    private UserInfo _marko = null!;     // student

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
    }

    private UserInfo AddUser(string name, UserRole role, bool active = true)
    {
        var user = new UserInfo(Guid.NewGuid(), name, name, "Test", role, active);
        _users.Add(user);
        return user;
    }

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

        var active = await _assignments.ListActiveByOfferingAsync(offering);
        Assert.That(active.Count(a => a.UserId == _asistent.Id), Is.EqualTo(1));
    }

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

    [Test]
    public async Task Student_cannot_be_added_as_collaborator()
    {
        var offering = await CreateOfferingAsync();
        await SeedResponsibleAsync(offering, _petar);

        var result = await Add().HandleAsync(new(_petar.Id, offering, _marko.Id, Responsibility.Assistant));

        Assert.That(result.IsSuccess, Is.False);
        Assert.That(result.Error, Does.Contain("Uloga naloga"));
    }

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

    [Test]
    public async Task Responsible_role_cannot_be_given_through_collaborator_flow()
    {
        var offering = await CreateOfferingAsync();
        await SeedResponsibleAsync(offering, _petar);

        var result = await Add().HandleAsync(new(_petar.Id, offering, _ana.Id, Responsibility.ResponsibleTeacher));

        Assert.That(result.IsSuccess, Is.False);
        Assert.That(result.Error, Does.Contain("administrator"));
    }

    [Test]
    public async Task Completed_offering_rejects_adding()
    {
        var offering = await CreateOfferingAsync(OfferingState.Completed);
        await SeedResponsibleAsync(offering, _petar);

        var result = await Add().HandleAsync(new(_petar.Id, offering, _asistent.Id, Responsibility.Assistant));

        Assert.That(result.IsSuccess, Is.False);
        Assert.That(result.Error, Does.Contain("Završeno"));
    }

    [Test]
    public async Task Unknown_offering_is_not_found()
    {
        var result = await Add().HandleAsync(new(_petar.Id, Guid.NewGuid(), _asistent.Id, Responsibility.Assistant));

        Assert.That(result.IsSuccess, Is.False);
        Assert.That(result.Error, Does.Contain("ne postoji"));
    }

    [Test]
    public async Task Empty_identifiers_are_rejected_as_invalid_input()
    {
        var offering = await CreateOfferingAsync();
        await SeedResponsibleAsync(offering, _petar);

        var result = await Add().HandleAsync(new(_petar.Id, offering, Guid.Empty, Responsibility.Assistant));

        Assert.That(result.IsSuccess, Is.False);
        Assert.That(result.Error, Does.Contain("moraju biti zadati"));
    }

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

    [Test]
    public async Task Offering_is_unchanged_after_adding_collaborator()
    {
        var offeringId = await CreateOfferingAsync();
        await SeedResponsibleAsync(offeringId, _petar);

        var before = await _offerings.GetByIdAsync(offeringId);
        Assert.That(before, Is.Not.Null);
        var stateBefore = before!.State;

        await AddOkAsync(offeringId, _petar, _asistent, Responsibility.Assistant);

        var after = await _offerings.GetByIdAsync(offeringId);
        Assert.That(after, Is.Not.Null);
        Assert.That(after!.Id, Is.EqualTo(offeringId));
        Assert.That(after.State, Is.EqualTo(stateBefore));
    }

    // ---------- uklanjanje saradnika (soft delete) ----------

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
        Assert.That(await _assignments.GetActiveAsync(offering, _asistent.Id), Is.Null);
    }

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
        Assert.That(await _assignments.GetActiveAsync(offering, _ana.Id), Is.Not.Null);
    }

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
        Assert.That(await _assignments.GetActiveAsync(ers, _asistent.Id), Is.Not.Null);
    }

    [Test]
    public async Task Responsible_teacher_cannot_be_removed_through_collaborator_flow()
    {
        var offering = await CreateOfferingAsync();
        await SeedResponsibleAsync(offering, _petar);

        var result = await Remove().HandleAsync(new(_petar.Id, offering, _petar.Id));

        Assert.That(result.IsSuccess, Is.False);
        Assert.That(result.Error, Does.Contain("administrator"));
        Assert.That(await _queries.IsResponsibleTeacherAsync(_petar.Id, offering), Is.True);
    }

    [Test]
    public async Task Removing_user_who_is_not_collaborator_is_not_found()
    {
        var offering = await CreateOfferingAsync();
        await SeedResponsibleAsync(offering, _petar);

        var result = await Remove().HandleAsync(new(_petar.Id, offering, _asistent.Id));

        Assert.That(result.IsSuccess, Is.False);
        Assert.That(result.Error, Does.Contain("nije angažovan"));
    }

    [Test]
    public async Task Completed_offering_rejects_removal()
    {
        var offering = await CreateOfferingAsync(OfferingState.Completed);
        await SeedResponsibleAsync(offering, _petar);
        var added = await _assignments.TryAddAsync(new TeachingAssignment(
            Guid.NewGuid(), offering, _asistent.Id, Responsibility.Assistant));
        Assert.That(added, Is.True);

        var result = await Remove().HandleAsync(new(_petar.Id, offering, _asistent.Id));

        Assert.That(result.IsSuccess, Is.False);
        Assert.That(result.Error, Does.Contain("Završeno"));
        Assert.That(await _assignments.GetActiveAsync(offering, _asistent.Id), Is.Not.Null);
    }

    [Test]
    public async Task Removal_on_unknown_offering_is_not_found()
    {
        var result = await Remove().HandleAsync(new(_petar.Id, Guid.NewGuid(), _asistent.Id));

        Assert.That(result.IsSuccess, Is.False);
        Assert.That(result.Error, Does.Contain("ne postoji"));
    }

    [Test]
    public async Task Removed_assignment_keeps_record_and_author()
    {
        var offering = await CreateOfferingAsync();
        await SeedResponsibleAsync(offering, _petar);
        await AddOkAsync(offering, _petar, _asistent, Responsibility.Assistant);

        await RemoveOkAsync(offering, _petar, _asistent);

        // red nije obrisan: ostaje sa podacima ko je i kada uklonjen
        Assert.That(await _assignments.GetActiveAsync(offering, _asistent.Id), Is.Null);
        var all = await _assignments.ListAllByOfferingAsync(offering);
        var removed = all.Single(a => a.UserId == _asistent.Id);
        Assert.That(removed.IsActive, Is.False);
        Assert.That(removed.RemovedBy, Is.EqualTo(_petar.Id));
        Assert.That(removed.RemovedAt, Is.EqualTo(Now));
        Assert.That(removed.OfferingId, Is.EqualTo(offering));
        // nalog uklonjenog saradnika i dalje postoji u imeniku (autorstvo ostaje čitljivo)
        Assert.That(await _users.GetByIdAsync(_asistent.Id), Is.Not.Null);
    }

    // ---------- null zahtevi ----------

    [Test]
    public async Task Null_requests_are_rejected_without_exception()
    {
        var add = await Add().HandleAsync(null!);
        var remove = await Remove().HandleAsync(null!);
        var list = await List().HandleAsync(null!);

        Assert.That(add.IsSuccess, Is.False);
        Assert.That(remove.IsSuccess, Is.False);
        Assert.That(list.IsSuccess, Is.False);
        Assert.That(add.Error, Does.Contain("nije zadat"));
    }
}
