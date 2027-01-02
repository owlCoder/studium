using Infrastructure.Demo;
using Infrastructure.Persistence;
using NUnit.Framework;

namespace Tests.Persistence;

/// <summary>
/// ST-004 i ST-005 (tim 5): Tim5Database otvara bazu, pravi tabele i praznu bazu puni početnim podacima.
/// Svaki test radi nad svojim privremenim fajlom.
/// </summary>
[TestFixture]
public sealed class Tim5DatabaseTests
{
    private string _path = string.Empty;

    [SetUp]
    public void SetUp()
    {
        _path = Path.Combine(Path.GetTempPath(), $"studium-tim5-test-{Guid.NewGuid():N}.db");
    }

    [TearDown]
    public void TearDown()
    {
        if (File.Exists(_path))
        {
            File.Delete(_path);
        }
    }

    [Test]
    public async Task OpenAsync_NewFile_CreatesDatabaseWithInitialData()
    {
        // Act
        var result = await Tim5Database.OpenAsync(_path);

        // Assert
        Assert.That(result.IsSuccess, Is.True, result.Error);
        if (result.Value is not SqliteStore store)
        {
            Assert.Fail(result.Error);
            return;
        }

        var years = await new SqliteAcademicYearRepository(store).ListAsync();
        Assert.That(years.Select(y => y.Label), Is.EqualTo(new[] { InitialAcademicData.PreviousYearLabel }));
        Assert.That(await new SqliteCourseOfferingRepository(store)
            .ListByYearAsync(InitialAcademicData.PreviousYearId), Has.Count.EqualTo(2));
    }

    [Test]
    public async Task OpenAsync_CalledAgain_DoesNotDuplicateInitialData()
    {
        // Arrange: prvo pokretanje
        await Tim5Database.OpenAsync(_path);

        // Act: ponovno pokretanje nad istim fajlom
        var result = await Tim5Database.OpenAsync(_path);

        // Assert
        Assert.That(result.IsSuccess, Is.True, result.Error);
        if (result.Value is not SqliteStore store)
        {
            Assert.Fail(result.Error);
            return;
        }

        Assert.That(await new SqliteAcademicYearRepository(store).ListAsync(), Has.Count.EqualTo(1));
        Assert.That(await new SqliteCourseOfferingRepository(store)
            .ListByYearAsync(InitialAcademicData.PreviousYearId), Has.Count.EqualTo(2));
        Assert.That(await new SqliteTeachingAssignmentRepository(store)
            .ListActiveByOfferingAsync(InitialAcademicData.ErsPreviousOfferingId), Has.Count.EqualTo(1));
    }

    [Test]
    public async Task OpenAsync_EmptyPath_ReturnsFailureWithMessage()
    {
        // Act
        var result = await Tim5Database.OpenAsync("   ");

        // Assert
        Assert.That(result.IsFailure, Is.True);
        Assert.That(result.Error, Is.Not.Empty);
    }
}
