using NUnit.Framework;
using Infrastructure.Persistence;

namespace Tests.Infrastructure.Persistence;

/// <summary>
/// Upis JSON fajla kada drugi program na Windows-u drži ciljni fajl otvorenim
/// (ADR-0006). Kratko zaključavanje ne sme da obori zahtev; trajno zaključavanje
/// se prijavljuje greškom, a stari sadržaj ostaje netaknut.
/// </summary>
[TestFixture]
public sealed class JsonFileLockedTargetTests
{
    private string _directory = null!;
    private string _path = null!;

    [SetUp]
    public void SetUp()
    {
        _directory = Path.Combine(Path.GetTempPath(), "studium-jsonfile-" + Guid.NewGuid().ToString("N"));
        _path = Path.Combine(_directory, "termini.json");
        JsonFile.Write(_path, new List<string> { "stari" });
    }

    [TearDown]
    public void TearDown()
    {
        if (Directory.Exists(_directory))
            Directory.Delete(_directory, recursive: true);
    }

    [Test]
    public async Task TargetLockedForShortTime_WriteSucceedsAfterRetry()
    {
        // Arrange: drugi "program" drži fajl zaključan 80 ms.
        var locked = new FileStream(_path, FileMode.Open, FileAccess.Read, FileShare.None);
        var release = Task.Delay(80).ContinueWith(_ => locked.Dispose());

        // Act
        JsonFile.Write(_path, new List<string> { "novi" });
        await release;

        // Assert
        Assert.That(JsonFile.Read(_path, new List<string>()), Is.EqualTo(new[] { "novi" }));
    }

    // Samo Windows: na Linuxu otvoren fajl ne sprečava zamenu, pa ovaj kvar tamo ne postoji.
    [Test]
    [Platform(Include = "Win")]
    public void TargetLockedAllTheTime_ErrorReachesCaller_AndOldContentStays()
    {
        // Arrange
        using (new FileStream(_path, FileMode.Open, FileAccess.Read, FileShare.None))
        {
            // Act + Assert: greška se ne guta, da se neuspeh ne bi predstavio kao uspeh.
            Assert.That(
                () => JsonFile.Write(_path, new List<string> { "novi" }),
                Throws.InstanceOf<IOException>().Or.InstanceOf<UnauthorizedAccessException>());
        }

        Assert.That(JsonFile.Read(_path, new List<string>()), Is.EqualTo(new[] { "stari" }));
    }

    [Test]
    public void TargetCannotBeReplaced_ErrorReachesCaller_AndNoTemporaryFileIsLeft()
    {
        // Na mestu fajla je folder, pa zamena ne uspeva ni na Windows-u ni na Linuxu.
        File.Delete(_path);
        Directory.CreateDirectory(_path);

        Assert.Catch(() => JsonFile.Write(_path, new List<string> { "novi" }));

        Assert.That(Directory.GetFiles(_directory, "*.tmp"), Is.Empty);
    }
}
