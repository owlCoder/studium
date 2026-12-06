using System.Diagnostics;
using System.Text;
using ConsoleUi.Scenarios;
using NUnit.Framework;

namespace Tests.ConsoleUi;

/// <summary>
/// Smoke testovi konzolnog ulaza: pokreću pravi ConsoleUi proces i proveravaju izbor scenarija.
/// Za scenarije koji ne smeju da traže unos, standardni ulaz ostaje otvoren i prazan,
/// pa bi proces koji pokuša da čita ostao da čeka i test bi pao zbog isteka vremena.
/// </summary>
[TestFixture]
[Category("Smoke")]
public sealed class ConsoleCliSmokeTests
{
    private static readonly TimeSpan ProcessTimeout = TimeSpan.FromSeconds(60);

    [Test]
    public async Task NoArguments_RunsCatalogDemoWithoutWaitingForInput()
    {
        var result = await RunCliAsync(Array.Empty<string>(), input: null);

        AssertExitedNormally(result);
        Assert.That(result.Output, Does.Contain("STUDIUM | Demonstracija čitanja kataloga (nije ST-003)"));
        Assert.That(result.Output, Does.Not.Contain("ST-019"));
    }

    [Test]
    public async Task St031St032Argument_RunsExistingScenarioWithoutWaitingForInput()
    {
        var result = await RunCliAsync(new[] { "st-031-032" }, input: null);

        AssertExitedNormally(result);
        Assert.That(result.Output, Does.Contain("STUDIUM | KT1 scenario (ST-031 + ST-032)"));
        Assert.That(result.Output, Does.Not.Contain("ST-019"));
    }

    [Test]
    public async Task St019Argument_ReadsSelectionAndAssignsGroups()
    {
        var result = await RunCliAsync(new[] { St019GroupSelectionScenario.Argument }, input: "1, 3");

        AssertExitedNormally(result);
        Assert.That(result.Output, Does.Contain("ST-019"));
        Assert.That(result.Output, Does.Contain("[USPEH] Dodeljeno 2 grupa nastavnom sadržaju."));
        Assert.That(result.Output, Does.Not.Contain("Demonstracija čitanja kataloga"));
    }

    private static void AssertExitedNormally(CliResult result)
    {
        Assert.That(result.TimedOut, Is.False, $"ConsoleUi se nije završio za {ProcessTimeout.TotalSeconds} s (verovatno čeka unos).");
        Assert.That(result.ExitCode, Is.EqualTo(0), result.Error);
    }

    private static async Task<CliResult> RunCliAsync(string[] args, string? input)
    {
        var startInfo = new ProcessStartInfo(DotnetHostPath())
        {
            RedirectStandardInput = true,
            RedirectStandardOutput = true,
            RedirectStandardError = true,
            UseShellExecute = false,
            StandardOutputEncoding = Encoding.UTF8,
            StandardErrorEncoding = Encoding.UTF8,
        };
        startInfo.ArgumentList.Add(ConsoleUiAssemblyPath());
        foreach (var arg in args)
        {
            startInfo.ArgumentList.Add(arg);
        }

        using var process = Process.Start(startInfo)
            ?? throw new InvalidOperationException("ConsoleUi proces nije pokrenut.");

        Task<string> outputTask = process.StandardOutput.ReadToEndAsync();
        Task<string> errorTask = process.StandardError.ReadToEndAsync();

        if (input is not null)
        {
            await process.StandardInput.WriteLineAsync(input);
            process.StandardInput.Close();
        }

        bool timedOut = false;
        using (var timeout = new CancellationTokenSource(ProcessTimeout))
        {
            try
            {
                await process.WaitForExitAsync(timeout.Token);
            }
            catch (OperationCanceledException)
            {
                timedOut = true;
                process.Kill(entireProcessTree: true);
                await process.WaitForExitAsync();
            }
        }

        return new CliResult(timedOut, process.ExitCode, await outputTask, await errorTask);
    }

    // dotnet CLI postavlja DOTNET_HOST_PATH za procese koje pokreće; inače se koristi dotnet sa PATH-a.
    private static string DotnetHostPath() =>
        Environment.GetEnvironmentVariable("DOTNET_HOST_PATH") is { Length: > 0 } hostPath ? hostPath : "dotnet";

    private static string ConsoleUiAssemblyPath()
    {
        // ConsoleUi.dll se kopira u izlaz testova jer ga Tests.csproj referencira.
        string referenced = typeof(CatalogDemo).Assembly.Location;
        if (File.Exists(Path.ChangeExtension(referenced, ".runtimeconfig.json")))
        {
            return referenced;
        }

        // Rezerva: izlaz samog ConsoleUi projekta, za istu konfiguraciju (Debug/Release) kao testovi.
        var testOutput = new DirectoryInfo(AppContext.BaseDirectory);
        string targetFramework = testOutput.Name;
        string configuration = testOutput.Parent?.Name ?? "Debug";

        var root = testOutput;
        while (root is not null && !File.Exists(Path.Combine(root.FullName, "Solution.sln")))
        {
            root = root.Parent;
        }

        if (root is not null)
        {
            string candidate = Path.Combine(root.FullName, "src", "ConsoleUi", "bin", configuration, targetFramework, "ConsoleUi.dll");
            if (File.Exists(candidate))
            {
                return candidate;
            }
        }

        throw new FileNotFoundException("Nije pronađen pokretljiv ConsoleUi.dll (sa runtimeconfig.json) za smoke test.");
    }

    private sealed record CliResult(bool TimedOut, int ExitCode, string Output, string Error);
}
