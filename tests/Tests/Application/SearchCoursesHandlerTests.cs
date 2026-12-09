using Application.Courses;
using Domain.Courses;
using Moq;
using NUnit.Framework;

namespace Tests.Application;

[TestFixture]
public sealed class SearchCoursesHandlerTests
{
    private static Course CourseOf(string code, string name) =>
        new(Guid.NewGuid(), code, name);

    private static (SearchCoursesHandler Handler, Mock<ICourseReader> Reader) Create(
        params Course[] courses)
    {
        IReadOnlyList<Course> list = courses;

        var reader = new Mock<ICourseReader>();
        reader.Setup(x => x.ListAsync(It.IsAny<CancellationToken>()))
            .ReturnsAsync(list);

        return (new SearchCoursesHandler(reader.Object), reader);
    }

    private static async Task<IReadOnlyList<CourseSearchResult>> SearchAsync(
        SearchCoursesHandler handler, string? query)
    {
        var result = await handler.HandleAsync(query);

        Assert.That(result.IsSuccess, Is.True, result.Error);
        return result.Value!;
    }

    [Test]
    public async Task HandleAsync_FindsCourseByCode_IgnoringCase()
    {
        var (handler, reader) = Create(
            CourseOf("ERS", "Razvoj softvera"),
            CourseOf("OIB", "Bezbednost"));

        var result = await SearchAsync(handler, "ers");

        Assert.That(result.Select(x => x.Code), Is.EqualTo(new[] { "ERS" }));
        reader.Verify(x => x.ListAsync(It.IsAny<CancellationToken>()), Times.Once);
    }

    [Test]
    public async Task HandleAsync_FindsCourseByPartOfName_IgnoringCase()
    {
        var (handler, _) = Create(
            CourseOf("ERS", "Elementi razvoja softvera"),
            CourseOf("OIB", "Osnove informacione bezbednosti"));

        var result = await SearchAsync(handler, "BEZB");

        Assert.That(result.Select(x => x.Code), Is.EqualTo(new[] { "OIB" }));
    }

    [Test]
    public async Task HandleAsync_IgnoresSpacesAroundQuery()
    {
        var (handler, _) = Create(CourseOf("ERS", "Razvoj softvera"));

        var result = await SearchAsync(handler, "  ers  ");

        Assert.That(result, Has.Count.EqualTo(1));
    }

    [TestCase(null)]
    [TestCase("")]
    [TestCase("   ")]
    public async Task HandleAsync_ReturnsAllCourses_WhenQueryIsBlank(string? query)
    {
        var (handler, _) = Create(
            CourseOf("OIB", "Bezbednost"),
            CourseOf("ERS", "Razvoj softvera"));

        var result = await SearchAsync(handler, query);

        Assert.That(result, Has.Count.EqualTo(2));
    }

    [Test]
    public async Task HandleAsync_Succeeds_WithEmptyList_WhenNothingMatches()
    {
        var (handler, _) = Create(CourseOf("ERS", "Razvoj softvera"));

        var result = await handler.HandleAsync("nepostojeci");

        Assert.That(result.IsSuccess, Is.True);
        Assert.That(result.Value, Is.Empty);
    }

    [Test]
    public async Task HandleAsync_Succeeds_WithEmptyList_WhenCatalogIsEmpty()
    {
        var (handler, _) = Create();

        var result = await handler.HandleAsync(null);

        Assert.That(result.IsSuccess, Is.True);
        Assert.That(result.Value, Is.Empty);
    }

    [Test]
    public async Task HandleAsync_SortsResultsByCourseCode()
    {
        var (handler, _) = Create(
            CourseOf("OIB", "Bezbednost"),
            CourseOf("ERS", "Razvoj softvera"));

        var result = await SearchAsync(handler, null);

        Assert.That(result.Select(x => x.Code), Is.EqualTo(new[] { "ERS", "OIB" }));
    }

    [Test]
    public async Task HandleAsync_ReturnsIdCodeNameDescriptionAndActivity()
    {
        var id = Guid.NewGuid();
        var (handler, _) = Create(new Course(id, "ERS", "Razvoj softvera", "Opis predmeta"));

        var result = await SearchAsync(handler, "ers");

        Assert.Multiple(() =>
        {
            Assert.That(result[0].Id, Is.EqualTo(id));
            Assert.That(result[0].Code, Is.EqualTo("ERS"));
            Assert.That(result[0].Name, Is.EqualTo("Razvoj softvera"));
            Assert.That(result[0].Description, Is.EqualTo("Opis predmeta"));
            Assert.That(result[0].IsActive, Is.True);
        });
    }

    [Test]
    public async Task HandleAsync_ReturnsDeactivatedCourse_MarkedAsInactive()
    {
        var (handler, _) = Create(
            new Course(Guid.NewGuid(), "ERS", "Razvoj softvera", "") { IsActive = false });

        var result = await SearchAsync(handler, "ers");

        Assert.That(result, Has.Count.EqualTo(1));
        Assert.That(result[0].IsActive, Is.False);
    }

    [Test]
    public async Task HandleAsync_AcceptsQueryOfMaximumLength()
    {
        var (handler, _) = Create(CourseOf("ERS", "Razvoj softvera"));
        var query = new string('a', SearchCoursesHandler.MaxQueryLength);

        var result = await handler.HandleAsync(query);

        Assert.That(result.IsSuccess, Is.True);
    }

    [Test]
    public async Task HandleAsync_MeasuresQueryLength_AfterTrimming()
    {
        var (handler, _) = Create(CourseOf("ERS", "Razvoj softvera"));
        var query = "   " + new string('a', SearchCoursesHandler.MaxQueryLength) + "  ";

        var result = await handler.HandleAsync(query);

        Assert.That(result.IsSuccess, Is.True);
    }

    [Test]
    public async Task HandleAsync_Fails_WhenQueryIsTooLong_WithoutCallingReader()
    {
        var (handler, reader) = Create(CourseOf("ERS", "Razvoj softvera"));
        var query = new string('a', SearchCoursesHandler.MaxQueryLength + 1);

        var result = await handler.HandleAsync(query);

        Assert.That(result.IsFailure, Is.True);
        Assert.That(result.Error, Is.EqualTo(CourseErrorCodes.QueryTooLong));
        Assert.That(result.Value, Is.Empty);
        reader.Verify(x => x.ListAsync(It.IsAny<CancellationToken>()), Times.Never);
    }

    [Test]
    public async Task HandleAsync_Fails_WhenReaderThrows()
    {
        var reader = new Mock<ICourseReader>();
        reader.Setup(x => x.ListAsync(It.IsAny<CancellationToken>()))
            .ThrowsAsync(new InvalidOperationException("Izvor podataka nije dostupan."));

        var result = await new SearchCoursesHandler(reader.Object).HandleAsync("ers");

        Assert.That(result.IsFailure, Is.True);
        Assert.That(result.Error, Is.EqualTo(CourseErrorCodes.CoursesUnavailable));
        Assert.That(result.Value, Is.Empty);
    }

    [Test]
    public async Task HandleAsync_Fails_WhenRequestIsCancelled()
    {
        var reader = new Mock<ICourseReader>();
        reader.Setup(x => x.ListAsync(It.IsAny<CancellationToken>()))
            .ThrowsAsync(new OperationCanceledException());
        using var source = new CancellationTokenSource();
        source.Cancel();

        var result = await new SearchCoursesHandler(reader.Object)
            .HandleAsync("ers", source.Token);

        Assert.That(result.IsFailure, Is.True);
        Assert.That(result.Error, Is.EqualTo(CourseErrorCodes.RequestCancelled));
    }

    [Test]
    public async Task HandleAsync_ReturnsAllMatchingCourses()
    {
        var (handler, _) = Create(
            CourseOf("ERS", "Razvoj softvera"),
            CourseOf("PRS", "Razvoj sistema"),
            CourseOf("OIB", "Bezbednost"));

        var result = await SearchAsync(handler, "razvoj");

        Assert.That(result.Select(x => x.Code), Is.EqualTo(new[] { "ERS", "PRS" }));
    }

    [Test]
    public async Task HandleAsync_ReturnsActiveAndDeactivatedCourses_Together()
    {
        var (handler, _) = Create(
            new Course(Guid.NewGuid(), "ERS", "Razvoj softvera", ""),
            new Course(Guid.NewGuid(), "BP", "Razvoj baza", "") { IsActive = false });

        var result = await SearchAsync(handler, "razvoj");

        Assert.That(result, Has.Count.EqualTo(2));
        Assert.That(result.Single(x => x.Code == "BP").IsActive, Is.False);
        Assert.That(result.Single(x => x.Code == "ERS").IsActive, Is.True);
    }

    [Test]
    public async Task HandleAsync_PassesCancellationToken_ToReader()
    {
        var (handler, reader) = Create(CourseOf("ERS", "Razvoj softvera"));
        using var source = new CancellationTokenSource();

        await handler.HandleAsync("ers", source.Token);

        reader.Verify(x => x.ListAsync(source.Token), Times.Once);
    }

    [Test]
    public async Task HandleAsync_TreatsCancellationWithoutCancelledToken_AsUnavailable()
    {
        var reader = new Mock<ICourseReader>();
        reader.Setup(x => x.ListAsync(It.IsAny<CancellationToken>()))
            .ThrowsAsync(new OperationCanceledException());

        var result = await new SearchCoursesHandler(reader.Object).HandleAsync("ers");

        Assert.That(result.IsFailure, Is.True);
        Assert.That(result.Error, Is.EqualTo(CourseErrorCodes.CoursesUnavailable));
        Assert.That(result.Value, Is.Empty);
    }
}
