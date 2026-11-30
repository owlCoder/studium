using System.Text;
using ConsoleUi;
using ConsoleUi.Scenarios;
using Infrastructure.Dashboard;

Console.OutputEncoding = Encoding.UTF8;

var first = args.Length > 0 ? args[0] : string.Empty;

if (first == "st-031-032")
    await St031St032Scenario.RunAsync();
else if (first == "st-009")
    await St009Scenario.RunAsync();
else if (first == "st-007")
    PrintSupportedFeatures();
// ST-004 (tim 5): dotnet run --project src/ConsoleUi -- --demo-st004 | --demo-godine | --sve
else if (first is "--demo-st004" or "--demo-godine" or "--sve")
    return await RunSt004Async(first);
else
    await CatalogDemo.RunAsync();

return 0;

// US-7.6 (ST-007): registar podržanih funkcija.
// Pokretanje: dotnet run --project src/ConsoleUi -- st-007
static void PrintSupportedFeatures()
{
    var registry = SupportedFeatures.CreateRegistry();

    Console.WriteLine("STUDIUM | ST-007: registar podržanih funkcija");
    Console.WriteLine("Podržane vrste aktivnosti:");
    foreach (var type in registry.SupportedActivityTypes)
        Console.WriteLine($"  {type.Code} ({type.Area})");

    foreach (var check in new[] { "assignment", "quiz" })
        Console.WriteLine($"Da li je '{check}' podržano? {(registry.IsActivitySupported(check) ? "da" : "ne")}");
}

// ST-004 (tim 5): demo scenariji; neočekivana greška vraća izlazni kod 1.
static async Task<int> RunSt004Async(string option)
{
    try
    {
        if (option is "--demo-st004" or "--sve")
        {
            await St004Demo.RunAsync();
        }

        if (option is "--demo-godine" or "--sve")
        {
            await AcademicYearsDemo.RunAsync();
        }

        return 0;
    }
    catch (Exception ex)
    {
        Console.Error.WriteLine($"Neočekivana greška: {ex.Message}");
        return 1;
    }
}
