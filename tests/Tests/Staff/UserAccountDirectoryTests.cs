using Application.Access;
using Application.Staff;
using Application.Users;
using Domain.Academic;
using Domain.Common;
using Domain.Staff;
using Domain.Users;
using Infrastructure.Academic;
using Infrastructure.Staff;
using Infrastructure.Users;
using NUnit.Framework;
using AccessRole = Application.Access.UserRole;
using AccountRole = Domain.Users.UserRole;

namespace Tests.Staff;

/// <summary>
/// ST-005: osoblje se bira iz stvarnih korisničkih naloga (ST-001) preko <see cref="UserAccountDirectory"/>.
/// Podaci su sintetički.
/// </summary>
[TestFixture]
public sealed class UserAccountDirectoryTests
{
    private static readonly UserContext Admin = new(Guid.NewGuid(), AccessRole.Administrator);

    private InMemoryUserRepository _accounts = new();
    private UserAccountDirectory _directory = new(new InMemoryUserRepository());
    private InMemoryCourseOfferingRepository _offerings = new();
    private InMemoryTeachingAssignmentRepository _assignments = new();

    [SetUp]
    public void SetUp()
    {
        _accounts = new InMemoryUserRepository();
        _directory = new UserAccountDirectory(_accounts);
        _offerings = new InMemoryCourseOfferingRepository();
        _assignments = new InMemoryTeachingAssignmentRepository();
    }

    // ---------- Prevođenje naloga ----------

    [TestCase(AccountRole.Administrator, AccessRole.Administrator)]
    [TestCase(AccountRole.Nastavnik, AccessRole.Teacher)]
    [TestCase(AccountRole.Asistent, AccessRole.Assistant)]
    [TestCase(AccountRole.Student, AccessRole.Student)]
    public async Task ExistingAccount_IsTranslatedWithRole(AccountRole accountRole, AccessRole expectedRole)
    {
        var account = await AddAccountAsync("petar", accountRole);

        var found = await _directory.ListByIdAsync(account.Id);

        Assert.That(found, Has.Count.EqualTo(1));
        Assert.That(found[0].Id, Is.EqualTo(account.Id));
        Assert.That(found[0].Username, Is.EqualTo("petar"));
        Assert.That(found[0].FirstName, Is.EqualTo("Test"));
        Assert.That(found[0].Role, Is.EqualTo(expectedRole));
        Assert.That(found[0].IsActive, Is.True);
    }

    [Test]
    public async Task DeactivatedAccount_IsNotActive()
    {
        var account = await AddAccountAsync("petar", AccountRole.Nastavnik, deactivated: true);

        var found = await _directory.ListByIdAsync(account.Id);

        Assert.That(found, Has.Count.EqualTo(1));
        Assert.That(found[0].IsActive, Is.False);
    }

    [Test]
    public async Task UnknownAccount_GivesEmptyList()
    {
        var found = await _directory.ListByIdAsync(Guid.NewGuid());

        Assert.That(found, Is.Empty);
    }

    // ---------- Dodela odgovornog nastavnika iz naloga ----------

    [Test]
    public async Task TeacherAccount_CanBeAssignedAsResponsible()
    {
        var offeringId = await AddActiveOfferingAsync();
        var teacher = await AddAccountAsync("petar", AccountRole.Nastavnik);

        var result = await Assign(offeringId, teacher.Id);

        Assert.That(result.IsSuccess, Is.True, result.Error);
        var active = await _assignments.ListActiveByOfferingAsync(offeringId);
        Assert.That(active, Has.Count.EqualTo(1));
        Assert.That(active[0].UserId, Is.EqualTo(teacher.Id));
    }

    [Test]
    public async Task DeactivatedTeacherAccount_IsRejected()
    {
        var offeringId = await AddActiveOfferingAsync();
        var teacher = await AddAccountAsync("petar", AccountRole.Nastavnik, deactivated: true);

        var result = await Assign(offeringId, teacher.Id);

        await AssertRejectedAsync(result, ResponsibleTeacherErrorCodes.UserInactive, offeringId);
    }

    [TestCase(AccountRole.Asistent)]
    [TestCase(AccountRole.Student)]
    [TestCase(AccountRole.Administrator)]
    public async Task AccountWhichIsNotTeacher_IsRejected(AccountRole role)
    {
        var offeringId = await AddActiveOfferingAsync();
        var account = await AddAccountAsync("ana", role);

        var result = await Assign(offeringId, account.Id);

        await AssertRejectedAsync(result, ResponsibleTeacherErrorCodes.UserNotTeacher, offeringId);
    }

    [Test]
    public async Task UnknownAccount_IsRejected()
    {
        var offeringId = await AddActiveOfferingAsync();

        var result = await Assign(offeringId, Guid.NewGuid());

        await AssertRejectedAsync(result, ResponsibleTeacherErrorCodes.UserNotFound, offeringId);
    }

    // ---------- Pomoćne metode ----------

    private async Task<User> AddAccountAsync(string username, AccountRole role, bool deactivated = false)
    {
        var account = User.Create(Guid.NewGuid(), "Test", "Korisnik", username, role).Value!;
        if (deactivated)
        {
            Assert.That(account.TryDeactivate().IsSuccess, Is.True);
        }

        Assert.That((await _accounts.AddAsync(account)).IsSuccess, Is.True);
        return account;
    }

    private Task<Result> Assign(Guid offeringId, Guid userId) =>
        new AssignResponsibleTeacherHandler(_offerings, _assignments, _directory)
            .HandleAsync(new AssignResponsibleTeacherCommand(Admin, offeringId, userId));

    // Odbijena dodela vraća jasnu poruku i ništa ne upisuje.
    private async Task AssertRejectedAsync(Result result, string expectedCode, Guid offeringId)
    {
        Assert.That(result.IsFailure, Is.True);
        Assert.That(result.Error, Is.EqualTo(ResponsibleTeacherMessages.Explain(expectedCode)));
        Assert.That(await _assignments.ListActiveByOfferingAsync(offeringId), Is.Empty);
    }

    private async Task<Guid> AddActiveOfferingAsync()
    {
        var offering = CourseOffering.Create(Guid.NewGuid(), Guid.NewGuid(), Guid.NewGuid()).Value!;
        Assert.That(offering.ChangeState(OfferingState.Active).IsSuccess, Is.True);
        Assert.That(await _offerings.TryAddAsync(offering), Is.True);
        return offering.Id;
    }
}
