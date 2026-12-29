using Application.Assignments;
using Application.Notifications;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.Extensions.DependencyInjection;
using NUnit.Framework;

namespace Tests.Api;

/// <summary>
/// ST-017, US-08: aplikacija povezuje objavu zadatka (ST-011) sa obaveštenjima (ST-017):
/// iza IAssignmentPublishedListener stoji AssignmentPublishedNotifier.
/// </summary>
[TestFixture]
public sealed class AssignmentPublishedListenerCompositionTests
{
    private WebApplicationFactory<Program> _factory = null!;
    private string _file = string.Empty;

    [SetUp]
    public void SetUp()
    {
        _file = Path.Combine(Path.GetTempPath(), $"obavestenja-{Guid.NewGuid():N}.json");
        _factory = new WebApplicationFactory<Program>().WithWebHostBuilder(builder =>
            builder.UseSetting("Notifications:JsonFilePath", _file));
    }

    [TearDown]
    public void TearDown()
    {
        _factory.Dispose();
        File.Delete(_file);
    }

    [Test]
    public void Listener_IsAssignmentPublishedNotifier()
    {
        using var scope = _factory.Services.CreateScope();

        var listener = scope.ServiceProvider.GetRequiredService<IAssignmentPublishedListener>();

        Assert.That(listener, Is.InstanceOf<AssignmentPublishedNotifier>());
    }
}
