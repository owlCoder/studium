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
else if (first == "st-011")
{
    using var client = new HttpClient
    {
        BaseAddress = new Uri("http://127.0.0.1:5098"),
        Timeout = TimeSpan.FromSeconds(10)
    };
    await CreateAssignmentScenario.RunAsync(client, Console.In, Console.Out);
}
else if (first == "st-012")
{
    using var client = new HttpClient
    {
        BaseAddress = new Uri("http://127.0.0.1:5098"),
        Timeout = TimeSpan.FromSeconds(10)
    };
    await ViewOwnSubmissionScenario.RunAsync(client, Console.In, Console.Out);
}
// ST-005 (tim 5): dotnet run --project src/ConsoleUi -- st-005
else if (first == "st-005")
    St005Scenario.Run();
// ST-004 + ST-005 (tim 5): ceo tok pripreme predmeta: dotnet run --project src/ConsoleUi -- --tok
else if (first == "--tok")
    await FullFlowDemo.RunAsync();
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
    var created = SupportedFeatures.CreateRegistry();
    if (!created.IsSuccess)
    {
        Console.WriteLine($"Registar podržanih funkcija nije ispravan: {created.Error}");
        return;
    }

    var registry = created.Value!;
    Console.WriteLine("STUDIUM | ST-007: registar podržanih funkcija");
    Console.WriteLine("Podržane vrste aktivnosti:");
    foreach (var type in registry.SupportedActivityTypes)
        Console.WriteLine($"  {type.Code} ({type.Area})");

    foreach (var check in new[] { "assignment", "quiz" })
        Console.WriteLine($"Da li je '{check}' podržano? {(registry.IsActivitySupported(check) ? "da" : "ne")}");
}

// ST-004 (tim 5): demo scenariji (--demo-st004, --demo-godine, --sve).
static async Task<int> RunSt004Async(string option)
{
    // ST-004 demo ne baca izuzetke: greške se prikazuju iz Result-a.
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

//using System.Text;
//using ConsoleUi.Scenarios;
//using Infrastructure.Dashboard;

//Console.OutputEncoding = Encoding.UTF8;

if (args.Length > 0 && args[0] == "st-031-032")
    await St031St032Scenario.RunAsync();
else if (args.Length > 0 && args[0] == "st-009")
    await St009Scenario.RunAsync();
else if (args.Length > 0 && args[0] == "st-013")
    await St013Scenario.RunAsync();
else if (args.Length > 0 && args[0] == "st-007")
    PrintSupportedFeatures();
else
    await CatalogDemo.RunAsync();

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
