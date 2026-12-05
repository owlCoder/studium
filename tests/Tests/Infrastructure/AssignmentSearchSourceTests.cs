using Application.Access;
using Application.Search;
using Domain.Assignments;
using Domain.Search;
using Infrastructure.Search;
using Moq;
using NUnit.Framework;

namespace Tests.Infrastructure;

/// <summary>
/// US-13: zadatak se pronalazi po nazivu ili opisu, a njegovo stanje
/// (nacrt ili objavljen) prenosi se u rezultat.
/// </summary>
[TestFixture]
public sealed class AssignmentSearchSourceTests
{
    private static readonly Guid Ers = Guid.NewGuid();
    private static readonly Guid Oib = Guid.NewGuid();
    private static readonly Guid PublishedId = Guid.NewGuid();
    private static readonly Guid DraftId = Guid.NewGuid();
    private static readonly Guid OtherId = Guid.NewGuid();

    private static (AssignmentSearchSource Source, Mock<IAssignmentListReader> Reader) Create()
    {
        var published = Assignment.CreateDraft(
            PublishedId, Ers, "Domaći zadatak 1", "Projektovanje po SOLID principima",
            "Predati ZIP", DateTimeOffset.UtcNow.AddDays(7)).Value!;
        published.Publish();
        var draft = Assignment.CreateDraft(
            DraftId, Ers, "Priprema za kolokvijum", null, null, null).Value!;
        var other = Assignment.CreateDraft(
            OtherId, Oib, "Kriptografski zadatak", "Šifrovanje poruka", null, null).Value!;

        IReadOnlyList<Assignment> assignments = new[] { published, draft, other };
        var reader = new Mock<IAssignmentListReader>();
        reader.Setup(r => r.ListAsync(It.IsAny<CancellationToken>())).ReturnsAsync(assignments);
        return (new AssignmentSearchSource(reader.Object), reader);
    }

    [Test]
    public async Task SearchAsync_FindsAssignmentByTitle_IgnoringCase()
    {
        var (source, _) = Create();

        var result = await source.SearchAsync("DOMAĆI", null);

        Assert.Multiple(() =>
        {
            Assert.That(result.Single().Id, Is.EqualTo(PublishedId));
            Assert.That(result.Single().Type, Is.EqualTo(ContentType.Assignment));
        });
    }

    [Test]
    public async Task SearchAsync_FindsAssignmentByDescription()
    {
        var (source, _) = Create();

        var result = await source.SearchAsync("solid", null);

        Assert.That(result.Single().Id, Is.EqualTo(PublishedId));
    }

    [Test]
    public async Task SearchAsync_PublishedAndDraft_KeepTheirState()
    {
        var (source, _) = Create();

        var result = await source.SearchAsync("zadatak", Ers);
        var kolokvijum = (await source.SearchAsync("kolokvijum", null)).Single();

        Assert.Multiple(() =>
        {
            Assert.That(result.Single().State, Is.EqualTo(ContentState.Published));
            Assert.That(kolokvijum.State, Is.EqualTo(ContentState.Draft));
        });
    }

    [Test]
    public async Task SearchAsync_WithOffering_ReturnsOnlyThatOffering()
    {
        var (source, _) = Create();

        var result = await source.SearchAsync("zadatak", Oib);

        Assert.That(result.Single().Id, Is.EqualTo(OtherId));
    }

    [Test]
    public async Task SearchAsync_EmptyText_ReturnsNothingWithoutReading()
    {
        var (source, reader) = Create();

        var result = await source.SearchAsync("  ", null);

        Assert.That(result, Is.Empty);
        reader.Verify(r => r.ListAsync(It.IsAny<CancellationToken>()), Times.Never);
    }

    [Test]
    public async Task SearchAsync_NoMatch_ReturnsEmpty()
    {
        var (source, _) = Create();

        var result = await source.SearchAsync("nepostojeći", null);

        Assert.That(result, Is.Empty);
    }

    [Test]
    public async Task Result_LinksToAssignmentPage()
    {
        var (source, _) = Create();

        var item = (await source.SearchAsync("domaći", null)).Single();
        var dto = SearchResultDto.FromItem(item, "domaći");

        Assert.That(dto.Link, Is.EqualTo($"/assignments/{PublishedId}"));
    }
}
