using Application.Users;
using Domain.Users;
using Infrastructure.Users;
using NUnit.Framework;

namespace Tests.Application;

[TestFixture]
public sealed class ActivationTests
{
    private FakeTime _time = null!;
    private InMemoryUserRepository _users = null!;
    private InMemoryActivationCodeRepository _codes = null!;
    private IssueActivationCodeHandler _issue = null!;
    private ActivateWithCodeHandler _activate = null!;
    private User _user = null!;

    [SetUp]
    public async Task SetUp()
    {
        _time = new FakeTime(new DateTimeOffset(2026, 12, 5, 12, 0, 0, TimeSpan.Zero));
        _users = new InMemoryUserRepository(DemoUsers.Seed());
        _codes = new InMemoryActivationCodeRepository();
        _user = new User(Guid.NewGuid(), "Ana", "Anić", "ana.anic", UserRole.Student);
        await _users.AddAsync(_user);

        _issue = new IssueActivationCodeHandler(new AdministratorGuard(_users), _users, _codes, _time);
        _activate = new ActivateWithCodeHandler(_users, _codes, _time);
    }

    private async Task<string> IssueCodeAsync()
    {
        var issued = await _issue.HandleAsync(DemoUsers.AdminId, _user.Id);
        Assert.That(issued.IsSuccess, Is.True);
        return issued.Value!.Code;
    }

    [Test]
    public void NewUser_IsNotActivated()
    {
        Assert.That(_user.IsActivated, Is.False);
    }

    [Test]
    public async Task ValidCode_ActivatesAccount()
    {
        var code = await IssueCodeAsync();

        var result = await _activate.HandleAsync(code);

        Assert.That(result.IsSuccess, Is.True);
        Assert.That(result.Value!.IsActivated, Is.True);
        Assert.That(result.Value.ActivatedAtUtc, Is.EqualTo(_time.GetUtcNow()));
    }

    [Test]
    public async Task Code_CanBeUsedOnlyOnce()
    {
        var code = await IssueCodeAsync();
        await _activate.HandleAsync(code);

        var second = await _activate.HandleAsync(code);

        Assert.That(second.IsSuccess, Is.False);
        Assert.That(second.Error!.Code, Is.EqualTo(ActivationErrorCodes.AlreadyActivated));
    }

    [Test]
    public async Task ExpiredCode_IsRejected_AndAccountStaysInactive()
    {
        var code = await IssueCodeAsync();
        _time.Advance(TimeSpan.FromHours(25));

        var result = await _activate.HandleAsync(code);

        Assert.That(result.Error!.Code, Is.EqualTo(ActivationErrorCodes.CodeExpired));
        Assert.That(_user.IsActivated, Is.False);
    }

    [Test]
    public async Task NewCode_ReplacesPreviousOne()
    {
        var first = await IssueCodeAsync();
        var second = await IssueCodeAsync();

        Assert.That(second, Is.Not.EqualTo(first));
        Assert.That((await _activate.HandleAsync(first)).Error!.Code, Is.EqualTo(ActivationErrorCodes.CodeNotFound));
        Assert.That((await _activate.HandleAsync(second)).IsSuccess, Is.True);
    }

    [Test]
    public async Task Student_CannotIssueCode()
    {
        var result = await _issue.HandleAsync(DemoUsers.StudentId, _user.Id);

        Assert.That(result.Error!.Code, Is.EqualTo(ActivationErrorCodes.NotAuthorized));
    }

    [Test]
    public async Task UnknownActor_IsNotAuthenticated()
    {
        var result = await _issue.HandleAsync(Guid.NewGuid(), _user.Id);

        Assert.That(result.Error!.Code, Is.EqualTo(ActivationErrorCodes.NotAuthenticated));
    }

    [Test]
    public async Task ActivatedUser_CannotGetNewCode()
    {
        _user.Activate(_time.GetUtcNow());

        var result = await _issue.HandleAsync(DemoUsers.AdminId, _user.Id);

        Assert.That(result.Error!.Code, Is.EqualTo(ActivationErrorCodes.AlreadyActivated));
    }

    [Test]
    public async Task UnknownOrBlankCode_IsRejected()
    {
        Assert.That((await _activate.HandleAsync("nepostojeci-kod")).Error!.Code,
            Is.EqualTo(ActivationErrorCodes.CodeNotFound));
        Assert.That((await _activate.HandleAsync("   ")).Error!.Code,
            Is.EqualTo(ActivationErrorCodes.CodeRequired));
    }

    private sealed class FakeTime : TimeProvider
    {
        private DateTimeOffset _now;

        public FakeTime(DateTimeOffset start) => _now = start;

        public override DateTimeOffset GetUtcNow() => _now;

        public void Advance(TimeSpan delta) => _now = _now.Add(delta);
    }
}
