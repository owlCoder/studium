using ConsoleUi;
using NUnit.Framework;

namespace Tests.Academic;

/// <summary>
/// ST-004 (tim 5): ceo tok (--tok) nad privremenom SQLite bazom.
/// "Ponovno pokretanje" znači drugi poziv demoa nad istim fajlom, bez podataka u memoriji.
/// </summary>
[TestFixture]
public sealed class FullFlowDemoSmokeTests
{
    private string _path = string.Empty;
    private TextWriter _originalOut = TextWriter.Null;

    [SetUp]
    public void SetUp()
    {
        _path = Path.Combine(Path.GetTempPath(), $"studium-tok-test-{Guid.NewGuid():N}.db");
        _originalOut = Console.Out;
    }

    [TearDown]
    public void TearDown()
    {
        // Konzola se uvek vraća na staru ovde, pa testu ne treba blok koji hvata greške.
        Console.SetOut(_originalOut);

        if (File.Exists(_path))
        {
            File.Delete(_path);
        }
    }

    private async Task<string> RunDemoAsync()
    {
        var writer = new StringWriter();
        Console.SetOut(writer);

        await FullFlowDemo.RunAsync(_path);

        Console.SetOut(_originalOut);
        return writer.ToString();
    }

    private static int RejectedCount(string output) => output.Split("ODBIJENO").Length - 1;

    // Deo ispisa od pregleda godina do kraja (pregled i spisak osoblja).
    private static string SavedState(string output) =>
        output[output.IndexOf("Pregled akademskih godina", StringComparison.Ordinal)..];

    [Test]
    public async Task Demo_FirstRun_SeedsData_RunsWholeFlow_AndRejectsInvalidSteps()
    {
        // Act
        var output = await RunDemoAsync();

        // Assert
        Assert.That(output, Does.Contain("Upisani: godina 2025/2026"));
        Assert.That(output, Does.Contain("Godina otvorena."));
        Assert.That(output, Does.Contain("Izvođenje je Aktivno."));
        Assert.That(output, Does.Contain("Petar Petrović - odgovorni nastavnik"));
        Assert.That(output, Does.Contain("Ana Anić - asistent"));
        Assert.That(output, Does.Contain("ARHIVIRANO"));

        // Uklonjeni saradnik se više ne vidi na spisku
        Assert.That(output, Does.Not.Contain("Marko Marković - nastavnik"));

        // Odbijeni koraci: 3 (nastavnik dodeljuje sebe), 6 (arhiviranje aktivnog), 9 (asistent),
        // 10 (duplikat), 11 (odgovorni uklanja sebe) i 13 (nastavnik traži pregled godine)
        Assert.That(RejectedCount(output), Is.EqualTo(6));
    }

    [Test]
    public async Task Demo_SecondRun_KeepsSameState_AndDoesNotDuplicate()
    {
        // Arrange
        var first = await RunDemoAsync();

        // Act
        var second = await RunDemoAsync();

        // Assert
        Assert.That(second, Does.Contain("Već postoje u bazi, ništa nije upisano ponovo."));
        Assert.That(second, Does.Contain("Akademska godina '2026/2027' već postoji."));
        Assert.That(second, Does.Not.Contain("Godina otvorena."));
        Assert.That(RejectedCount(second), Is.EqualTo(1));

        // Isti pregled godina (i arhivirano izvođenje) i isti spisak osoblja kao posle prvog pokretanja
        Assert.That(SavedState(second), Is.EqualTo(SavedState(first)));
    }
}
