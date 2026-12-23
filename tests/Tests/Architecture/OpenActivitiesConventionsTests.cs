using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

using NUnit.Framework;

namespace Tests.Architecture;

/// <summary>
/// Proverava da produkcioni kod US-7.3 i US-7.9 ne prijavljuje očekivani neuspeh izuzetkom,
/// ne vraća null i ne koristi record (neuspeh je Result sa kodom).
/// </summary>
[TestFixture]
public sealed class OpenActivitiesConventionsTests
{
    private static readonly string[] Files =
    {
        "src/Domain/Activities/Activity.cs",
        "src/Domain/Activities/ActivitySubmission.cs",
        "src/Domain/Activities/ActivitySubmissionState.cs",
        "src/Domain/Activities/IndividualDeadline.cs",
        "src/Domain/Activities/OpenActivityRule.cs",
        "src/Application/Activities/IActivityReader.cs",
        "src/Application/Activities/IActivitySubmissionReader.cs",
        "src/Application/Activities/IIndividualDeadlineReader.cs",
        "src/Application/Activities/IOpenActivityCounter.cs",
        "src/Application/Activities/OpenActivityCounter.cs",
        "src/Application/Activities/OpenActivityErrorCodes.cs",
        "src/Infrastructure/Activities/InMemoryActivityStore.cs",
        "src/Infrastructure/Activities/JsonActivityStore.cs",
        "src/Infrastructure/Activities/ActivitiesJsonFile.cs"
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
                Assert.That(source, Does.Not.Match(@"\brecord\b"), file);
            }
        });
    }

    private static string FindRepositoryRoot()
    {
        var directory = TestContext.CurrentContext.TestDirectory;
        while (!File.Exists(Path.Combine(directory, "Solution.sln")) && Path.GetDirectoryName(directory) is string parent)
        {
            directory = parent;
        }

        return directory;
    }
}
