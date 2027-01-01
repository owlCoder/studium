using ConsoleUi.Scenarios;
using NUnit.Framework;

namespace Tests.ConsoleUi;

/// <summary>
/// ST-019: konzolni scenario izbora grupa, pozvan direktno sa zadatim ulazom.
/// </summary>
[TestFixture]
public sealed class St019GroupSelectionScenarioTests
{
    [Test]
    public void Run_ValidSelection_AssignsSelectedGroups()
    {
        var output = new StringWriter();

        St019GroupSelectionScenario.Run(new StringReader("1, 3"), output);

        Assert.That(output.ToString(), Does.Contain("[USPEH] Dodeljeno 2 grupa nastavnom sadržaju."));
    }

    [Test]
    public void Run_DuplicateSelection_IsCountedOnce()
    {
        var output = new StringWriter();

        St019GroupSelectionScenario.Run(new StringReader("2,2"), output);

        Assert.That(output.ToString(), Does.Contain("[USPEH] Dodeljeno 1 grupa nastavnom sadržaju."));
    }

    [TestCase("")]
    [TestCase("0")]
    [TestCase("4")]
    [TestCase("abc, -1, 99")]
    public void Run_NoValidSelection_AssignsNothing(string line)
    {
        var output = new StringWriter();

        St019GroupSelectionScenario.Run(new StringReader(line), output);

        string text = output.ToString();
        Assert.That(text, Does.Not.Contain("[USPEH]"));
        Assert.That(text, Does.Contain("Nije izabrana nijedna važeća grupa"));
    }

    [Test]
    public void Run_EndOfInput_AssignsNothingAndDoesNotThrow()
    {
        var output = new StringWriter();

        // Prazan čitač odmah vraća kraj ulaza (ReadLine == null).
        Assert.DoesNotThrow(() => St019GroupSelectionScenario.Run(TextReader.Null, output));
        Assert.That(output.ToString(), Does.Contain("Nije izabrana nijedna važeća grupa"));
    }
}
