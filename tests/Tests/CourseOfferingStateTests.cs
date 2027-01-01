using Application.Access;
using Application.Academic;
using Domain.Academic;
using Infrastructure.Academic;
using NUnit.Framework;

namespace Tests;

public class CourseOfferingStateTests
{
    private static readonly UserContext Admin = new(Guid.NewGuid(), UserRole.Administrator);

    private InMemoryCourseOfferingRepository _repository = null!;
    private ChangeOfferingStateHandler _handler = null!;

    [SetUp]
    public void SetUp()
    {
        _repository = new InMemoryCourseOfferingRepository();
        _handler = new ChangeOfferingStateHandler(_repository);
    }

    private static CourseOffering NewOffering()
    {
        var created = CourseOffering.Create(Guid.NewGuid(), Guid.NewGuid(), Guid.NewGuid());
        Assert.That(created.IsSuccess, Is.True, created.Error);
        return created.Value!;
    }

    private async Task<CourseOffering> AddOfferingAsync()
    {
        var offering = NewOffering();
        Assert.That(await _repository.TryAddAsync(offering), Is.True);
        return offering;
    }

    [Test]
    public void ChangeState_InPreparationToActive_IsAllowed()
    {
        var offering = NewOffering();

        var result = offering.ChangeState(OfferingState.Active);

        Assert.That(result.IsSuccess, Is.True);
        Assert.That(offering.State, Is.EqualTo(OfferingState.Active));
    }

    [Test]
    public void ChangeState_InPreparationToCompleted_IsRejected()
    {
        var offering = NewOffering();

        var result = offering.ChangeState(OfferingState.Completed);

        Assert.That(result.IsFailure, Is.True);
        Assert.That(result.Error, Does.Contain("U pripremi").And.Contain("Završeno"));
        Assert.That(offering.State, Is.EqualTo(OfferingState.InPreparation));
    }

    [Test]
    public void ChangeState_ArchivedOffering_IsRejected()
    {
        var offering = NewOffering();
        offering.ChangeState(OfferingState.Active);
        offering.ChangeState(OfferingState.Completed);
        offering.Archive();

        var result = offering.ChangeState(OfferingState.Active);

        Assert.That(result.IsFailure, Is.True);
        Assert.That(result.Error, Is.EqualTo("Arhivirano izvođenje se ne može menjati."));
        Assert.That(offering.State, Is.EqualTo(OfferingState.Completed));
    }

    [Test]
    public async Task Handler_InPreparationToActive_ChangesStoredState()
    {
        var offering = await AddOfferingAsync();

        var result = await _handler.HandleAsync(
            new ChangeOfferingStateCommand(Admin, offering.Id, OfferingState.Active));

        Assert.That(result.IsSuccess, Is.True, result.Error);
        var stored = (await _repository.ListByIdAsync(offering.Id)).Single();
        Assert.That(stored.State, Is.EqualTo(OfferingState.Active));
    }

    [Test]
    public async Task Handler_ActiveToCompleted_ChangesStoredState()
    {
        var offering = await AddOfferingAsync();
        await _handler.HandleAsync(new ChangeOfferingStateCommand(Admin, offering.Id, OfferingState.Active));

        var result = await _handler.HandleAsync(
            new ChangeOfferingStateCommand(Admin, offering.Id, OfferingState.Completed));

        Assert.That(result.IsSuccess, Is.True, result.Error);
        var stored = (await _repository.ListByIdAsync(offering.Id)).Single();
        Assert.That(stored.State, Is.EqualTo(OfferingState.Completed));
    }

    [Test]
    public async Task Handler_NonExistingOffering_IsRejected()
    {
        var result = await _handler.HandleAsync(
            new ChangeOfferingStateCommand(Admin, Guid.NewGuid(), OfferingState.Active));

        Assert.That(result.IsFailure, Is.True);
        Assert.That(result.Error, Is.EqualTo("Izvođenje ne postoji."));
    }

    [Test]
    public async Task Handler_SkippingState_IsRejectedAndStateUnchanged()
    {
        var offering = await AddOfferingAsync();

        var result = await _handler.HandleAsync(
            new ChangeOfferingStateCommand(Admin, offering.Id, OfferingState.Completed));

        Assert.That(result.IsFailure, Is.True);
        Assert.That(result.Error, Does.Contain("nije dozvoljen"));
        var stored = (await _repository.ListByIdAsync(offering.Id)).Single();
        Assert.That(stored.State, Is.EqualTo(OfferingState.InPreparation));
    }

    [Test]
    public async Task Handler_GoingBackwards_IsRejected()
    {
        var offering = await AddOfferingAsync();
        await _handler.HandleAsync(new ChangeOfferingStateCommand(Admin, offering.Id, OfferingState.Active));

        var result = await _handler.HandleAsync(
            new ChangeOfferingStateCommand(Admin, offering.Id, OfferingState.InPreparation));

        Assert.That(result.IsFailure, Is.True);
        Assert.That(result.Error, Does.Contain("nije dozvoljen"));
        var stored = (await _repository.ListByIdAsync(offering.Id)).Single();
        Assert.That(stored.State, Is.EqualTo(OfferingState.Active));
    }

    [Test]
    public async Task Handler_SameState_IsRejected()
    {
        var offering = await AddOfferingAsync();
        await _handler.HandleAsync(new ChangeOfferingStateCommand(Admin, offering.Id, OfferingState.Active));

        var result = await _handler.HandleAsync(
            new ChangeOfferingStateCommand(Admin, offering.Id, OfferingState.Active));

        Assert.That(result.IsFailure, Is.True);
        Assert.That(result.Error, Is.EqualTo("Izvođenje je već u stanju Aktivno."));
    }

    [Test]
    public async Task Handler_TeacherChangesState_IsRejectedAndStateUnchanged()
    {
        var offering = await AddOfferingAsync();
        var teacher = new UserContext(Guid.NewGuid(), UserRole.Teacher);

        var result = await _handler.HandleAsync(
            new ChangeOfferingStateCommand(teacher, offering.Id, OfferingState.Active));

        Assert.That(result.IsFailure, Is.True);
        Assert.That(result.Error, Is.EqualTo("Samo administrator može menjati stanje izvođenja."));
        var stored = (await _repository.ListByIdAsync(offering.Id)).Single();
        Assert.That(stored.State, Is.EqualTo(OfferingState.InPreparation));
    }

    [Test]
    public async Task Handler_NotLoggedIn_IsRejected()
    {
        var offering = await AddOfferingAsync();

        var result = await _handler.HandleAsync(
            new ChangeOfferingStateCommand(null!, offering.Id, OfferingState.Active));

        Assert.That(result.IsFailure, Is.True);
        Assert.That(result.Error, Is.EqualTo("Korisnik nije prijavljen."));
    }
}
