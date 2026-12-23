using NUnit.Framework;

namespace Tests.Architecture;

[TestFixture]
public sealed class SessionIdentityConventionsTests
{
    private static readonly string[] Files =
    {
        "src/Application/Identity/ISessionReader.cs",
        "src/Application/Identity/IAccountStatusReader.cs",
        "src/Application/Identity/ResolveSessionUserHandler.cs",
        "src/Application/Identity/SessionErrorCodes.cs",
        "src/Infrastructure/Identity/JsonSessionReader.cs",
        "src/Infrastructure/Identity/JsonAccountStatusReader.cs",
        "src/Infrastructure/Identity/IdentityJsonFile.cs",
        "src/Api/Identity/SessionAuthenticationHandler.cs",
        "src/Api/Identity/SessionUserExtensions.cs"
    };

    [Test]
    public void ProductionCode_WhenScanned_HasNoThrowAndNoReturnNull()
    {
        var root = FindRepositoryRoot();

        Assert.Multiple(() =>
        {
            foreach (var file in Files)
            {
                var path = Path.Combine(root, file);
                Assert.That(File.Exists(path), Is.True, file);
                if (!File.Exists(path))
                {
                    continue;
                }

                var source = File.ReadAllText(path);
                Assert.That(source, Does.Not.Match(@"\bthrow\b"), file);
                Assert.That(source, Does.Not.Match(@"\bThrowIf"), file);
                Assert.That(source, Does.Not.Match(@"\breturn\s+null\s*;"), file);
            }
        });
    }

    private static string FindRepositoryRoot()
    {
        var directory = new DirectoryInfo(TestContext.CurrentContext.TestDirectory);
        while (directory is not null && !File.Exists(Path.Combine(directory.FullName, "Solution.sln")))
        {
            directory = directory.Parent;
        }

        return directory?.FullName ?? TestContext.CurrentContext.TestDirectory;
    }
}
