using Application.Access;
using Application.Staff;
using Domain.Academic;
using Domain.Staff;
using Infrastructure.Academic;
using Infrastructure.Staff;
using NUnit.Framework;

namespace Tests.Staff;

/// <summary>ST-005: administrator dodjeljuje odgovornog nastavnika izvođenju.</summary>
[TestFixture]
public sealed class AssignResponsibleTeacherTests
{
    private static readonly UserContext Admin = new(Guid.NewGuid(), UserRole.Administrator);

    private InMemoryCourseOfferingRepository _offerings = null!;
    private InMemoryTeachingAssignmentRepository _assignments = null!;
    private InMemoryUserDirectory _users = null!;
    private AssignResponsibleTeacherHandler _handler = null!;

    [SetUp]
    public void SetUp()
    {
        _offerings = new InMemoryCourseOfferingRepository();
        _assignments = new InMemoryTeachingAssignmentRepository();
        _users = new InMemoryUserDirectory();
        _handler = new AssignResponsibleTeacherHandler(_offerings, _assignments, _users);
    }

    // ---------- Pozitivni ----------

    [TestCase(OfferingState.InPreparation)]
    [TestCase(OfferingState.Active)]
    public async Task Administrator_AssignsTeacher_TeacherIsResponsible(OfferingState state)
    {
        var offeringId = await AddOfferingAsync(state);
        var petar = AddUser(UserRole.Teacher);

        var result = await _handler.HandleAsync(new AssignResponsibleTeacherCommand(Admin, offeringId, petar));

        Assert.That(result.IsSuccess, Is.True, result.Error);
        var active = await _assignments.ListActiveByOfferingAsync(offeringId);
        Assert.That(active, Has.Count.EqualTo(1));
        Assert.That(active[0].UserId, Is.EqualTo(petar));
        Assert.That(active[0].Responsibility, Is.EqualTo(Responsibility.ResponsibleTeacher));
    }

    // ---------- Negativni ----------


    [TestCase(UserRole.Teacher)]
    [TestCase(UserRole.Assistant)]
    [TestCase(UserRole.Student)]
    public async Task NonAdministrator_IsRejected(UserRole role)
    {
        var offeringId = await AddOfferingAsync(OfferingState.Active);
        var petar = AddUser(UserRole.Teacher);
        var requester = new UserContext(Guid.NewGuid(), role);

        await AssertRejectedAsync(requester, offeringId, petar, ResponsibleTeacherErrorCodes.NotAdministrator);
    }

    [Test]
    public async Task RequesterWithoutIdentity_IsRejected()
    {
        var offeringId = await AddOfferingAsync(OfferingState.Active);
        var petar = AddUser(UserRole.Teacher);
        var requester = new UserContext(Guid.Empty, UserRole.Administrator);

        await AssertRejectedAsync(requester, offeringId, petar, ResponsibleTeacherErrorCodes.NotAdministrator);
    }

    [Test]
    public async Task UnknownOffering_IsRejected()
    {
        var petar = AddUser(UserRole.Teacher);

        await AssertRejectedAsync(Admin, Guid.NewGuid(), petar, ResponsibleTeacherErrorCodes.OfferingNotFound);
    }

    [Test]
    public async Task CompletedOffering_IsRejected()
    {
        var offeringId = await AddOfferingAsync(OfferingState.Completed);
        var petar = AddUser(UserRole.Teacher);

        await AssertRejectedAsync(Admin, offeringId, petar, ResponsibleTeacherErrorCodes.OfferingClosed);
    }

    [Test]
    public async Task UnknownUser_IsRejected()
    {
        var offeringId = await AddOfferingAsync(OfferingState.Active);

        await AssertRejectedAsync(Admin, offeringId, Guid.NewGuid(), ResponsibleTeacherErrorCodes.UserNotFound);
    }

    [Test]
    public async Task InactiveUser_IsRejected()
    {
        var offeringId = await AddOfferingAsync(OfferingState.Active);
        var petar = AddUser(UserRole.Teacher, isActive: false);

        await AssertRejectedAsync(Admin, offeringId, petar, ResponsibleTeacherErrorCodes.UserInactive);
    }

    [TestCase(UserRole.Student)]
    [TestCase(UserRole.Assistant)]
    [TestCase(UserRole.Administrator)]
    public async Task UserWhoIsNotTeacher_IsRejected(UserRole role)
    {
        var offeringId = await AddOfferingAsync(OfferingState.Active);
        var user = AddUser(role);

        await AssertRejectedAsync(Admin, offeringId, user, ResponsibleTeacherErrorCodes.UserNotTeacher);
    }

    [Test]
    public async Task SameTeacherTwice_SecondIsRejected()
    {
        var offeringId = await AddOfferingAsync(OfferingState.Active);
        var petar = AddUser(UserRole.Teacher);
        var command = new AssignResponsibleTeacherCommand(Admin, offeringId, petar);

        var first = await _handler.HandleAsync(command);
        var second = await _handler.HandleAsync(command);

        Assert.That(first.IsSuccess, Is.True, first.Error);
        Assert.That(second.Error,
            Is.EqualTo(ResponsibleTeacherMessages.Explain(ResponsibleTeacherErrorCodes.AlreadyAssigned)));
        Assert.That(await _assignments.ListActiveByOfferingAsync(offeringId), Has.Count.EqualTo(1));
    }

    // Odbijena dodjela vraća jasnu poruku i ne upisuje ništa.
    private async Task AssertRejectedAsync(UserContext requester, Guid offeringId, Guid userId, string expectedCode)
    {
        var result = await _handler.HandleAsync(new AssignResponsibleTeacherCommand(requester, offeringId, userId));

        Assert.That(result.IsFailure, Is.True);
        Assert.That(result.Error, Is.EqualTo(ResponsibleTeacherMessages.Explain(expectedCode)));
        Assert.That(await _assignments.ListActiveByOfferingAsync(offeringId), Is.Empty);
    }

    // ---------- Pomoćne metode ----------

    private Guid AddUser(UserRole role, bool isActive = true)
    {
        var user = new UserInfo(Guid.NewGuid(), "korisnik", "Test", "Korisnik", role, isActive);
        _users.Add(user);
        return user.Id;
    }

    private async Task<Guid> AddOfferingAsync(OfferingState state)
    {
        var offering = CourseOffering.Create(Guid.NewGuid(), Guid.NewGuid(), Guid.NewGuid()).Value!;

        if (state != OfferingState.InPreparation)
            offering.ChangeState(OfferingState.Active);
        if (state == OfferingState.Completed)
            offering.ChangeState(OfferingState.Completed);

        Assert.That(offering.State, Is.EqualTo(state));
        Assert.That(await _offerings.TryAddAsync(offering), Is.True);
        return offering.Id;
    }
}
