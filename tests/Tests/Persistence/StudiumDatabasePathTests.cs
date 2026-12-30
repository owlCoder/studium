using Infrastructure.Persistence;
using NUnit.Framework;

namespace Tests.Persistence;

[TestFixture]
public sealed class StudiumDatabasePathTests
{
    [Test]
    public void Resolve_RelativePath_UsesRepositoryRoot()
    {
        var root = StudiumDatabasePath.FindRepositoryRoot();

        Assert.That(root.IsSuccess, Is.True, root.Error);

        var result = StudiumDatabasePath.Resolve("src/Api/App_Data/studium.db");

        Assert.That(result.IsSuccess, Is.True, result.Error);
        Assert.That(result.Value, Is.EqualTo(
            Path.Combine(root.Value!, "src", "Api", "App_Data", "studium.db")));
    }

    [Test]
    public void Resolve_AbsolutePath_KeepsSamePath()
    {
        var path = Path.Combine(
            Path.GetTempPath(), "studium-test.db");

        var result = StudiumDatabasePath.Resolve(path);

        Assert.That(result.IsSuccess, Is.True);
        Assert.That(result.Value, Is.EqualTo(path));
    }

    [TestCase("")]
    [TestCase("   ")]
    public void Resolve_EmptyPath_ReturnsFailure(string path)
    {
        var result = StudiumDatabasePath.Resolve(path);

        Assert.That(result.IsFailure, Is.True);
        Assert.That(result.Error, Is.Not.Empty);
    }
}
