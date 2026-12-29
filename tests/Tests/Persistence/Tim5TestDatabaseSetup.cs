using NUnit.Framework;

[SetUpFixture]
public sealed class Tim5TestDatabaseSetup
{
    private const string Key = "ConnectionStrings__Studium";

    private string _previousValue = string.Empty;
    private string _directory = string.Empty;

    [OneTimeSetUp]
    public void SetUp()
    {
        _previousValue =
            Environment.GetEnvironmentVariable(Key) ?? string.Empty;

        _directory = Path.Combine(
            Path.GetTempPath(),
            "studium-tests-" + Guid.NewGuid().ToString("N"));

        Directory.CreateDirectory(_directory);

        var databasePath = Path.Combine(_directory, "studium.db");

        Environment.SetEnvironmentVariable(
            Key, $"Data Source={databasePath}");
    }

    [OneTimeTearDown]
    public void TearDown()
    {
        Environment.SetEnvironmentVariable(Key, _previousValue);

        if (Directory.Exists(_directory))
        {
            Directory.Delete(_directory, recursive: true);
        }
    }
}
