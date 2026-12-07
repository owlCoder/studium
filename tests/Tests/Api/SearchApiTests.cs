using System.Net;
using System.Text.Json;
using Api.Authentication;
using Application.Interfaces;
using Infrastructure.Demo;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.Extensions.DependencyInjection;
using NUnit.Framework;

namespace Tests.Api;

/// <summary>
/// US-16: GET /api/search sužava pretragu po predmetu i vrsti i poštuje prava pristupa
/// (primer iz specifikacije: nastavnik vidi nacrt "kolokvijuma", student ne).
/// </summary>
[TestFixture]
public sealed class SearchApiTests
{
    private static readonly Guid TerminatedStudentId = Guid.Parse("aaaaaaaa-0000-0000-0000-000000000003");
    private static readonly Guid DemoEnrollmentId = Guid.Parse("eeeeeeee-0000-0000-0000-000000000001");

    private WebApplicationFactory<Program> _factory = null!;
    private HttpClient _client = null!;

    [SetUp]
    public void SetUp()
    {
        _factory = new WebApplicationFactory<Program>();
        _client = _factory.CreateClient();
    }

    [TearDown]
    public void TearDown()
    {
        _client.Dispose();
        _factory.Dispose();
    }

    private void LoginAs(Guid userId) =>
        _client.DefaultRequestHeaders.Add(DemoAuthHandler.UserHeader, userId.ToString());

    private async Task<(HttpStatusCode Status, JsonElement Body)> GetAsync(string url)
    {
        var response = await _client.GetAsync(url);
        var text = await response.Content.ReadAsStringAsync();
        var body = string.IsNullOrWhiteSpace(text) ? default : JsonDocument.Parse(text).RootElement.Clone();
        return (response.StatusCode, body);
    }

    private static List<string> Titles(JsonElement body) =>
        body.GetProperty("items").EnumerateArray().Select(i => i.GetProperty("title").GetString() ?? "").ToList();

    [Test]
    public async Task WithoutUser_IsUnauthorized()
    {
        var response = await _client.GetAsync("/api/search?q=kolokvijum");

        Assert.That(response.StatusCode, Is.EqualTo(HttpStatusCode.Unauthorized));
    }

    [Test]
    public async Task Teacher_SeesOwnDraft_StudentDoesNot()
    {
        LoginAs(DemoData.ErsTeacherId);
        var (_, teacher) = await GetAsync("/api/search?q=kolokvijum");
        _client.DefaultRequestHeaders.Remove(DemoAuthHandler.UserHeader);
        LoginAs(DemoData.DemoStudentId);
        var (_, student) = await GetAsync("/api/search?q=kolokvijum");

        Assert.Multiple(() =>
        {
            Assert.That(Titles(teacher), Does.Contain("Rezultati kolokvijuma"));
            Assert.That(Titles(student), Does.Contain("Raspored kolokvijuma"));
            Assert.That(Titles(student), Does.Not.Contain("Rezultati kolokvijuma"));
            Assert.That(student.GetProperty("totalCount").GetInt32(), Is.EqualTo(Titles(student).Count));
            Assert.That(student.GetProperty("totalCount").GetInt32(), Is.LessThan(teacher.GetProperty("totalCount").GetInt32()));
        });
    }

    [Test]
    public async Task Types_ReturnOnlySelectedKinds()
    {
        LoginAs(DemoData.ErsTeacherId);

        var (status, body) = await GetAsync("/api/search?q=kolokvijum&types=Assignment,Material");
        var kinds = body.GetProperty("items").EnumerateArray().Select(i => i.GetProperty("type").GetString()).Distinct();

        Assert.Multiple(() =>
        {
            Assert.That(status, Is.EqualTo(HttpStatusCode.OK));
            Assert.That(kinds, Is.SubsetOf(new[] { "Assignment", "Material" }));
            Assert.That(Titles(body), Does.Contain("Kolokvijum - zadaci za vežbu"));
        });
    }

    [Test]
    public async Task Offering_ReturnsOnlyThatOffering()
    {
        LoginAs(DemoData.DemoStudentId);

        var (_, all) = await GetAsync("/api/search?q=a");
        var (_, oib) = await GetAsync($"/api/search?q=a&offeringId={DemoData.OibId}");

        Assert.Multiple(() =>
        {
            Assert.That(Titles(oib), Does.Contain("Nadoknada predavanja"));
            Assert.That(Titles(oib), Does.Not.Contain("Raspored kolokvijuma"));
            Assert.That(Titles(all), Does.Contain("Raspored kolokvijuma"));
        });
    }

    [Test]
    public async Task EmptyQuery_ReturnsReason()
    {
        LoginAs(DemoData.DemoStudentId);

        var (status, body) = await GetAsync("/api/search?q=%20");

        Assert.Multiple(() =>
        {
            Assert.That(status, Is.EqualTo(HttpStatusCode.BadRequest));
            Assert.That(body.GetProperty("message").GetString(), Is.EqualTo("Upit za pretragu ne sme biti prazan."));
        });
    }

    [Test]
    public async Task UnknownType_ReturnsReason()
    {
        LoginAs(DemoData.DemoStudentId);

        var (status, body) = await GetAsync("/api/search?q=kolokvijum&types=Forum");

        Assert.Multiple(() =>
        {
            Assert.That(status, Is.EqualTo(HttpStatusCode.BadRequest));
            Assert.That(body.GetProperty("message").GetString(), Is.EqualTo("Nepoznata vrsta sadržaja."));
        });
    }

    [Test]
    public async Task StudentWithTerminatedEnrollment_FindsNothing()
    {
        LoginAs(TerminatedStudentId);

        var (status, body) = await GetAsync("/api/search?q=kolokvijum");

        Assert.Multiple(() =>
        {
            Assert.That(status, Is.EqualTo(HttpStatusCode.OK));
            Assert.That(body.GetProperty("totalCount").GetInt32(), Is.EqualTo(0));
        });
    }

    [Test]
    public async Task TerminatingEnrollment_RemovesResultsAtOnce()
    {
        LoginAs(DemoData.DemoStudentId);
        var (_, before) = await GetAsync($"/api/search?q=kolokvijum&offeringId={DemoData.ErsId}");

        var enrollments = _factory.Services.GetRequiredService<IEnrollmentRepository>();
        (await enrollments.GetByIdAsync(DemoEnrollmentId))!.Terminate();
        var (_, after) = await GetAsync($"/api/search?q=kolokvijum&offeringId={DemoData.ErsId}");

        Assert.Multiple(() =>
        {
            Assert.That(before.GetProperty("totalCount").GetInt32(), Is.GreaterThan(0));
            Assert.That(after.GetProperty("totalCount").GetInt32(), Is.EqualTo(0));
        });
    }

    [Test]
    public async Task Search_DoesNotChangeData()
    {
        LoginAs(DemoData.ErsTeacherId);

        var (_, first) = await GetAsync("/api/search?q=kolokvijum");
        var (_, second) = await GetAsync("/api/search?q=kolokvijum");

        Assert.That(Titles(second), Is.EqualTo(Titles(first)));
    }
}
