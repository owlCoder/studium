using ConsoleUi;
using NUnit.Framework;

namespace Tests.Academic;

[TestFixture]
public sealed class FullFlowDemoSmokeTests
{
    [Test]
    public async Task Demo_RunsWholeFlow_AndRejectsInvalidSteps()
    {
        // Arrange
        var original = Console.Out;
        var writer = new StringWriter();
        Console.SetOut(writer);

        // Act
        try
        {
            await FullFlowDemo.RunAsync();
        }
        finally
        {
            Console.SetOut(original);
        }

        // Assert
        var output = writer.ToString();
        Assert.That(output, Does.Contain("Godina otvorena."));
        Assert.That(output, Does.Contain("Izvođenje je Aktivno."));
        Assert.That(output, Does.Contain("Petar Petrović - odgovorni nastavnik"));
        Assert.That(output, Does.Contain("Ana Anić - asistent"));

        // Uklonjeni saradnik se više ne vidi na spisku
        Assert.That(output, Does.Not.Contain("Marko Marković - nastavnik"));

        // Odbijeni koraci: 7 (asistent), 8 (duplikat) i 9 (odgovorni uklanja sebe)
        Assert.That(output.Split("ODBIJENO").Length - 1, Is.EqualTo(3));
    }
}
