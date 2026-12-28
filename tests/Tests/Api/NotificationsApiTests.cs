using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using Api.Authentication;
using Domain.Notifications;
using Infrastructure.Notifications;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.Extensions.DependencyInjection;
using NUnit.Framework;

namespace Tests.Api;

/// <summary>
/// API obaveštenja (ST-017, KT2 US-05 i US-06): korisnik vidi samo svoja obaveštenja
/// i broj nepročitanih; korisnik se uzima iz prijave.
/// </summary>
[TestFixture]
public sealed class NotificationsApiTests
{
    private WebApplicationFactory<Program> _factory = null!;
    private HttpClient _client = null!;
    private JsonNotificationRepository _store = null!;
    private string _file = string.Empty;
    private readonly Guid _me = Guid.NewGuid();

    [SetUp]
    public void SetUp()
    {
        _file = Path.Combine(Path.GetTempPath(), $"obavestenja-{Guid.NewGuid():N}.json");
        _factory = new WebApplicationFactory<Program>().WithWebHostBuilder(builder =>
            builder.UseSetting("Notifications:JsonFilePath", _file));
        _client = _factory.CreateClient();
        _store = _factory.Services.GetRequiredService<JsonNotificationRepository>();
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

    private async Task<Notification> AddFor(Guid recipientId, string summary)
    {
        var notification = Notification.Create(
            Guid.NewGuid(),
            recipientId,
            NotificationEventType.ContentPublished,
            new SourceReference(SourceType.Material, Guid.NewGuid()),
            summary,
            $"content-published:{Guid.NewGuid()}",
            new DateTimeOffset(2026, 12, 1, 11, 0, 0, TimeSpan.Zero)).Value!;
        await _store.AddAsync(notification);
        return notification;
    }

    private async Task<JsonElement> GetMineAsync()
    {
        var response = await _client.GetAsync("/api/notifications");
        Assert.That(response.StatusCode, Is.EqualTo(HttpStatusCode.OK));
        return await response.Content.ReadFromJsonAsync<JsonElement>();
    }

    [Test]
    public async Task Get_WithoutUser_IsUnauthorized()
    {
        var response = await _client.GetAsync("/api/notifications");

        Assert.That(response.StatusCode, Is.EqualTo(HttpStatusCode.Unauthorized));
    }

    [Test]
    public async Task Get_NoNotifications_ReturnsEmptyListAndZero()
    {
        LoginAs(_me);

        var body = await GetMineAsync();

        Assert.Multiple(() =>
        {
            Assert.That(body.GetProperty("unreadCount").GetInt32(), Is.EqualTo(0));
            Assert.That(body.GetProperty("items").GetArrayLength(), Is.EqualTo(0));
        });
    }

    [Test]
    public async Task Get_ReturnsOnlyMyNotificationsAndUnreadCount()
    {
        await AddFor(_me, "Moje 1");
        await AddFor(_me, "Moje 2");
        await AddFor(Guid.NewGuid(), "Tudje");
        LoginAs(_me);

        var body = await GetMineAsync();

        var summaries = body.GetProperty("items").EnumerateArray()
            .Select(i => i.GetProperty("summary").GetString())
            .ToList();
        Assert.Multiple(() =>
        {
            Assert.That(body.GetProperty("unreadCount").GetInt32(), Is.EqualTo(2));
            Assert.That(summaries, Is.EquivalentTo(new[] { "Moje 1", "Moje 2" }));
        });
    }

    [Test]
    public async Task Get_ShowsTimeInBelgradeZone()
    {
        await AddFor(_me, "Moje");
        LoginAs(_me);

        var body = await GetMineAsync();

        var createdAt = body.GetProperty("items")[0].GetProperty("createdAt").GetString();
        Assert.That(createdAt, Is.EqualTo("01.12.2026. 12:00"));
    }

    [Test]
    public async Task MarkRead_OwnNotification_DecreasesUnreadCount()
    {
        var notification = await AddFor(_me, "Moje");
        LoginAs(_me);

        var response = await _client.PostAsync($"/api/notifications/{notification.Id}/read", null);
        var body = await GetMineAsync();

        Assert.Multiple(() =>
        {
            Assert.That(response.StatusCode, Is.EqualTo(HttpStatusCode.NoContent));
            Assert.That(body.GetProperty("unreadCount").GetInt32(), Is.EqualTo(0));
        });
    }

    [Test]
    public async Task MarkRead_SomeoneElsesNotification_LooksLikeMissing()
    {
        var foreign = await AddFor(Guid.NewGuid(), "Tudje");
        LoginAs(_me);

        var foreignResponse = await _client.PostAsync($"/api/notifications/{foreign.Id}/read", null);
        var missingResponse = await _client.PostAsync($"/api/notifications/{Guid.NewGuid()}/read", null);

        Assert.Multiple(() =>
        {
            Assert.That(foreignResponse.StatusCode, Is.EqualTo(HttpStatusCode.NotFound));
            Assert.That(missingResponse.StatusCode, Is.EqualTo(HttpStatusCode.NotFound));
        });
    }

    [Test]
    public async Task MarkRead_Twice_IsNotAnError()
    {
        var notification = await AddFor(_me, "Moje");
        LoginAs(_me);

        await _client.PostAsync($"/api/notifications/{notification.Id}/read", null);
        var second = await _client.PostAsync($"/api/notifications/{notification.Id}/read", null);

        Assert.That(second.StatusCode, Is.EqualTo(HttpStatusCode.NoContent));
    }
}
