using System.Net;
using System.Text.Json;
using Api.Authentication;
using Application.Access;
using Application.Materials;
using Domain.Materials;
using Infrastructure.Access;
using Infrastructure.Materials;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.AspNetCore.TestHost;
using Microsoft.Extensions.DependencyInjection;
using NUnit.Framework;

namespace Tests.Api;

/// <summary>
/// ST-010, US-09: HTTP ugovor za POST /materials/{materialId}/move-up i /move-down.
/// Nastavnik i student posle pomeranja vide isti redosled, a student i dalje bez nacrta.
/// Provere osoblja (ST-005) i članstva (ST-006) zamenjene su testnim adapterima.
/// </summary>
[TestFixture]
public sealed class ReorderMaterialApiTests
{
    private static readonly Guid TeacherId = Guid.NewGuid();
    private static readonly Guid StudentId = Guid.NewGuid();
    private static readonly Guid OfferingId = Guid.NewGuid();

    private WebApplicationFactory<Program> _factory = null!;
    private HttpClient _client = null!;
    private Material _first = null!;
    private Material _draft = null!;
    private Material _last = null!;

    [SetUp]
    public async Task SetUp()
    {
        _factory = new WebApplicationFactory<Program>().WithWebHostBuilder(builder =>
            builder.ConfigureTestServices(services =>
            {
                services.AddSingleton<IOfferingStaffChecker>(
                    new InMemoryOfferingStaffChecker([(TeacherId, OfferingId)]));
                services.AddSingleton<IMembershipReader>(new InMemoryMembershipReader(
                    [new OfferingMembership(StudentId, OfferingId, MembershipKind.Student, true)]));
            }));
        _client = _factory.CreateClient();

        // Nazivi su obrnuti od redosleda dodavanja, da se vidi da se ne ređa po nazivu.
        _first = await AddAsync("C", published: true);
        _draft = await AddAsync("B", published: false);
        _last = await AddAsync("A", published: true);
    }

    [TearDown]
    public void TearDown()
    {
        _client.Dispose();
        _factory.Dispose();
    }

    private async Task<Material> AddAsync(string name, bool published)
    {
        var material = new Material(Guid.NewGuid(), OfferingId, name, string.Empty);
        if (published)
            material.Publish();

        var materials = _factory.Services.GetRequiredService<IMaterialRepository>();
        Assert.That((await materials.AddAsync(material)).IsSuccess, Is.True);
        return material;
    }

    private Task<HttpResponseMessage> SendAsync(HttpMethod method, string path, Guid userId)
    {
        var request = new HttpRequestMessage(method, path);
        request.Headers.Add(DemoAuthHandler.UserHeader, userId.ToString());
        return _client.SendAsync(request);
    }

    private async Task<string> OrderAsync(Guid userId, string path)
    {
        var response = await SendAsync(HttpMethod.Get, $"/offerings/{OfferingId}/{path}", userId);
        Assert.That(response.StatusCode, Is.EqualTo(HttpStatusCode.OK));
        using var body = JsonDocument.Parse(await response.Content.ReadAsStringAsync());
        return string.Concat(body.RootElement.GetProperty("materials").EnumerateArray()
            .Select(m => m.GetProperty("name").GetString()));
    }

    private Task<string> TeacherOrderAsync() => OrderAsync(TeacherId, "material-folders");

    private Task<string> StudentOrderAsync() => OrderAsync(StudentId, "material-structure");

    [Test]
    public async Task MoveUpThenDown_Staff_Returns204AndChangesStructureOrder()
    {
        var up = await SendAsync(HttpMethod.Post, $"/materials/{_last.Id}/move-up", TeacherId);
        Assert.That(up.StatusCode, Is.EqualTo(HttpStatusCode.NoContent));
        Assert.That(await TeacherOrderAsync(), Is.EqualTo("CAB"));

        var down = await SendAsync(HttpMethod.Post, $"/materials/{_last.Id}/move-down", TeacherId);
        Assert.That(down.StatusCode, Is.EqualTo(HttpStatusCode.NoContent));
        Assert.That(await TeacherOrderAsync(), Is.EqualTo("CBA"));
    }

    [Test]
    public async Task MoveUp_StudentSeesSameOrderWithoutDraft()
    {
        Assert.That(await StudentOrderAsync(), Is.EqualTo("CA"));

        await SendAsync(HttpMethod.Post, $"/materials/{_last.Id}/move-up", TeacherId);
        await SendAsync(HttpMethod.Post, $"/materials/{_last.Id}/move-up", TeacherId);

        Assert.That(await TeacherOrderAsync(), Is.EqualTo("ACB"));
        Assert.That(await StudentOrderAsync(), Is.EqualTo("AC"));
    }

    [TestCase("move-up", "Materijal je već prvi na svom nivou.")]
    [TestCase("move-down", "Materijal je već poslednji na svom nivou.")]
    public async Task Move_AtEdgeOfLevel_Returns409WithReason(string action, string reason)
    {
        var material = action == "move-up" ? _first : _last;

        var response = await SendAsync(HttpMethod.Post, $"/materials/{material.Id}/{action}", TeacherId);

        Assert.That(response.StatusCode, Is.EqualTo(HttpStatusCode.Conflict));
        using var body = JsonDocument.Parse(await response.Content.ReadAsStringAsync());
        Assert.That(body.RootElement.GetProperty("detail").GetString(), Is.EqualTo(reason));
    }

    // Ni student izvođenja, koji materijale vidi, ne sme da im menja redosled.
    [Test]
    public async Task MoveUp_Student_Returns403AndChangesNothing()
    {
        var response = await SendAsync(HttpMethod.Post, $"/materials/{_draft.Id}/move-up", StudentId);

        Assert.That(response.StatusCode, Is.EqualTo(HttpStatusCode.Forbidden));
        Assert.That(await TeacherOrderAsync(), Is.EqualTo("CBA"));
    }

    [Test]
    public async Task MoveUp_UnknownMaterial_Returns404()
    {
        var response = await SendAsync(HttpMethod.Post, $"/materials/{Guid.NewGuid()}/move-up", TeacherId);

        Assert.That(response.StatusCode, Is.EqualTo(HttpStatusCode.NotFound));
    }

    [Test]
    public async Task MoveUp_WithoutUser_Returns401()
    {
        var response = await _client.SendAsync(
            new HttpRequestMessage(HttpMethod.Post, $"/materials/{_last.Id}/move-up"));

        Assert.That(response.StatusCode, Is.EqualTo(HttpStatusCode.Unauthorized));
        Assert.That(await TeacherOrderAsync(), Is.EqualTo("CBA"));
    }
}
