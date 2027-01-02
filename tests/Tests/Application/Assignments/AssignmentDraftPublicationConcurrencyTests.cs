using Application.Assignments;
using Domain.Assignments;
using Domain.Results;
using Infrastructure.Assignments;
using Moq;
using NUnit.Framework;

namespace Tests.Application.Assignments;

[TestFixture]
public sealed class AssignmentDraftPublicationConcurrencyTests
{
    [Test]
    public async Task SimultaneousPublicationAndEdit_NeverRevertsPublicationOrLosesSuccessfulEdit()
    {
        for (var attempt = 0; attempt < 50; attempt++)
        {
            var store = new InMemoryAssignmentDraftWriter();
            var draft = await Seed(store);
            var start = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
            var access = new Mock<IAssignmentPublicationAccess>();
            access.Setup(x => x.CanPublishAsync(draft.CourseOfferingId, It.IsAny<CancellationToken>())).ReturnsAsync(true);
            var publishing = Task.Run(async () =>
            {
                await start.Task;
                return await new PublishAssignmentHandler(store, access.Object).HandleAsync(draft.Id);
            });
            var editing = Task.Run(async () =>
            {
                await start.Task;
                return await Editor(store).UpdateAsync(draft.CourseOfferingId, draft.Id,
                    new("Novi naziv", "Novi opis", "Novo uputstvo", draft.Deadline));
            });
            start.SetResult();
            await Task.WhenAll(publishing, editing).WaitAsync(TimeSpan.FromSeconds(5));
            var publication = await publishing;
            var edit = await editing;
            var saved = store.FindById(draft.Id)!;
            Assert.That(publication.IsSuccess, Is.True);
            Assert.That(saved.Status, Is.EqualTo(AssignmentStatus.Published));
            Assert.That(saved.Title, Is.EqualTo(edit.IsSuccess ? "Novi naziv" : "Stari naziv"));
            Assert.That(saved.Description, Is.EqualTo(edit.IsSuccess ? "Novi opis" : "Opis"));
        }
    }

    [Test]
    public async Task EditSavedWhilePublicationWaits_PublishesLatestDataWithoutOverwritingEdit()
    {
        var store = new InMemoryAssignmentDraftWriter();
        var draft = await Seed(store);
        var reached = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        var resume = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        var publicationAccess = new Mock<IAssignmentPublicationAccess>();
        publicationAccess.Setup(x => x.CanPublishAsync(draft.CourseOfferingId, It.IsAny<CancellationToken>()))
            .Returns(async () => { reached.SetResult(); await resume.Task; return true; });

        var publishing = new PublishAssignmentHandler(store, publicationAccess.Object).HandleAsync(draft.Id);
        await reached.Task.WaitAsync(TimeSpan.FromSeconds(5));
        var edit = await Editor(store).UpdateAsync(draft.CourseOfferingId, draft.Id,
            new("Novi naziv", "Novi opis", "Novo uputstvo", draft.Deadline));
        resume.SetResult();
        var publication = await publishing.WaitAsync(TimeSpan.FromSeconds(5));

        Assert.That(edit.IsSuccess, Is.True);
        Assert.That(publication.IsSuccess, Is.True);
        var saved = store.FindById(draft.Id)!;
        Assert.That(saved.Status, Is.EqualTo(AssignmentStatus.Published));
        Assert.That(saved.Title, Is.EqualTo("Novi naziv"));
        Assert.That(saved.Description, Is.EqualTo("Novi opis"));
    }

    [Test]
    public async Task PublicationBeforePendingEditCommit_RejectsEditAndKeepsPublishedData()
    {
        var store = new InMemoryAssignmentDraftWriter();
        var draft = await Seed(store);
        var reached = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        var resume = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        var delayedEditor = new Mock<IAssignmentDraftEditor>();
        delayedEditor.Setup(x => x.ReplaceAsync(It.IsAny<Assignment>(), It.IsAny<Assignment>(), It.IsAny<CancellationToken>()))
            .Returns(async (Assignment expected, Assignment replacement, CancellationToken ct) =>
            {
                reached.SetResult();
                await resume.Task;
                return await store.ReplaceAsync(expected, replacement, ct);
            });
        var editing = Editor(store, delayedEditor.Object).UpdateAsync(draft.CourseOfferingId, draft.Id,
            new("Nedozvoljena promena", null, null, null));
        await reached.Task.WaitAsync(TimeSpan.FromSeconds(5));
        var publicationAccess = new Mock<IAssignmentPublicationAccess>();
        publicationAccess.Setup(x => x.CanPublishAsync(draft.CourseOfferingId, It.IsAny<CancellationToken>())).ReturnsAsync(true);
        var publication = await new PublishAssignmentHandler(store, publicationAccess.Object).HandleAsync(draft.Id);
        resume.SetResult();
        var edit = await editing.WaitAsync(TimeSpan.FromSeconds(5));

        Assert.That(publication.IsSuccess, Is.True);
        Assert.That(edit.IsSuccess, Is.False);
        Assert.That(edit.Error!.Code, Is.EqualTo("AssignmentDraftConflict"));
        var saved = store.FindById(draft.Id)!;
        Assert.That(saved.Status, Is.EqualTo(AssignmentStatus.Published));
        Assert.That(saved.Title, Is.EqualTo("Stari naziv"));
        Assert.That(saved.Description, Is.EqualTo("Opis"));
    }

    [Test]
    public async Task EditClearsPublicationFieldsWhilePublicationWaits_PublicationValidatesLatestDraft()
    {
        var store = new InMemoryAssignmentDraftWriter();
        var draft = await Seed(store);
        var reached = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        var resume = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        var publicationAccess = new Mock<IAssignmentPublicationAccess>();
        publicationAccess.Setup(x => x.CanPublishAsync(draft.CourseOfferingId, It.IsAny<CancellationToken>()))
            .Returns(async () => { reached.SetResult(); await resume.Task; return true; });
        var publishing = new PublishAssignmentHandler(store, publicationAccess.Object).HandleAsync(draft.Id);
        await reached.Task.WaitAsync(TimeSpan.FromSeconds(5));
        var edit = await Editor(store).UpdateAsync(draft.CourseOfferingId, draft.Id, new("Samo naziv", null, null, null));
        resume.SetResult();
        var publication = await publishing.WaitAsync(TimeSpan.FromSeconds(5));

        Assert.That(edit.IsSuccess, Is.True);
        Assert.That(publication.IsSuccess, Is.False);
        var saved = store.FindById(draft.Id)!;
        Assert.That(saved.Status, Is.EqualTo(AssignmentStatus.Draft));
        Assert.That(saved.Title, Is.EqualTo("Samo naziv"));
        Assert.That(saved.Deadline, Is.Null);
    }

    private static AssignmentDraftHandler Editor(InMemoryAssignmentDraftWriter store, IAssignmentDraftEditor? editor = null)
    {
        var access = new Mock<IAssignmentCreationAccess>();
        access.Setup(x => x.CanCreateAsync(It.IsAny<Guid>(), It.IsAny<CancellationToken>())).ReturnsAsync(true);
        return new(store, access.Object, editor ?? store);
    }

    private static async Task<Assignment> Seed(InMemoryAssignmentDraftWriter store)
    {
        var id = Guid.NewGuid();
        var saved = await store.SaveAsync(id, new CreateAssignmentCommand(
            Guid.NewGuid(), "Stari naziv", "Opis", "Uputstvo", DateTimeOffset.UtcNow.AddDays(1)));
        Assert.That(saved.IsSuccess, Is.True);
        return store.FindById(id)!;
    }
}
