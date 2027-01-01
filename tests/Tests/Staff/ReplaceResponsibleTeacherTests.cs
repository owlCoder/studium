using Application.Access;
using Application.Staff;
using Domain.Academic;
using Domain.Common;
using Domain.Staff;
using Infrastructure.Academic;
using Infrastructure.Staff;
using NUnit.Framework;

namespace Tests.Staff;

/// <summary>ST-005: administrator mijenja odgovornog nastavnika drugim nastavnikom.</summary>
[TestFixture]
public sealed class ReplaceResponsibleTeacherTests
{
    private static readonly UserContext Admin = new(Guid.NewGuid(), UserRole.Administrator);

    private InMemoryCourseOfferingRepository _offerings = new();
    private InMemoryTeachingAssignmentRepository _assignments = new();
    private InMemoryUserDirectory _users = new();

    private CourseOffering _offering = NewOffering();
    private Guid _petar; // trenutni odgovorni nastavnik
    private Guid _ana;   // nastavnik koji ga mijenja

    [SetUp]
    public async Task SetUp()
    {
        _offerings = new InMemoryCourseOfferingRepository();
        _assignments = new InMemoryTeachingAssignmentRepository();
        _users = new InMemoryUserDirectory();

        _offering = NewOffering();
        _offering.ChangeState(OfferingState.Active);
        await _offerings.TryAddAsync(_offering);

        _petar = AddUser(UserRole.Teacher);
        _ana = AddUser(UserRole.Teacher);
        await AddAssignmentAsync(_petar, Responsibility.ResponsibleTeacher);
    }

    // ---------- Pozitivni ----------

    [Test]
    public async Task TeacherNotOnOffering_IsAddedAsResponsible()
    {
        var result = await ReplaceAsync(Admin, _petar, _ana);

        Assert.That(result.IsSuccess, Is.True, result.Error);
        Assert.That(await ActiveResponsibleAsync(), Is.EqualTo(new[] { _ana }));
    }

    [Test]
    public async Task TeacherAlreadyOnOffering_IsPromoted_WithoutSecondRecord()
    {
        await AddAssignmentAsync(_ana, Responsibility.Teacher);

        var result = await ReplaceAsync(Admin, _petar, _ana);

        Assert.That(result.IsSuccess, Is.True, result.Error);
        Assert.That(await ActiveResponsibleAsync(), Is.EqualTo(new[] { _ana }));
        Assert.That(await _assignments.ListAllByOfferingAsync(_offering.Id), Has.Count.EqualTo(2));
    }

    [Test]
    public async Task Replacement_KeepsOldRecord_WithWhoRemovedIt()
    {
        await ReplaceAsync(Admin, _petar, _ana);

        var all = await _assignments.ListAllByOfferingAsync(_offering.Id);
        var oldRecord = all.Single(a => a.UserId == _petar);
        Assert.That(oldRecord.IsActive, Is.False);
        Assert.That(oldRecord.RemovedBy, Is.EqualTo(Admin.UserId));
    }

    // ---------- Negativni ----------

    [Test]
    public async Task AssistantOnOffering_IsRejected()
    {
        var asistent = AddUser(UserRole.Assistant);
        await AddAssignmentAsync(asistent, Responsibility.Assistant);

        await AssertRejectedAsync(Admin, _petar, asistent, ResponsibleTeacherErrorCodes.UserNotTeacher);
    }

    [TestCase(UserRole.Teacher)]
    [TestCase(UserRole.Assistant)]
    [TestCase(UserRole.Student)]
    public async Task NonAdministrator_IsRejected(UserRole role)
    {
        var requester = new UserContext(Guid.NewGuid(), role);

        await AssertRejectedAsync(requester, _petar, _ana, ResponsibleTeacherErrorCodes.NotAdministrator);
    }

    [Test]
    public async Task RequesterWithoutIdentity_IsRejected()
    {
        var requester = new UserContext(Guid.Empty, UserRole.Administrator);

        await AssertRejectedAsync(requester, _petar, _ana, ResponsibleTeacherErrorCodes.NotAdministrator);
    }

    [Test]
    public async Task UnknownOffering_IsRejected()
    {
        var result = await CreateHandler().HandleAsync(
            new ReplaceResponsibleTeacherCommand(Admin, Guid.NewGuid(), _petar, _ana));

        Assert.That(result.Error,
            Is.EqualTo(ResponsibleTeacherMessages.Explain(ResponsibleTeacherErrorCodes.OfferingNotFound)));
    }

    [Test]
    public async Task CompletedOffering_IsRejected()
    {
        _offering.ChangeState(OfferingState.Completed);
        await _offerings.UpdateAsync(_offering);

        await AssertRejectedAsync(Admin, _petar, _ana, ResponsibleTeacherErrorCodes.OfferingClosed);
    }

    [Test]
    public async Task PersonWhoIsNotResponsible_CannotBeReplaced()
    {
        var marko = AddUser(UserRole.Teacher);
        await AddAssignmentAsync(marko, Responsibility.Teacher);

        await AssertRejectedAsync(Admin, marko, _ana, ResponsibleTeacherErrorCodes.CurrentResponsibleNotFound);
    }

    [Test]
    public async Task UnknownNewUser_IsRejected()
    {
        await AssertRejectedAsync(Admin, _petar, Guid.NewGuid(), ResponsibleTeacherErrorCodes.UserNotFound);
    }

    [Test]
    public async Task InactiveNewUser_IsRejected()
    {
        var inactive = AddUser(UserRole.Teacher, isActive: false);

        await AssertRejectedAsync(Admin, _petar, inactive, ResponsibleTeacherErrorCodes.UserInactive);
    }

    [TestCase(UserRole.Student)]
    [TestCase(UserRole.Assistant)]
    public async Task NewUserWhoIsNotTeacher_IsRejected(UserRole role)
    {
        await AssertRejectedAsync(Admin, _petar, AddUser(role), ResponsibleTeacherErrorCodes.UserNotTeacher);
    }

    [Test]
    public async Task ReplacingWithSamePerson_IsRejected()
    {
        await AssertRejectedAsync(Admin, _petar, _petar, ResponsibleTeacherErrorCodes.AlreadyResponsible);
    }

    // ---------- Pomoćne metode ----------

    private static CourseOffering NewOffering() =>
        CourseOffering.Create(Guid.NewGuid(), Guid.NewGuid(), Guid.NewGuid()).Value!;

    private ReplaceResponsibleTeacherHandler CreateHandler() =>
        new(_offerings, _assignments, _users, TimeProvider.System);

    // Odbijena zamjena vraća jasnu poruku, a Petar ostaje jedini odgovorni nastavnik.
    private async Task AssertRejectedAsync(
        UserContext requester, Guid currentUserId, Guid newUserId, string expectedCode)
    {
        var result = await ReplaceAsync(requester, currentUserId, newUserId);

        Assert.That(result.IsFailure, Is.True);
        Assert.That(result.Error, Is.EqualTo(ResponsibleTeacherMessages.Explain(expectedCode)));
        Assert.That(await ActiveResponsibleAsync(), Is.EqualTo(new[] { _petar }));
    }

    private Task<Result> ReplaceAsync(UserContext requester, Guid currentUserId, Guid newUserId) =>
        CreateHandler().HandleAsync(
            new ReplaceResponsibleTeacherCommand(requester, _offering.Id, currentUserId, newUserId));

    private async Task<Guid[]> ActiveResponsibleAsync()
    {
        var active = await _assignments.ListActiveByOfferingAsync(_offering.Id);
        return active
            .Where(a => a.Responsibility == Responsibility.ResponsibleTeacher)
            .Select(a => a.UserId)
            .ToArray();
    }

    private Guid AddUser(UserRole role, bool isActive = true)
    {
        var user = new UserInfo(Guid.NewGuid(), "korisnik", "Test", "Korisnik", role, isActive);
        _users.Add(user);
        return user.Id;
    }

    private async Task AddAssignmentAsync(Guid userId, Responsibility responsibility)
    {
        var assignment = new TeachingAssignment(Guid.NewGuid(), _offering.Id, userId, responsibility);
        Assert.That(await _assignments.TryAddAsync(assignment), Is.True);
    }
}
