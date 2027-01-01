using Application.Academic;
using Application.Access;
using Domain.Academic;
using Infrastructure.Academic;
using NUnit.Framework;

namespace Tests.Academic;

/// <summary>
/// Pristup radnjama nad izvođenjem (ST-004, ST-002): ko sme, ko ne sme,
/// i da odbijena radnja ne menja podatke.
/// </summary>
[TestFixture]
public sealed class OfferingAccessTests
{
    private InMemoryCourseOfferingRepository _repository = null!;
    private CourseOffering _offering = null!;

    [SetUp]
    public async Task SetUp()
    {
        _repository = new InMemoryCourseOfferingRepository();
        var created = CourseOffering.Create(Guid.NewGuid(), Guid.NewGuid(), Guid.NewGuid());
        Assert.That(created.IsSuccess, Is.True, created.Error);
        _offering = created.Value!;
        Assert.That(await _repository.TryAddAsync(_offering), Is.True);
    }

    // --- Promena stanja izvođenja ---

    [Test]
    public async Task ChangeState_Administrator_IsAllowed()
    {
        var handler = new ChangeOfferingStateHandler(_repository);
        var admin = new UserContext(Guid.NewGuid(), UserRole.Administrator);

        var result = await handler.HandleAsync(
            new ChangeOfferingStateCommand(admin, _offering.Id, OfferingState.Active));

        Assert.That(result.IsSuccess, Is.True, result.Error);
        var stored = (await _repository.ListByIdAsync(_offering.Id)).Single();
        Assert.That(stored.State, Is.EqualTo(OfferingState.Active));
    }

    [TestCase(UserRole.Student)]
    [TestCase(UserRole.Teacher)]
    [TestCase(UserRole.Assistant)]
    public async Task ChangeState_NonAdministrator_IsRejected_AndStateIsUnchanged(UserRole role)
    {
        var handler = new ChangeOfferingStateHandler(_repository);
        var user = new UserContext(Guid.NewGuid(), role);

        var result = await handler.HandleAsync(
            new ChangeOfferingStateCommand(user, _offering.Id, OfferingState.Active));

        Assert.That(result.IsFailure, Is.True);
        Assert.That(result.Error, Is.EqualTo("Samo administrator može menjati stanje izvođenja."));
        var stored = (await _repository.ListByIdAsync(_offering.Id)).Single();
        Assert.That(stored.State, Is.EqualTo(OfferingState.InPreparation));
    }

    [Test]
    public async Task ChangeState_InvalidUser_IsRejected_AndStateIsUnchanged()
    {
        var handler = new ChangeOfferingStateHandler(_repository);
        var notLoggedIn = new UserContext(Guid.Empty, UserRole.Administrator);

        var result = await handler.HandleAsync(
            new ChangeOfferingStateCommand(notLoggedIn, _offering.Id, OfferingState.Active));

        Assert.That(result.IsFailure, Is.True);
        Assert.That(result.Error, Is.EqualTo("Korisnik nije prijavljen."));
        var stored = (await _repository.ListByIdAsync(_offering.Id)).Single();
        Assert.That(stored.State, Is.EqualTo(OfferingState.InPreparation));
    }

    // --- Arhiviranje izvođenja ---

    // Dovodi izvođenje u stanje Završeno, jedino u kom se sme arhivirati.
    private void CompleteOffering()
    {
        Assert.That(_offering.ChangeState(OfferingState.Active).IsSuccess, Is.True);
        Assert.That(_offering.ChangeState(OfferingState.Completed).IsSuccess, Is.True);
    }

    [Test]
    public async Task Archive_Administrator_IsAllowed()
    {
        CompleteOffering();
        var handler = new ArchiveCourseOfferingHandler(_repository);
        var admin = new UserContext(Guid.NewGuid(), UserRole.Administrator);

        var result = await handler.HandleAsync(new ArchiveCourseOfferingCommand(admin, _offering.Id));

        Assert.That(result.IsSuccess, Is.True, result.Error);
        var stored = (await _repository.ListByIdAsync(_offering.Id)).Single();
        Assert.That(stored.IsArchived, Is.True);
    }

    [TestCase(UserRole.Student)]
    [TestCase(UserRole.Teacher)]
    [TestCase(UserRole.Assistant)]
    public async Task Archive_NonAdministrator_IsRejected_AndOfferingIsNotArchived(UserRole role)
    {
        CompleteOffering();
        var handler = new ArchiveCourseOfferingHandler(_repository);
        var user = new UserContext(Guid.NewGuid(), role);

        var result = await handler.HandleAsync(new ArchiveCourseOfferingCommand(user, _offering.Id));

        Assert.That(result.IsFailure, Is.True);
        Assert.That(result.Error, Is.EqualTo("Samo administrator može arhivirati izvođenje."));
        var stored = (await _repository.ListByIdAsync(_offering.Id)).Single();
        Assert.That(stored.IsArchived, Is.False);
    }

    [Test]
    public async Task Archive_InvalidUser_IsRejected_AndOfferingIsNotArchived()
    {
        CompleteOffering();
        var handler = new ArchiveCourseOfferingHandler(_repository);
        var notLoggedIn = new UserContext(Guid.Empty, UserRole.Administrator);

        var result = await handler.HandleAsync(new ArchiveCourseOfferingCommand(notLoggedIn, _offering.Id));

        Assert.That(result.IsFailure, Is.True);
        Assert.That(result.Error, Is.EqualTo("Korisnik nije prijavljen."));
        var stored = (await _repository.ListByIdAsync(_offering.Id)).Single();
        Assert.That(stored.IsArchived, Is.False);
    }
}
