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
        Assert.That(output, Does.Contain("Godina otvorena (id"));
        Assert.That(output, Does.Contain("Izvođenje otvoreno (id"));
        Assert.That(output, Does.Contain("Samo administrator može otvoriti izvođenje predmeta."));

        // Odbijeni koraci: 3 (duplikat) i 4 (student)
        Assert.That(output.Split("ODBIJENO").Length - 1, Is.EqualTo(2));
    }
}
