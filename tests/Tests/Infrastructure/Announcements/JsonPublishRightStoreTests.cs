using Infrastructure.Announcements;
using NUnit.Framework;

namespace Tests.Infrastructure.Announcements;

[TestFixture]
public sealed class JsonPublishRightStoreTests
{
    private static readonly Guid Assistant = Guid.NewGuid();
    private static readonly Guid Ers = Guid.NewGuid();

    private string _path = string.Empty;

    [SetUp]
    public void SetUp()
    {
        _path = Path.Combine(Path.GetTempPath(), "prava-objave-" + Guid.NewGuid().ToString("N") + ".json");
    }

    [TearDown]
    public void TearDown()
    {
        File.Delete(_path);
    }

    private JsonPublishRightStore Store() => new(_path);

    [Test]
    public async Task DatoPravo_OstajePosleRestarta()
    {
        // Arrange
        Store().Grant(Assistant, Ers);

        // Act: novi objekat nad istim fajlom (restart)
        var hasRight = await Store().HasPublishRightAsync(Assistant, Ers);

        // Assert
        Assert.That(hasRight, Is.True);
    }

    [Test]
    public async Task OpozvanoPravo_NestajePosleRestarta()
    {
        Store().Grant(Assistant, Ers);
        Store().Revoke(Assistant, Ers);

        var hasRight = await Store().HasPublishRightAsync(Assistant, Ers);

        Assert.That(hasRight, Is.False);
    }

    [Test]
    public async Task BezFajla_NemaPrava_IFajlSeNePravi()
    {
        var hasRight = await Store().HasPublishRightAsync(Assistant, Ers);

        Assert.Multiple(() =>
        {
            Assert.That(hasRight, Is.False);
            Assert.That(File.Exists(_path), Is.False);
        });
    }

    [Test]
    public async Task FajlDrugeVerzije_SeNePrepisuje()
    {
        // Arrange
        var json = "{ \"version\": 2, \"rights\": [] }";
        File.WriteAllText(_path, json);
        var store = Store();

        // Act
        store.Grant(Assistant, Ers);
        var hasRight = await store.HasPublishRightAsync(Assistant, Ers);

        // Assert
        Assert.Multiple(() =>
        {
            Assert.That(hasRight, Is.False);
            Assert.That(File.ReadAllText(_path), Is.EqualTo(json));
        });
    }
}
