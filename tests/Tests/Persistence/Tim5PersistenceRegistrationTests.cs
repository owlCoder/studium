using Api.Academic;
using Application.Academic;
using Application.Staff;
using Domain.Courses;
using Infrastructure.Persistence;
using Microsoft.Extensions.DependencyInjection;
using NUnit.Framework;

namespace Tests.Persistence;

[TestFixture]
public sealed class Tim5PersistenceRegistrationTests
{
    private string _directory = string.Empty;

    [SetUp]
    public void SetUp()
    {
        _directory = Path.Combine(
            Path.GetTempPath(), Guid.NewGuid().ToString());

        Directory.CreateDirectory(_directory);
    }

    [TearDown]
    public void TearDown()
    {
        if (Directory.Exists(_directory))
        {
            Directory.Delete(_directory, recursive: true);
        }
    }

    [Test]
    public void Registration_UsesSqliteRepositories()
    {
        var path = Path.Combine(_directory, "studium.db");

        var result = SqliteStore.Create(path);

        Assert.That(result.IsSuccess, Is.True, result.Error);

        var services = new ServiceCollection();

        services.AddTim5Persistence(result.Value!);

        using var provider = services.BuildServiceProvider();

        Assert.That(
            provider.GetRequiredService<IAcademicYearRepository>(),
            Is.TypeOf<SqliteAcademicYearRepository>());

        Assert.That(
            provider.GetRequiredService<ICourseOfferingRepository>(),
            Is.TypeOf<SqliteCourseOfferingRepository>());

        Assert.That(
            provider.GetRequiredService<ITeachingAssignmentRepository>(),
            Is.TypeOf<SqliteTeachingAssignmentRepository>());

        var offerings =
            provider.GetRequiredService<ICourseOfferingRepository>();

        Assert.That(
            provider.GetRequiredService<IOfferingStatusReader>(),
            Is.SameAs(offerings));

        Assert.That(
            provider.GetRequiredService<ICourseOfferingLookup>(),
            Is.SameAs(offerings));

        Assert.That(
            provider.GetRequiredService<IOfferingStateReader>(),
            Is.SameAs(offerings));
    }
}
