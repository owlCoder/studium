using NUnit.Framework;

namespace Tests.Architecture;

/// <summary>
/// US-7.4 i US-7.10: produkcioni kod početnog pregleda i veza ka sadržaju
/// nema izuzetaka, ne vraća null i ne koristi record (pravilo tima).
/// </summary>
[TestFixture]
public sealed class HomeConventionsTests
{
    private static readonly string[] Files =
    {
        "src/Application/Home/AreaAccessDto.cs",
        "src/Application/Home/AssignmentAccessDto.cs",
        "src/Application/Home/CheckContentAccessHandler.cs",
        "src/Application/Home/GetHomeOverviewHandler.cs",
        "src/Application/Home/HomeErrorCodes.cs",
        "src/Application/Home/HomeLinkDto.cs",
        "src/Application/Home/HomeOfferingDto.cs",
        "src/Application/Home/HomeOverviewDto.cs",
        "src/Application/Home/IOpenTaskLinkReader.cs",
        "src/Application/Home/OfferingAccessDto.cs",
        "src/Application/Home/OpenTaskLinkDto.cs",
        "src/Application/Home/OpenTaskLinkReader.cs",
        "src/Infrastructure/Demo/DemoActivities.cs",
        "src/Api/wwwroot/js/offering-links.js"
    };

    [Test]
    public void ProductionCode_WhenScanned_HasNoThrowNoReturnNullAndNoRecord()
    {
        // Arrange
        var root = FindRepositoryRoot();

        // Act + Assert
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
                Assert.That(source, Does.Not.Match(@"\brecord\b|\bwith\s*\{"), file);
                Assert.That(source, Does.Not.Match(@"\btry\s*\{"), file);
            }
        });
    }

    private static string FindRepositoryRoot()
    {
        // Ide folder po folder nagore dok ne nađe Solution.sln (najviše 10 nivoa).
        var directory = TestContext.CurrentContext.TestDirectory;
        for (var level = 0; level < 10; level++)
        {
            if (File.Exists(Path.Combine(directory, "Solution.sln")))
            {
                return directory;
            }

            directory = Path.GetFullPath(Path.Combine(directory, ".."));
        }

        return TestContext.CurrentContext.TestDirectory;
    }
}
