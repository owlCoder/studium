using Application.Access;
using Application.Courses;
using Application.Search;
using Domain.Courses;
using Domain.Search;
using Infrastructure.Search;
using Moq;
using NUnit.Framework;

namespace Tests.Infrastructure;

/// <summary>
/// US-12: izvođenje predmeta se pronalazi po nazivu ili opisu, bez obzira na velika i mala slova.
/// </summary>
[TestFixture]
public sealed class OfferingSearchSourceTests
{
    private static readonly Guid Ers = Guid.NewGuid();
    private static readonly Guid Oib = Guid.NewGuid();

    private static (OfferingSearchSource Source, Mock<ICourseReader> Reader) Create()
    {
        var inactive = new Course(Guid.NewGuid(), "STARI", "Stari predmet o softveru", "Više se ne izvodi");
        inactive.IsActive = false;
        IReadOnlyList<Course> courses = new[]
        {
            new Course(Ers, "ERS", "Elementi razvoja softvera", "Clean architecture i SOLID"),
            new Course(Oib, "OIB", "Osnove informacione bezbednosti", "Kriptografija i mreže"),
            inactive
        };
        var reader = new Mock<ICourseReader>();
        reader.Setup(r => r.ListAsync(It.IsAny<CancellationToken>())).ReturnsAsync(courses);
        return (new OfferingSearchSource(reader.Object), reader);
    }

    [Test]
    public async Task SearchAsync_FindsOfferingByName_IgnoringCase()
    {
        var (source, _) = Create();

        var result = await source.SearchAsync("ELEMENTI", null);

        Assert.Multiple(() =>
        {
            Assert.That(result.Single().Id, Is.EqualTo(Ers));
            Assert.That(result.Single().Type, Is.EqualTo(ContentType.CourseOffering));
        });
    }

    [Test]
    public async Task SearchAsync_FindsOfferingByDescription()
    {
        var (source, _) = Create();

        var result = await source.SearchAsync("kriptografija", null);

        Assert.That(result.Single().Id, Is.EqualTo(Oib));
    }

    [Test]
    public async Task SearchAsync_InactiveCourse_IsWithdrawn()
    {
        var (source, _) = Create();

        var result = await source.SearchAsync("softver", null);

        var stari = result.Single(i => i.Title.StartsWith("STARI"));
        Assert.That(stari.State, Is.EqualTo(ContentState.Withdrawn));
    }

    [Test]
    public async Task SearchAsync_EmptyText_ReturnsNothingWithoutReading()
    {
        var (source, reader) = Create();

        var result = await source.SearchAsync("   ", null);

        Assert.That(result, Is.Empty);
        reader.Verify(r => r.ListAsync(It.IsAny<CancellationToken>()), Times.Never);
    }

    [Test]
    public async Task Result_LinksToOfferingPage()
    {
        var (source, _) = Create();

        var item = (await source.SearchAsync("elementi", null)).Single();
        var dto = SearchResultDto.FromItem(item, "elementi");

        Assert.That(dto.Link, Is.EqualTo($"/offerings/{Ers}"));
    }
}
