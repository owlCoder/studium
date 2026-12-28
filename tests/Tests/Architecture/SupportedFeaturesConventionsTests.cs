using NUnit.Framework;

namespace Tests.Architecture;

// Proverava da kod US-7.6 ne prijavljuje neuspeh izuzetkom (neuspeh je Result sa kodom) i ne vraca null vrednosti.
[TestFixture]
public sealed class SupportedFeaturesConventionsTests
{
    private static readonly string[] Files =
    {
        "src/Domain/Dashboard/FunctionalArea.cs",
        "src/Domain/Dashboard/SupportedActivityType.cs",
        "src/Domain/Dashboard/FeatureRegistry.cs",
        "src/Domain/Dashboard/FeatureRegistryErrorCodes.cs",
        "src/Application/Dashboard/DashboardActivity.cs",
        "src/Application/Dashboard/DashboardActivityItemDto.cs",
        "src/Application/Dashboard/DashboardActivitySummaryDto.cs",
        "src/Application/Dashboard/FilterSupportedActivitiesHandler.cs",
        "src/Infrastructure/Dashboard/SupportedFeatures.cs"
    };

    [Test]
    public void ProductionCode_WhenScanned_HasNoThrowAndNoReturnNull()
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
                Assert.That(source, Does.Not.Match(@"\bnull\b|\?\?|\?\.|[\w>\]]\?[\s,)>]"), file);
            }
        });
    }

    // Testovi se pokreću iz tests/Tests/bin/<Debug|Release>/net8.0, pa je koren repozitorijuma pet nivoa iznad.
    private static string FindRepositoryRoot() =>
        Path.GetFullPath(Path.Combine(TestContext.CurrentContext.TestDirectory, "..", "..", "..", "..", ".."));
}
