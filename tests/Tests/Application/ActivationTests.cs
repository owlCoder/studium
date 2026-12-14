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

    [Test]
    public void NewUser_IsNotActivated()
    {
        Assert.That(_user.IsActivated, Is.False);
    }

    [Test]
    public async Task ValidCode_ActivatesAccount()
    {
        var code = await _issue.HandleAsync(DemoUsers.AdminId, _user.Id);

        var activated = await _activate.HandleAsync(code.Code);

        Assert.That(activated.IsActivated, Is.True);
        Assert.That(activated.ActivatedAtUtc, Is.EqualTo(_time.GetUtcNow()));
    }

    [Test]
    public async Task Code_CanBeUsedOnlyOnce()
    {
        var code = await _issue.HandleAsync(DemoUsers.AdminId, _user.Id);
        await _activate.HandleAsync(code.Code);

        Assert.ThrowsAsync<InvalidOperationException>(() => _activate.HandleAsync(code.Code));
    }

    [Test]
    public async Task ExpiredCode_IsRejected_AndAccountStaysInactive()
    {
        var code = await _issue.HandleAsync(DemoUsers.AdminId, _user.Id);
        _time.Advance(TimeSpan.FromHours(25));

        Assert.ThrowsAsync<InvalidOperationException>(() => _activate.HandleAsync(code.Code));
        Assert.That(_user.IsActivated, Is.False);
    }

    [Test]
    public async Task NewCode_ReplacesPreviousOne()
    {
        var first = await _issue.HandleAsync(DemoUsers.AdminId, _user.Id);
        var second = await _issue.HandleAsync(DemoUsers.AdminId, _user.Id);

        Assert.That(second.Code, Is.Not.EqualTo(first.Code));
        Assert.ThrowsAsync<KeyNotFoundException>(() => _activate.HandleAsync(first.Code));
        Assert.That((await _activate.HandleAsync(second.Code)).IsActivated, Is.True);
    }

    [Test]
    public void Student_CannotIssueCode()
    {
        Assert.ThrowsAsync<ActorNotAuthorizedException>(
            () => _issue.HandleAsync(DemoUsers.StudentId, _user.Id));
    }

    [Test]
    public void UnknownActor_IsNotAuthenticated()
    {
        Assert.ThrowsAsync<ActorNotAuthenticatedException>(
            () => _issue.HandleAsync(Guid.NewGuid(), _user.Id));
    }

    [Test]
    public void ActivatedUser_CannotGetNewCode()
    {
        _user.Activate(_time.GetUtcNow());

        Assert.ThrowsAsync<InvalidOperationException>(
            () => _issue.HandleAsync(DemoUsers.AdminId, _user.Id));
    }

    [Test]
    public void UnknownOrBlankCode_IsRejected()
    {
        Assert.ThrowsAsync<KeyNotFoundException>(() => _activate.HandleAsync("nepostojeci-kod"));
        Assert.ThrowsAsync<ArgumentException>(() => _activate.HandleAsync("   "));
    }

    private sealed class FakeTime : TimeProvider
    {
        private DateTimeOffset _now;

        public FakeTime(DateTimeOffset start) => _now = start;

        public override DateTimeOffset GetUtcNow() => _now;

        public void Advance(TimeSpan delta) => _now = _now.Add(delta);
    }
}
