using ConsoleUi;
using NUnit.Framework;

namespace Tests.Academic;

[TestFixture]
public sealed class St004DemoSmokeTests
{
    [Test]
    public async Task Demo_RunsAllSteps_AndRejectsInvalidOnes()
    {
        // Arrange
        var original = Console.Out;
        var writer = new StringWriter();
        Console.SetOut(writer);

        // Act
        try
        {
            await St004Demo.RunAsync();
        }
        finally
        {
            Console.SetOut(original);
        }

        // Assert
        var output = writer.ToString();

        // Uspešni koraci: otvaranje (1, 2), aktiviranje (5), završavanje (9), arhiviranje (10)
        Assert.That(output, Does.Contain("Godina otvorena (id"));
        Assert.That(output, Does.Contain("Izvođenje otvoreno (id"));
        Assert.That(output, Does.Contain("Izvođenje je sada Aktivno."));
        Assert.That(output, Does.Contain("Izvođenje je sada Završeno."));
        Assert.That(output, Does.Contain("   Izvođenje arhivirano."));

        // Odbijeni koraci sa razlogom
        Assert.That(output, Does.Contain("Samo administrator može otvoriti izvođenje predmeta."));
        Assert.That(output, Does.Contain("nije dozvoljen"));
        Assert.That(output, Does.Contain("Samo administrator može menjati stanje izvođenja."));
        Assert.That(output, Does.Contain("Arhivirati se može samo završeno izvođenje."));
        Assert.That(output, Does.Contain("Izvođenje je već arhivirano."));
        Assert.That(output, Does.Contain("Arhivirano izvođenje se ne može menjati."));

        // Odbijeni koraci: 3 (duplikat), 4 (student otvara), 6 (unazad), 7 (student menja stanje),
        // 8 (arhiviranje aktivnog), 11 (ponovno arhiviranje), 12 (izmena arhiviranog)
        Assert.That(output.Split("ODBIJENO").Length - 1, Is.EqualTo(7));
    }
}
