using System.Net;
using System.Net.Http.Json;
using Application.Users;
using Domain.Users;
using Infrastructure.Users;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.Extensions.DependencyInjection;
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
    public async Task NewUser_IsNotActivated()
    {
        Assert.That(_user.IsActivated, Is.False);
        await Task.CompletedTask;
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
    public async Task ActivatedUser_CannotGetNewCode()
    {
        _user.Activate(_time.GetUtcNow());

        Assert.ThrowsAsync<InvalidOperationException>(
            () => _issue.HandleAsync(DemoUsers.AdminId, _user.Id));
        await Task.CompletedTask;
    }

    [Test]
    public void UnknownOrBlankCode_IsRejected()
    {
        Assert.ThrowsAsync<KeyNotFoundException>(() => _activate.HandleAsync("nepostojeci-kod"));
        Assert.ThrowsAsync<ArgumentException>(() => _activate.HandleAsync("   "));
    }

    [Test]
    public async Task Http_AdminIssuesCode_UserActivates_CodeCannotBeReused()
    {
        await using var factory = new WebApplicationFactory<Program>();
        using var client = factory.CreateClient();

        var repo = factory.Services.GetRequiredService<IUserRepository>();
        var user = new User(Guid.NewGuid(), "Mila", "Milić", "mila.http", UserRole.Student);
        await repo.AddAsync(user);
        var url = $"/users/{user.Id}/activation-code";

        Assert.That((await client.PostAsync(url, null)).StatusCode, Is.EqualTo(HttpStatusCode.Unauthorized));

        using var asStudent = new HttpRequestMessage(HttpMethod.Post, url);
        asStudent.Headers.Add("X-Demo-UserId", DemoUsers.StudentId.ToString());
        Assert.That((await client.SendAsync(asStudent)).StatusCode, Is.EqualTo(HttpStatusCode.Forbidden));

        using var asAdmin = new HttpRequestMessage(HttpMethod.Post, url);
        asAdmin.Headers.Add("X-Demo-UserId", DemoUsers.AdminId.ToString());
        var issued = await client.SendAsync(asAdmin);
        Assert.That(issued.StatusCode, Is.EqualTo(HttpStatusCode.Created));
        var body = await issued.Content.ReadFromJsonAsync<IssuedDto>();

        var ok = await client.PostAsJsonAsync("/users/activate", new { code = body!.Code });
        Assert.That(ok.StatusCode, Is.EqualTo(HttpStatusCode.OK));

        var again = await client.PostAsJsonAsync("/users/activate", new { code = body.Code });
        Assert.That(again.StatusCode, Is.EqualTo(HttpStatusCode.Conflict));
    }

    private sealed record IssuedDto(string Code);

    private sealed class FakeTime : TimeProvider
    {
        private DateTimeOffset _now;
        public FakeTime(DateTimeOffset start) => _now = start;
        public override DateTimeOffset GetUtcNow() => _now;
        public void Advance(TimeSpan delta) => _now = _now.Add(delta);
    }
}
