using NUnit.Framework;

namespace Tests.Architecture;

/// <summary>
/// ST-022 (broj raspoloživih dodela teme): produkcioni kod ne prijavljuje očekivani
/// neuspeh izuzetkom, ne vraća null i ne koristi record (pravilo tima).
/// </summary>
[TestFixture]
public sealed class TopicCapacityConventionsTests
{
    private static readonly string[] Files =
    {
        "src/Domain/Topics/TopicCapacity.cs",
        "src/Application/Topics/ITopicCapacityAccess.cs",
        "src/Application/Topics/ITopicCapacityRepository.cs",
        "src/Application/Topics/SetTopicCapacityCommand.cs",
        "src/Application/Topics/SetTopicCapacityHandler.cs",
        "src/Application/Topics/SetTopicCapacityResult.cs",
        "src/Infrastructure/Topics/InMemoryTopicCapacityRepository.cs"
    };

    [Test]
    public void ProductionCode_WhenScanned_HasNoThrowNoReturnNullAndNoRecord()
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
                Assert.That(source, Does.Not.Match(@"\brecord\b|\bwith\s*\{"), file);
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
