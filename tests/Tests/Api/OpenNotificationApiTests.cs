using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using Api.Authentication;
using Application.Access;
using Application.Interfaces;
using Application.Notifications;
using Domain.Notifications;
using Infrastructure.Demo;
using Infrastructure.Notifications;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.Extensions.DependencyInjection;
using NUnit.Framework;

namespace Tests.Api;

/// <summary>
/// US-07 i US-08: POST /api/notifications/{id}/open vraća vezu ka izvoru ili jasan razlog
/// zašto izvor nije dostupan, bez otkrivanja sadržaja izvora.
/// </summary>
[TestFixture]
public sealed class OpenNotificationApiTests
{
    private static readonly Guid DemoEnrollmentId = Guid.Parse("eeeeeeee-0000-0000-0000-000000000001");

    private WebApplicationFactory<Program> _factory = null!;
    private HttpClient _client = null!;
    private JsonNotificationRepository _store = null!;
    private string _file = string.Empty;
    private InMemorySourceStateReader _sources = null!;

    [SetUp]
    public void SetUp()
    {
        _file = Path.Combine(Path.GetTempPath(), $"obavestenja-{Guid.NewGuid():N}.json");
        _factory = new WebApplicationFactory<Program>().WithWebHostBuilder(builder =>
            builder.UseSetting("Notifications:JsonFilePath", _file));
        _client = _factory.CreateClient();
        _store = _factory.Services.GetRequiredService<JsonNotificationRepository>();
        _sources = _factory.Services.GetRequiredService<InMemorySourceStateReader>();
    }

    [TearDown]
    public void TearDown()
    {
        _client.Dispose();
        _factory.Dispose();
        File.Delete(_file);
    }

    private void LoginAs(Guid userId) =>
        _client.DefaultRequestHeaders.Add(DemoAuthHandler.UserHeader, userId.ToString());

    /// <summary>
    /// Obaveštenje za demo studenta o materijalu na ERS-u, u zadatom stanju.
    /// Bez stanja izvor ne postoji.
    /// </summary>
    private async Task<(Notification Notification, SourceReference Source)> AddForStudent(ContentState? state)
    {
        var source = new SourceReference(SourceType.Material, Guid.NewGuid());
        if (state is { } known)
            _sources.Set(source, new SourceState(DemoData.ErsId, known));

        var notification = Notification.Create(
            Guid.NewGuid(),
            DemoData.DemoStudentId,
            NotificationEventType.ContentPublished,
            source,
            "Objavljen je novi materijal",
            $"content-published:{source.Id}",
            new DateTimeOffset(2026, 12, 1, 11, 0, 0, TimeSpan.Zero)).Value!;
        await _store.AddAsync(notification);
        return (notification, source);
    }

    private async Task<(HttpStatusCode Status, JsonElement Body)> OpenAsync(Guid id)
    {
        var response = await _client.PostAsync($"/api/notifications/{id}/open", null);
        var body = await response.Content.ReadFromJsonAsync<JsonElement>();
        return (response.StatusCode, body);
    }

    [Test]
    public async Task WithoutUser_IsUnauthorized()
    {
        var (notification, _) = await AddForStudent(ContentState.Published);

        var response = await _client.PostAsync($"/api/notifications/{notification.Id}/open", null);

        Assert.That(response.StatusCode, Is.EqualTo(HttpStatusCode.Unauthorized));
    }

    [Test]
    public async Task AvailableSource_ReturnsLink_AndMarksRead()
    {
        var (notification, source) = await AddForStudent(ContentState.Published);
        LoginAs(DemoData.DemoStudentId);

        var (status, body) = await OpenAsync(notification.Id);
        var stored = await _store.GetByIdAsync(notification.Id);

        Assert.Multiple(() =>
        {
            Assert.That(status, Is.EqualTo(HttpStatusCode.OK));
            Assert.That(body.GetProperty("link").GetString(), Is.EqualTo($"/materials/{source.Id}"));
            Assert.That(stored!.IsRead, Is.True);
        });
    }

    [Test]
    public async Task WithdrawnSource_SaysContentWithdrawn()
    {
        var (notification, _) = await AddForStudent(ContentState.Withdrawn);
        LoginAs(DemoData.DemoStudentId);

        var (status, body) = await OpenAsync(notification.Id);

        Assert.Multiple(() =>
        {
            Assert.That(status, Is.EqualTo(HttpStatusCode.Gone));
            Assert.That(body.GetProperty("message").GetString(), Is.EqualTo("Sadržaj je povučen."));
        });
    }

    [Test]
    public async Task MissingSource_SaysContentWithdrawn()
    {
        var (notification, _) = await AddForStudent(null);
        LoginAs(DemoData.DemoStudentId);

        var (status, body) = await OpenAsync(notification.Id);

        Assert.Multiple(() =>
        {
            Assert.That(status, Is.EqualTo(HttpStatusCode.Gone));
            Assert.That(body.GetProperty("message").GetString(), Is.EqualTo("Sadržaj je povučen."));
        });
    }

    [Test]
    public async Task TerminatedEnrollment_SaysNoAccess_WithoutLink()
    {
        var (notification, _) = await AddForStudent(ContentState.Published);
        var enrollments = _factory.Services.GetRequiredService<IEnrollmentRepository>();
        (await enrollments.GetByIdAsync(DemoEnrollmentId))!.Terminate();
        LoginAs(DemoData.DemoStudentId);

        var (status, body) = await OpenAsync(notification.Id);

        Assert.Multiple(() =>
        {
            Assert.That(status, Is.EqualTo(HttpStatusCode.Forbidden));
            Assert.That(body.GetProperty("message").GetString(), Is.EqualTo("Više nemate pristup ovom predmetu."));
            Assert.That(body.TryGetProperty("link", out _), Is.False);
        });
    }

    [Test]
    public async Task SomeoneElsesNotification_LooksLikeMissing()
    {
        var (notification, _) = await AddForStudent(ContentState.Published);
        LoginAs(Guid.NewGuid());

        var (status, body) = await OpenAsync(notification.Id);

        Assert.Multiple(() =>
        {
            Assert.That(status, Is.EqualTo(HttpStatusCode.NotFound));
            Assert.That(body.GetProperty("message").GetString(), Is.EqualTo("Obaveštenje nije pronađeno."));
        });
    }

    [Test]
    public async Task UnknownNotification_IsNotFound()
    {
        LoginAs(DemoData.DemoStudentId);

        var (status, body) = await OpenAsync(Guid.NewGuid());

        Assert.Multiple(() =>
        {
            Assert.That(status, Is.EqualTo(HttpStatusCode.NotFound));
            Assert.That(body.GetProperty("message").GetString(), Is.EqualTo("Obaveštenje nije pronađeno."));
        });
    }
}
