using Application.Access;
using Application.Assignments;
using Domain.Assignments;
using Domain.Results;
using Infrastructure.Assignments;
using Infrastructure.Repositories;
using Moq;
using NUnit.Framework;

namespace Tests.Application.Assignments;

[TestFixture]
public sealed class AssignmentDraftHandlerTests
{
    private InMemoryAssignmentDraftWriter _store = null!;
    private Guid _id;
    private Guid _offering;
    private Guid _teacher;
    private Assignment _original = null!;
    private AssignmentDraftHandler _handler = null!;

    [SetUp]
    public async Task SetUp()
    {
        _store = new();
        _offering = Guid.NewGuid();
        _teacher = Guid.NewGuid();
        var created = await new CreateAssignmentHandler(Access(UserRole.Teacher, _offering), _store)
            .HandleAsync(new(_offering, "Prvi naziv", "Prvi opis", "Prvo uputstvo", DateTimeOffset.UtcNow.AddDays(1)));
        Assert.That(created.IsSuccess, Is.True);
        _id = created.Value!;
        _original = _store.FindById(_id)!;
        _handler = Handler(Access(UserRole.Teacher, _offering));
    }

    private IAssignmentCreationAccess Access(UserRole? role, Guid assignedOffering) => new AssignmentCreationAccess(
        role is null ? null : new UserContext(_teacher, role.Value!),
        new InMemoryOfferingAccessReader(new[] { (_teacher, assignedOffering) }));

    private AssignmentDraftHandler Handler(IAssignmentCreationAccess access, IAssignmentDraftEditor? editor = null) =>
        new(_store, access, editor ?? _store);

    private void AssertUnchanged()
    {
        var current = _store.FindById(_id);
        Assert.That(current, Is.SameAs(_original));
        Assert.Multiple(() =>
        {
            Assert.That(current!.Title, Is.EqualTo("Prvi naziv"));
            Assert.That(current.Description, Is.EqualTo("Prvi opis"));
            Assert.That(current.Instructions, Is.EqualTo("Prvo uputstvo"));
            Assert.That(current.Deadline, Is.EqualTo(_original.Deadline));
            Assert.That(current.Status, Is.EqualTo(AssignmentStatus.Draft));
        });
    }

    [Test]
    public async Task UpdateAndReopen_KeepsIdentityOfferingAndDraftStatus()
    {
        var deadline = DateTimeOffset.Parse("2020-01-01T00:00:00+00:00");
        var result = await _handler.UpdateAsync(_offering, _id, new("Novi naziv", "Novi opis", "Novo uputstvo", deadline));
        var reopened = await _handler.GetAsync(_offering, _id);

        Assert.That(result.IsSuccess, Is.True);
        Assert.That(reopened.IsSuccess, Is.True);
        Assert.That(reopened.Value!, Is.EqualTo(result.Value!));
        Assert.Multiple(() =>
        {
            Assert.That(reopened.Value!.Id, Is.EqualTo(_id));
            Assert.That(reopened.Value!.CourseOfferingId, Is.EqualTo(_offering));
            Assert.That(reopened.Value!.Status, Is.EqualTo(AssignmentStatus.Draft));
            Assert.That(reopened.Value!.Title, Is.EqualTo("Novi naziv"));
            Assert.That(reopened.Value!.Description, Is.EqualTo("Novi opis"));
            Assert.That(reopened.Value!.Instructions, Is.EqualTo("Novo uputstvo"));
            Assert.That(reopened.Value!.Deadline, Is.EqualTo(deadline));
            Assert.That(_original.Title, Is.EqualTo("Prvi naziv"));
        });
    }

    [Test]
    public async Task Update_CanClearOptionalFieldsAndDeadline()
    {
        var result = await _handler.UpdateAsync(_offering, _id, new("Samo naziv", null, null, null));
        Assert.That(result.IsSuccess, Is.True);
        var reopened = (await _handler.GetAsync(_offering, _id)).Value!;
        Assert.That(reopened.Description, Is.Null);
        Assert.That(reopened.Instructions, Is.Null);
        Assert.That(reopened.Deadline, Is.Null);
    }

    [TestCase(UserRole.Student, true)]
    [TestCase(UserRole.Assistant, true)]
    [TestCase(UserRole.Administrator, true)]
    [TestCase(UserRole.Teacher, false)]
    [TestCase(null, true)]
    public async Task UnauthorizedUser_CannotReadOrEdit(UserRole? role, bool assigned)
    {
        var handler = Handler(Access(role, assigned ? _offering : Guid.NewGuid()));
        var read = await handler.GetAsync(_offering, _id);
        var update = await handler.UpdateAsync(_offering, _id, new("Tajni naziv", null, null, null));

        Assert.That(read.Error!.Code, Is.EqualTo("AssignmentDraftNotFound"));
        Assert.That(read.Value!, Is.Null);
        Assert.That(update.Error!.Code, Is.EqualTo("AssignmentDraftNotFound"));
        AssertUnchanged();
    }

    [TestCase(null)]
    [TestCase("")]
    [TestCase(" \t")]
    public async Task InvalidTitle_LeavesAllSavedFieldsUnchanged(string? title)
    {
        var result = await _handler.UpdateAsync(_offering, _id, new(title, "Promena", null, null));
        Assert.That(result.Error!.Code, Is.EqualTo("MissingAssignmentTitle"));
        AssertUnchanged();
    }

    [Test]
    public async Task MissingCommand_DoesNotChangeDraft()
    {
        var result = await _handler.UpdateAsync(_offering, _id, null);
        Assert.That(result.Error!.Code, Is.EqualTo("MissingCommand"));
        AssertUnchanged();
    }

    [Test]
    public async Task WrongOfferingMissingAndEmptyIds_DoNotAllowReadOrWrite()
    {
        foreach (var (offering, id) in new[] { (Guid.NewGuid(), _id), (_offering, Guid.NewGuid()),
                     (Guid.Empty, _id), (_offering, Guid.Empty) })
        {
            Assert.That((await _handler.GetAsync(offering, id)).Error!.Code, Is.EqualTo("AssignmentDraftNotFound"));
            Assert.That((await _handler.UpdateAsync(offering, id, new("Promena", null, null, null))).Error!.Code,
                Is.EqualTo("AssignmentDraftNotFound"));
        }
        AssertUnchanged();
    }

    [Test]
    public async Task PublishedAssignment_CannotBeEditedAsDraft()
    {
        Assert.That(_original.Publish(), Is.Null);
        var result = await _handler.UpdateAsync(_offering, _id, new("Promena", null, null, null));
        Assert.That(result.Error!.Code, Is.EqualTo("AssignmentDraftNotFound"));
        Assert.That((await _handler.GetAsync(_offering, _id)).IsSuccess, Is.False);
        Assert.That(_store.FindById(_id), Is.SameAs(_original));
        Assert.That(_original.Status, Is.EqualTo(AssignmentStatus.Published));
        Assert.That(_original.Title, Is.EqualTo("Prvi naziv"));
    }

    [TestCase(true)]
    [TestCase(false)]
    public async Task Cancellation_BeforeReadOrDuringAccess_DoesNotChangeDraft(bool before)
    {
        using var cancellation = new CancellationTokenSource();
        var access = new Mock<IAssignmentCreationAccess>();
        access.Setup(x => x.CanCreateAsync(_offering, cancellation.Token))
            .Callback(() => cancellation.Cancel()).ReturnsAsync(true);
        if (before)
            cancellation.Cancel();

        var result = await Handler(access.Object).UpdateAsync(_offering, _id,
            new("Promena", null, null, null), cancellation.Token);
        Assert.That(result.Error!.Code, Is.EqualTo("AssignmentDraftCanceled"));
        AssertUnchanged();
    }

    [Test]
    public async Task FailedSave_ReturnsFailureAndLeavesOriginalIntact()
    {
        var editor = new Mock<IAssignmentDraftEditor>();
        editor.Setup(x => x.ReplaceAsync(_original, It.IsAny<Assignment>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(Result.Failure(new("DraftWriteFailed", "Čuvanje nije uspelo.")));

        var result = await Handler(Access(UserRole.Teacher, _offering), editor.Object)
            .UpdateAsync(_offering, _id, new("Promena", null, null, null));

        Assert.That(result.Error!.Code, Is.EqualTo("DraftWriteFailed"));
        AssertUnchanged();
    }

    [Test]
    public async Task StaleEdit_DoesNotOverwriteNewerSavedDraft()
    {
        var first = Assignment.CreateDraft(_id, _offering, "Prva izmena", null, null, null).Value!;
        var second = Assignment.CreateDraft(_id, _offering, "Zastarela izmena", null, null, null).Value!;
        Assert.That((await _store.ReplaceAsync(_original, first)).IsSuccess, Is.True);
        var stale = await _store.ReplaceAsync(_original, second);
        Assert.That(stale.Error!.Code, Is.EqualTo("AssignmentDraftConflict"));
        Assert.That(_store.FindById(_id), Is.SameAs(first));
    }

    [Test]
    public async Task Storage_RejectsCancellationIdentityChangeOfferingChangeAndPublishedReplacement()
    {
        var valid = Assignment.CreateDraft(_id, _offering, "Promena", null, null, null).Value!;
        Assert.That((await _store.ReplaceAsync(_original, valid, new CancellationToken(true))).Error!.Code,
            Is.EqualTo("AssignmentDraftCanceled"));
        var published = Assignment.CreateDraft(_id, _offering, "Naziv", "Opis", "Uputstvo", DateTimeOffset.UtcNow).Value!;
        published.Publish();
        foreach (var replacement in new[] {
            Assignment.CreateDraft(Guid.NewGuid(), _offering, "Naziv", null, null, null).Value!,
            Assignment.CreateDraft(_id, Guid.NewGuid(), "Naziv", null, null, null).Value!, published })
        {
            Assert.That((await _store.ReplaceAsync(_original, replacement)).Error!.Code,
                Is.EqualTo("AssignmentDraftConflict"));
        }
        AssertUnchanged();
    }
}
