using Application.Content;
using Application.ContentAudience;
using Domain.Entities;
using Infrastructure;
using NUnit.Framework;

namespace Tests.Application;

/* Priča LP: vidljivost sadržaja po aktivnom članstvu */

[TestFixture]
public class ContentVisibilityTests
{
    private static readonly Guid Student = Guid.NewGuid();
    private static readonly Guid G1 = Guid.NewGuid();
    private static readonly Guid G2 = Guid.NewGuid();
    private static readonly DateTime Start = new(2026, 9, 1);

    private InMemoryAudienceStore _audiences = null!;
    private InMemoryGroupMembershipRepository _memberships = null!;
    private ContentVisibilityService _service = null!;

    [SetUp]
    public void SetUp()
    {
        _audiences = new InMemoryAudienceStore();
        _memberships = new InMemoryGroupMembershipRepository();
        _service = new ContentVisibilityService(_audiences, _memberships);
    }

    private static ContentTargetAudience NewAudience(Guid contentId, bool wholeExecution, params Guid[] groups)
    {
        var created = ContentTargetAudience.Create(contentId, wholeExecution, groups.ToList());

        Assert.That(created.IsSuccess, Is.True);
        return created.Value!;
    }

    private async Task<Guid> ContentForGroupsAsync(params Guid[] groups)
    {
        var contentId = Guid.NewGuid();
        await _audiences.AddOrUpdateAsync(NewAudience(contentId, false, groups), CancellationToken.None);
        return contentId;
    }

    private async Task JoinAsync(Guid group)
    {
        var added = await _memberships.AddAsync(
            new GroupMembership { Id = Guid.NewGuid(), GroupId = group, StudentId = Student, StartDate = Start },
            CancellationToken.None);

        Assert.That(added.IsSuccess, Is.True);
    }

    [Test]
    public async Task ContentWithoutAudience_IsVisibleToEveryone()
    {
        var visible = await _service.IsVisibleToStudentAsync(Guid.NewGuid(), Student, CancellationToken.None);

        Assert.That(visible, Is.True);
    }

    [Test]
    public async Task ContentForWholeExecution_IsVisibleEvenToStudentWithoutGroups()
    {
        var contentId = Guid.NewGuid();
        await _audiences.AddOrUpdateAsync(NewAudience(contentId, true), CancellationToken.None);

        Assert.That(await _service.IsVisibleToStudentAsync(contentId, Student, CancellationToken.None), Is.True);
    }

    [Test]
    public async Task ContentForGroups_IsVisibleToActiveMember_AndHiddenFromOthers()
    {
        var contentId = await ContentForGroupsAsync(G1);

        Assert.That(await _service.IsVisibleToStudentAsync(contentId, Student, CancellationToken.None), Is.False);

        await JoinAsync(G1);

        Assert.That(await _service.IsVisibleToStudentAsync(contentId, Student, CancellationToken.None), Is.True);
        Assert.That(await _service.IsVisibleToStudentAsync(contentId, Guid.NewGuid(), CancellationToken.None), Is.False);
    }

    [Test]
    public async Task ContentForGroups_BecomesHiddenWhenMembershipEnds()
    {
        var contentId = await ContentForGroupsAsync(G1);
        await JoinAsync(G1);
        var membership = (await _memberships.GetActiveByStudentIdAsync(Student, CancellationToken.None)).Single();

        Assert.That(membership.Remove(Start.AddDays(30)).IsSuccess, Is.True);

        Assert.That(await _service.IsVisibleToStudentAsync(contentId, Student, CancellationToken.None), Is.False);
    }

    [Test]
    public async Task AfterGroupMove_ContentOfOldGroupIsHidden_AndContentOfNewGroupIsVisible()
    {
        var forOld = await ContentForGroupsAsync(G1);
        var forNew = await ContentForGroupsAsync(G2);
        await JoinAsync(G1);

        Assert.That(await _service.IsVisibleToStudentAsync(forOld, Student, CancellationToken.None), Is.True);
        Assert.That(await _service.IsVisibleToStudentAsync(forNew, Student, CancellationToken.None), Is.False);

        var moved = await _memberships.MoveAsync(
            G1, Student, Start.AddDays(30),
            new GroupMembership { Id = Guid.NewGuid(), GroupId = G2, StudentId = Student, StartDate = Start.AddDays(30) },
            CancellationToken.None);
        Assert.That(moved.IsSuccess, Is.True);

        Assert.That(await _service.IsVisibleToStudentAsync(forOld, Student, CancellationToken.None), Is.False);
        Assert.That(await _service.IsVisibleToStudentAsync(forNew, Student, CancellationToken.None), Is.True);
    }

    [Test]
    public async Task FilterVisible_KeepsOrder_AndRemovesHiddenContent()
    {
        var open = Guid.NewGuid();                         // bez publike
        var hidden = await ContentForGroupsAsync(G2);
        var visible = await ContentForGroupsAsync(G1);
        await JoinAsync(G1);

        var result = await _service.FilterVisibleAsync(new[] { hidden, visible, open }, Student, CancellationToken.None);

        Assert.That(result, Is.EqualTo(new[] { visible, open }));
    }

    [Test]
    public void IsVisible_Rule_IsPureAndDoesNotNeedStorage()
    {
        var groups = NewAudience(Guid.NewGuid(), false, G1, G2);
        var whole = NewAudience(Guid.NewGuid(), true);

        Assert.That(ContentVisibilityService.IsVisible(null, new Guid[0]), Is.True);
        Assert.That(ContentVisibilityService.IsVisible(whole, new Guid[0]), Is.True);
        Assert.That(ContentVisibilityService.IsVisible(groups, new[] { G2 }), Is.True);
        Assert.That(ContentVisibilityService.IsVisible(groups, new[] { Guid.NewGuid() }), Is.False);
        Assert.That(ContentVisibilityService.IsVisible(groups, new Guid[0]), Is.False);
    }

    [Test]
    public async Task StudentContentHandler_AppliesAudience_WhenVisibilityIsProvided()
    {
        var course = Guid.NewGuid();
        var general = new CourseContent(Guid.NewGuid(), course, "Opsti materijal");
        var forGroup = new CourseContent(Guid.NewGuid(), course, "Materijal za grupu 1");
        await _audiences.AddOrUpdateAsync(NewAudience(forGroup.Id, false, G1), CancellationToken.None);

        var reader = new FixedContentReader(general, forGroup);
        var withVisibility = new GetStudentContentHandler(reader, new NoLegacyGroupsReader(), _service);
        var withoutVisibility = new GetStudentContentHandler(reader, new NoLegacyGroupsReader());

        var beforeJoin = await withVisibility.Handle(new GetStudentContentQuery(Student, course), CancellationToken.None);
        await JoinAsync(G1);
        var afterJoin = await withVisibility.Handle(new GetStudentContentQuery(Student, course), CancellationToken.None);
        var legacy = await withoutVisibility.Handle(new GetStudentContentQuery(Guid.NewGuid(), course), CancellationToken.None);

        Assert.That(beforeJoin.Select(c => c.Id), Is.EqualTo(new[] { general.Id }));
        Assert.That(afterJoin.Select(c => c.Id), Is.EquivalentTo(new[] { general.Id, forGroup.Id }));
        // Bez servisa vidljivosti ponasanje je ostalo isto kao pre sprinta 2.
        Assert.That(legacy.Select(c => c.Id), Is.EquivalentTo(new[] { general.Id, forGroup.Id }));
    }
}