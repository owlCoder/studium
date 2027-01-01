using Application.Access;
using Application.Staff;
using Domain.Academic;
using Domain.Staff;
using Infrastructure.Academic;
using Infrastructure.Staff;
using NUnit.Framework;

namespace Tests.Staff;

/// <summary>
/// ST-005: ko sme, a ko ne sme da dodaje, uklanja i pregleda saradnike,
/// i da odbijena radnja ne menja podatke.
/// </summary>
[TestFixture]
public sealed class StaffAccessTests
{
    private InMemoryCourseOfferingRepository _offerings = new();
    private InMemoryTeachingAssignmentRepository _assignments = new();
    private InMemoryUserDirectory _users = new();
    private TeachingStaffQueries _queries = new(new InMemoryTeachingAssignmentRepository(), new InMemoryUserDirectory());

    private Guid _offeringId;
    private readonly Guid _responsibleId = Guid.NewGuid();
    private readonly Guid _teacherId = Guid.NewGuid();
    private readonly Guid _assistantId = Guid.NewGuid();
    private readonly Guid _studentId = Guid.NewGuid();
    private readonly Guid _adminId = Guid.NewGuid();
    private readonly Guid _newTeacherId = Guid.NewGuid();

    [SetUp]
    public async Task SetUp()
    {
        _offerings = new InMemoryCourseOfferingRepository();
        _assignments = new InMemoryTeachingAssignmentRepository();
        _users = new InMemoryUserDirectory();
        _queries = new TeachingStaffQueries(_assignments, _users);

        AddUser(_responsibleId, "petar", UserRole.Teacher);
        AddUser(_teacherId, "ana", UserRole.Teacher);
        AddUser(_assistantId, "asistent", UserRole.Assistant);
        AddUser(_studentId, "marko", UserRole.Student);
        AddUser(_adminId, "admin", UserRole.Administrator);
        AddUser(_newTeacherId, "jovan", UserRole.Teacher);

        var created = CourseOffering.Create(Guid.NewGuid(), Guid.NewGuid(), Guid.NewGuid());
        Assert.That(created.IsSuccess, Is.True, created.Error);
        var offering = created.Value!;
        Assert.That(offering.ChangeState(OfferingState.Active).IsSuccess, Is.True);
        Assert.That(await _offerings.TryAddAsync(offering), Is.True);
        _offeringId = offering.Id;

        await SeedAsync(_responsibleId, Responsibility.ResponsibleTeacher);
        await SeedAsync(_teacherId, Responsibility.Teacher);
        await SeedAsync(_assistantId, Responsibility.Assistant);
    }

    private void AddUser(Guid id, string name, UserRole role) =>
        _users.Add(new UserInfo(id, name, name, "Test", role, true));

    private async Task SeedAsync(Guid userId, Responsibility responsibility) =>
        Assert.That(await _assignments.TryAddAsync(
            new TeachingAssignment(Guid.NewGuid(), _offeringId, userId, responsibility)), Is.True);

    private Guid Actor(string who) => who switch
    {
        "teacher" => _teacherId,
        "assistant" => _assistantId,
        "student" => _studentId,
        "admin" => _adminId,
        _ => Guid.Empty
    };

    private async Task<int> ActiveCountAsync() =>
        (await _assignments.ListActiveByOfferingAsync(_offeringId)).Count;

    private AddCollaboratorHandler Add() => new(_offerings, _assignments, _users, _queries);
    private RemoveCollaboratorHandler Remove() => new(_offerings, _assignments, _queries, TimeProvider.System);
    private ListStaffHandler List() => new(_offerings, _assignments, _users, _queries);

    // --- Dodavanje saradnika ---

    [Test]
    public async Task Add_ResponsibleTeacher_IsAllowed()
    {
        var result = await Add().HandleAsync(
            new AddCollaboratorCommand(_responsibleId, _offeringId, _newTeacherId, Responsibility.Teacher));

        Assert.That(result.IsSuccess, Is.True, result.Error);
        Assert.That(await ActiveCountAsync(), Is.EqualTo(4));
    }

    [TestCase("teacher")]
    [TestCase("assistant")]
    [TestCase("student")]
    [TestCase("admin")]
    public async Task Add_ByAnyoneExceptResponsibleTeacher_IsRejected_AndNothingChanges(string who)
    {
        var result = await Add().HandleAsync(
            new AddCollaboratorCommand(Actor(who), _offeringId, _newTeacherId, Responsibility.Teacher));

        Assert.That(result.IsFailure, Is.True);
        Assert.That(result.Error, Does.Contain("Samo odgovorni nastavnik"));
        Assert.That(await ActiveCountAsync(), Is.EqualTo(3));
    }

    [Test]
    public async Task Add_NotLoggedIn_IsRejected_AndNothingChanges()
    {
        var result = await Add().HandleAsync(
            new AddCollaboratorCommand(Guid.Empty, _offeringId, _newTeacherId, Responsibility.Teacher));

        Assert.That(result.IsFailure, Is.True);
        Assert.That(result.Error, Is.EqualTo("Izvršilac, izvođenje i korisnik moraju biti zadati."));
        Assert.That(await ActiveCountAsync(), Is.EqualTo(3));
    }

    // --- Uklanjanje saradnika (uklanja se asistent) ---

    [Test]
    public async Task Remove_ResponsibleTeacher_IsAllowed()
    {
        var result = await Remove().HandleAsync(
            new RemoveCollaboratorCommand(_responsibleId, _offeringId, _assistantId));

        Assert.That(result.IsSuccess, Is.True, result.Error);
        Assert.That(await ActiveCountAsync(), Is.EqualTo(2));
    }

    [TestCase("teacher")]
    [TestCase("assistant")]
    [TestCase("student")]
    [TestCase("admin")]
    public async Task Remove_ByAnyoneExceptResponsibleTeacher_IsRejected_AndNothingChanges(string who)
    {
        var result = await Remove().HandleAsync(
            new RemoveCollaboratorCommand(Actor(who), _offeringId, _assistantId));

        Assert.That(result.IsFailure, Is.True);
        Assert.That(result.Error, Does.Contain("Samo odgovorni nastavnik"));
        Assert.That(await ActiveCountAsync(), Is.EqualTo(3));
    }

    [Test]
    public async Task Remove_NotLoggedIn_IsRejected_AndNothingChanges()
    {
        var result = await Remove().HandleAsync(
            new RemoveCollaboratorCommand(Guid.Empty, _offeringId, _assistantId));

        Assert.That(result.IsFailure, Is.True);
        Assert.That(result.Error, Is.EqualTo("Izvršilac, izvođenje i korisnik moraju biti zadati."));
        Assert.That(await ActiveCountAsync(), Is.EqualTo(3));
    }

    // --- Pregled spiska saradnika ---

    [TestCase("teacher")]
    [TestCase("assistant")]
    public async Task List_StaffMember_IsAllowed(string who)
    {
        var result = await List().HandleAsync(new ListStaffQuery(Actor(who), _offeringId));

        Assert.That(result.IsSuccess, Is.True, result.Error);
        Assert.That(result.Value.Count, Is.EqualTo(3));
    }

    [TestCase("student")]
    [TestCase("admin")]
    public async Task List_ByNonStaff_IsRejected(string who)
    {
        var result = await List().HandleAsync(new ListStaffQuery(Actor(who), _offeringId));

        Assert.That(result.IsFailure, Is.True);
        Assert.That(result.Error, Does.Contain("članovi osoblja"));
    }

    [Test]
    public async Task List_NotLoggedIn_IsRejected()
    {
        var result = await List().HandleAsync(new ListStaffQuery(Guid.Empty, _offeringId));

        Assert.That(result.IsFailure, Is.True);
        Assert.That(result.Error, Is.EqualTo("Izvršilac i izvođenje moraju biti zadati."));
    }
}
