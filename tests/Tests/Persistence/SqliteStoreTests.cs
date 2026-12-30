using Infrastructure.Persistence;
using NUnit.Framework;

namespace Tests.Persistence;

[TestFixture]
public sealed class SqliteStoreTests
{
    private string _folder = string.Empty;

    [SetUp]
    public void SetUp()
    {
        _folder = Path.Combine(
            Path.GetTempPath(),
            Guid.NewGuid().ToString());

        Directory.CreateDirectory(_folder);
    }

    [TearDown]
    public void TearDown()
    {
        if (Directory.Exists(_folder))
        {
            Directory.Delete(_folder, recursive: true);
        }
    }

    [Test]
    public void Create_MissingFolder_CreatesDatabase()
    {
        var path = Path.Combine(
            _folder, "data", "studium.db");

        var result = SqliteStore.Create(path);

        Assert.That(result.IsSuccess, Is.True, result.Error);
        Assert.That(File.Exists(path), Is.True);
    }

    [Test]
    public void Create_CorruptedDatabase_ReturnsFailure()
    {
        var path = Path.Combine(_folder, "studium.db");

        File.WriteAllText(path, "Ostecena baza podataka");

        var result = SqliteStore.Create(path);

        Assert.That(result.IsFailure, Is.True);
        Assert.That(result.Error, Is.Not.Empty);

        Assert.That(File.ReadAllText(path),
            Is.EqualTo("Ostecena baza podataka"));
    }

    [Test]
    public void Create_DirectoryAsDatabase_ReturnsFailure()
    {
        var result = SqliteStore.Create(_folder);

        Assert.That(result.IsFailure, Is.True);
        Assert.That(result.Error, Is.Not.Empty);
    }

    [Test]
    public void Create_EmptyPath_ReturnsFailure()
    {
        var result = SqliteStore.Create(string.Empty);

        Assert.That(result.IsFailure, Is.True);
        Assert.That(result.Error, Is.Not.Empty);
    }
}
