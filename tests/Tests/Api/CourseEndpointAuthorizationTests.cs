using System.Net;
using System.Net.Http.Headers;
using Api;
using Api.Access;
using Application.Access;
using Domain.Users;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using NUnit.Framework;

namespace Tests.Api;

[TestFixture]
public sealed class CourseEndpointAuthorizationTests
{
    private WebApplicationFactory<Program> _baseFactory = null!;

    [OneTimeSetUp]
    public void SetUpFactory()
    {
        _baseFactory = new WebApplicationFactory<Program>();
    }

    [OneTimeTearDown]
    public void TearDownFactory()
    {
        _baseFactory.Dispose();
    }

    private sealed class HeaderTokenIdentityResolver : IRequestIdentityResolver
    {
        private readonly IReadOnlyDictionary<string, Guid> _tokens;

        public HeaderTokenIdentityResolver(IReadOnlyDictionary<string, Guid> tokens)
            => _tokens = tokens;

        public Task<Guid?> ResolveUserIdAsync(
            HttpContext httpContext,
            CancellationToken cancellationToken = default)
        {
            string? token = BearerToken.Read(httpContext.Request);
            if (token is not null && _tokens.TryGetValue(token, out var userId))
                return Task.FromResult<Guid?>(userId);

            return Task.FromResult<Guid?>(null);
        }
    }

    private sealed class StubAccountReader : IAccountReader
    {
        private readonly IReadOnlyDictionary<Guid, AccountInfo> _accounts;

        public StubAccountReader(IEnumerable<AccountInfo> accounts)
            => _accounts = accounts.ToDictionary(a => a.Id);

        public Task<AccountInfo?> FindByIdAsync(Guid id, CancellationToken cancellationToken = default)
            => Task.FromResult(_accounts.GetValueOrDefault(id));
    }

    private HttpClient CreateClientWithUsers(
        Dictionary<string, Guid> tokens,
        params AccountInfo[] accounts)
    {
        return _baseFactory.WithWebHostBuilder(builder =>
        {
            builder.ConfigureServices(services =>
            {
                services.RemoveAll<IRequestIdentityResolver>();
                services.RemoveAll<IAccountReader>();
                services.AddScoped<IRequestIdentityResolver>(_ => new HeaderTokenIdentityResolver(tokens));
                services.AddSingleton<IAccountReader>(_ => new StubAccountReader(accounts));
            });
        }).CreateClient();
    }

    [Test]
    public async Task ProtectedCourseEndpoints_Return401_WithoutToken()
    {
        using var client = _baseFactory.CreateClient();

        var listResponse = await client.GetAsync("/courses");
        var getResponse = await client.GetAsync($"/courses/{Guid.NewGuid()}");
        var activateResponse = await client.PostAsync($"/courses/{Guid.NewGuid()}/activate", null);

        Assert.Multiple(() =>
        {
            Assert.That(listResponse.StatusCode, Is.EqualTo(HttpStatusCode.Unauthorized));
            Assert.That(getResponse.StatusCode, Is.EqualTo(HttpStatusCode.Unauthorized));
            Assert.That(activateResponse.StatusCode, Is.EqualTo(HttpStatusCode.Unauthorized));
        });
    }

    [Test]
    public async Task DeactivatedUser_Gets401_OnProtectedCourseEndpoints()
    {
        var userId = Guid.NewGuid();
        using var client = CreateClientWithUsers(
            new Dictionary<string, Guid> { ["deactivated-token"] = userId },
            new AccountInfo(userId, UserRole.Administrator, IsActive: false, IsActivated: true));

        client.DefaultRequestHeaders.Authorization =
            new AuthenticationHeaderValue("Bearer", "deactivated-token");

        var listResponse = await client.GetAsync("/courses");
        var activateResponse = await client.PostAsync($"/courses/{Guid.NewGuid()}/activate", null);

        Assert.Multiple(() =>
        {
            Assert.That(listResponse.StatusCode, Is.EqualTo(HttpStatusCode.Unauthorized));
            Assert.That(activateResponse.StatusCode, Is.EqualTo(HttpStatusCode.Unauthorized));
        });
    }

    [Test]
    public async Task NonAdmin_Gets403_OnAllST003Endpoints()
    {
        var nonAdminRole = Enum.GetValues<UserRole>().First(r => r != UserRole.Administrator);
        var userId = Guid.NewGuid();
        using var client = CreateClientWithUsers(
            new Dictionary<string, Guid> { ["user-token"] = userId },
            new AccountInfo(userId, nonAdminRole, IsActive: true, IsActivated: true));

        client.DefaultRequestHeaders.Authorization =
            new AuthenticationHeaderValue("Bearer", "user-token");

        var listResponse = await client.GetAsync("/courses");
        var getResponse = await client.GetAsync($"/courses/{Guid.NewGuid()}");
        var activateResponse = await client.PostAsync($"/courses/{Guid.NewGuid()}/activate", null);

        Assert.Multiple(() =>
        {
            Assert.That(listResponse.StatusCode, Is.EqualTo(HttpStatusCode.Forbidden));
            Assert.That(getResponse.StatusCode, Is.EqualTo(HttpStatusCode.Forbidden));
            Assert.That(activateResponse.StatusCode, Is.EqualTo(HttpStatusCode.Forbidden));
        });
    }

    [Test]
    public async Task Admin_PassesAuthorization_OnAllST003Endpoints()
    {
        var adminId = Guid.NewGuid();
        using var client = CreateClientWithUsers(
            new Dictionary<string, Guid> { ["admin-token"] = adminId },
            new AccountInfo(adminId, UserRole.Administrator, IsActive: true, IsActivated: true));

        client.DefaultRequestHeaders.Authorization =
            new AuthenticationHeaderValue("Bearer", "admin-token");

        var listResponse = await client.GetAsync("/courses");
        var getResponse = await client.GetAsync($"/courses/{Guid.NewGuid()}");
        var activateResponse = await client.PostAsync($"/courses/{Guid.NewGuid()}/activate", null);

        Assert.Multiple(() =>
        {
            Assert.That(listResponse.StatusCode, Is.EqualTo(HttpStatusCode.OK));
            Assert.That(getResponse.StatusCode, Is.EqualTo(HttpStatusCode.NotFound));
            Assert.That(activateResponse.StatusCode, Is.EqualTo(HttpStatusCode.NotFound));
        });
    }
}
