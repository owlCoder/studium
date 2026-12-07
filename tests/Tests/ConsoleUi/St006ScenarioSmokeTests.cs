using ConsoleUi.Scenarios;
using NUnit.Framework;

namespace Tests.ConsoleUi;

[TestFixture]
public sealed class St006ScenarioSmokeTests
{
    private static async Task<string> RunScenarioAsync()
    {
        var original = Console.Out;
        var writer = new StringWriter();
        Console.SetOut(writer);

        try
        {
            await St006Scenario.RunAsync();
        }
        finally
        {
            Console.SetOut(original);
        }

        return writer.ToString();
    }

    [Test]
    public async Task Scenario_EnrollsStudents_AndRejectsInvalidSteps()
    {
        var output = await RunScenarioAsync();

        // Uspešni koraci: dva upisa (1, 4) i jedan prekid (6)
        Assert.That(output.Split("Upisan (id").Length - 1, Is.EqualTo(2));
        Assert.That(output, Does.Contain("   Članstvo prekinuto."));

        // Odbijeni koraci sa razlogom: duplikat (2), tuđe izvođenje (3), ponovni prekid (7)
        Assert.That(output, Does.Contain("ODBIJENO: student je već aktivan član ovog izvođenja."));
        Assert.That(output, Does.Contain("ODBIJENO: nastavnik nije angažovan na ovom izvođenju."));
        Assert.That(output, Does.Contain("ODBIJENO: Članstvo je već prekinuto."));
        Assert.That(output.Split("ODBIJENO").Length - 1, Is.EqualTo(3));
    }

    [Test]
    public async Task Scenario_KeepsEndedRecord_WithEnrollmentDate()
    {
        var output = await RunScenarioAsync();

        // Pre prekida oba člana su aktivna, posle prekida Anin zapis ostaje sa statusom Ended.
        Assert.That(output, Does.Contain("Ana | upisan 01.10.2026. 09:00 UTC | Active"));
        Assert.That(output, Does.Contain("Ana | upisan 01.10.2026. 09:00 UTC | Ended"));
        Assert.That(output.Split("Marko | upisan 01.10.2026. 09:00 UTC | Active").Length - 1, Is.EqualTo(2));
    }

    [Test]
    public async Task Scenario_EndedMember_IsNotActiveForSubmission()
    {
        var output = await RunScenarioAsync();

        Assert.That(output, Does.Contain("Ana aktivan član: ne"));
        Assert.That(output, Does.Contain("Marko aktivan član: da"));
    }
}
