using Application.TeamActivities;
using Domain.TeamActivities;
using Moq;
using NUnit.Framework;

namespace Tests.Application;

[TestFixture]
public sealed class CreateTeamActivityHandlerTests
{
    private static readonly Guid OfferingId = Guid.Parse("11111111-1111-1111-1111-111111111111");
    private const string ContextSlug = "ERS-11111";
    private static readonly DateTime Start = new(2026, 3, 1, 8, 0, 0, DateTimeKind.Utc);
    private static readonly DateTime End = new(2026, 3, 15, 23, 59, 0, DateTimeKind.Utc);

    private static CreateTeamActivityCommand Command(
        string contextSlug = ContextSlug,
        string name = "Timski projekat") =>
        new(contextSlug, name, "Prva faza", Start, End);

    private static Mock<ITeamActivityContextReader> ContextReaderReturning(TeamActivityContextLookup lookup)
    {
        var reader = new Mock<ITeamActivityContextReader>();
        reader.Setup(x => x.ResolveAsync(It.IsAny<string?>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(lookup);
        return reader;
    }

    private static Mock<ITeamActivityContextReader> ExistingContext() =>
        ContextReaderReturning(TeamActivityContextLookup.Found(new TeamActivityContext(OfferingId)));

    private static Mock<ITeamActivityRepository> RepositoryReturning(TeamActivityAddResult outcome)
    {
        var repository = new Mock<ITeamActivityRepository>();
        repository.Setup(x => x.AddAsync(It.IsAny<TeamActivity>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(outcome);
        return repository;
    }

    [Test]
    public async Task HandleAsync_CreatesActivityForResolvedContext()
    {
        TeamActivity? stored = null;
        var repository = new Mock<ITeamActivityRepository>();
        repository.Setup(x => x.AddAsync(It.IsAny<TeamActivity>(), It.IsAny<CancellationToken>()))
            .Callback<TeamActivity?, CancellationToken>((activity, _) => stored = activity)
            .ReturnsAsync(TeamActivityAddResult.Added());

        var handler = new CreateTeamActivityHandler(repository.Object, ExistingContext().Object);

        var result = await handler.HandleAsync(Command());

        Assert.Multiple(() =>
        {
            Assert.That(result.Status, Is.EqualTo(CreateTeamActivityStatus.Created));
            Assert.That(result.TeamActivity, Is.Not.Null);
            Assert.That(result.TeamActivity!.Id, Is.Not.EqualTo(Guid.Empty));
            Assert.That(result.TeamActivity.OfferingId, Is.EqualTo(OfferingId));
            Assert.That(result.TeamActivity.Name, Is.EqualTo("Timski projekat"));
            Assert.That(stored, Is.Not.Null);
            Assert.That(stored!.Id, Is.EqualTo(result.TeamActivity.Id));
        });
        repository.Verify(
            x => x.AddAsync(It.IsAny<TeamActivity>(), It.IsAny<CancellationToken>()),
            Times.Once);
    }

    [Test]
    public async Task HandleAsync_ReturnsContextNotFoundAndDoesNotStore()
    {
        var repository = new Mock<ITeamActivityRepository>();
        var handler = new CreateTeamActivityHandler(
            repository.Object,
            ContextReaderReturning(TeamActivityContextLookup.NotFound(
                $"Kontekst \"{ContextSlug}\" nije pronađen.")).Object);

        var result = await handler.HandleAsync(Command());

        Assert.Multiple(() =>
        {
            Assert.That(result.Status, Is.EqualTo(CreateTeamActivityStatus.ContextNotFound));
            Assert.That(result.TeamActivity, Is.Null);
            Assert.That(result.Error, Does.Contain(ContextSlug));
        });
        repository.Verify(
            x => x.AddAsync(It.IsAny<TeamActivity>(), It.IsAny<CancellationToken>()),
            Times.Never);
    }

    [Test]
    public async Task HandleAsync_ReturnsInvalidRequestWhenDomainValidationFails()
    {
        var repository = new Mock<ITeamActivityRepository>();
        var handler = new CreateTeamActivityHandler(repository.Object, ExistingContext().Object);

        var result = await handler.HandleAsync(Command(name: " "));

        Assert.Multiple(() =>
        {
            Assert.That(result.Status, Is.EqualTo(CreateTeamActivityStatus.InvalidRequest));
            Assert.That(result.TeamActivity, Is.Null);
            Assert.That(result.Error, Is.Not.Null.And.Not.Empty);
        });
        repository.Verify(
            x => x.AddAsync(It.IsAny<TeamActivity>(), It.IsAny<CancellationToken>()),
            Times.Never);
    }

    [Test]
    public async Task HandleAsync_ReturnsInvalidRequestWhenIntervalIsReversed()
    {
        var repository = new Mock<ITeamActivityRepository>();
        var handler = new CreateTeamActivityHandler(repository.Object, ExistingContext().Object);

        var result = await handler.HandleAsync(new CreateTeamActivityCommand(
            ContextSlug, "Aktivnost", "Opis", End, Start));

        Assert.That(result.Status, Is.EqualTo(CreateTeamActivityStatus.InvalidRequest));
        repository.Verify(
            x => x.AddAsync(It.IsAny<TeamActivity>(), It.IsAny<CancellationToken>()),
            Times.Never);
    }

    [Test]
    public async Task HandleAsync_ReturnsConflictWhenStoreReportsDuplicateId()
    {
        var repository = RepositoryReturning(TeamActivityAddResult.DuplicateId());
        var handler = new CreateTeamActivityHandler(repository.Object, ExistingContext().Object);

        var result = await handler.HandleAsync(Command());

        Assert.Multiple(() =>
        {
            Assert.That(result.Status, Is.EqualTo(CreateTeamActivityStatus.Conflict));
            Assert.That(result.TeamActivity, Is.Null);
            Assert.That(result.Error, Is.Not.Null.And.Not.Empty);
        });
    }

    [Test]
    public async Task HandleAsync_ReturnsCanceledWhenStoreCancelsTheOperation()
    {
        var repository = RepositoryReturning(TeamActivityAddResult.Canceled());
        var handler = new CreateTeamActivityHandler(repository.Object, ExistingContext().Object);

        var result = await handler.HandleAsync(Command());

        Assert.Multiple(() =>
        {
            Assert.That(result.Status, Is.EqualTo(CreateTeamActivityStatus.Canceled));
            Assert.That(result.TeamActivity, Is.Null);
        });
    }

    [Test]
    public async Task HandleAsync_ReturnsInvalidRequestWhenStoreRejectsActivity()
    {
        var repository = RepositoryReturning(TeamActivityAddResult.InvalidActivity());
        var handler = new CreateTeamActivityHandler(repository.Object, ExistingContext().Object);

        var result = await handler.HandleAsync(Command());

        Assert.That(result.Status, Is.EqualTo(CreateTeamActivityStatus.InvalidRequest));
    }

    [Test]
    public async Task HandleAsync_ForwardsCancellationToken()
    {
        var repository = RepositoryReturning(TeamActivityAddResult.Added());
        var reader = ExistingContext();
        var handler = new CreateTeamActivityHandler(repository.Object, reader.Object);
        using var source = new CancellationTokenSource();

        await handler.HandleAsync(Command(), source.Token);

        reader.Verify(x => x.ResolveAsync(ContextSlug, source.Token), Times.Once);
        repository.Verify(x => x.AddAsync(It.IsAny<TeamActivity>(), source.Token), Times.Once);
    }

    [Test]
    public async Task HandleAsync_PassesSlugToContextReader()
    {
        var repository = RepositoryReturning(TeamActivityAddResult.Added());
        var reader = ExistingContext();
        var handler = new CreateTeamActivityHandler(repository.Object, reader.Object);

        var result = await handler.HandleAsync(Command("ers-11111"));

        Assert.That(result.Status, Is.EqualTo(CreateTeamActivityStatus.Created));
        reader.Verify(x => x.ResolveAsync("ers-11111", It.IsAny<CancellationToken>()), Times.Once);
    }

    [Test]
    public async Task HandleAsync_ReturnsCanceledWhenContextResolutionIsCanceled()
    {
        var repository = new Mock<ITeamActivityRepository>();
        var handler = new CreateTeamActivityHandler(
            repository.Object,
            ContextReaderReturning(TeamActivityContextLookup.Canceled()).Object);

        var result = await handler.HandleAsync(Command());

        Assert.That(result.Status, Is.EqualTo(CreateTeamActivityStatus.Canceled));
        repository.Verify(
            x => x.AddAsync(It.IsAny<TeamActivity>(), It.IsAny<CancellationToken>()),
            Times.Never);
    }

    [Test]
    public async Task HandleAsync_ReturnsInvalidRequestWhenContextIsAmbiguous()
    {
        var repository = new Mock<ITeamActivityRepository>();
        var handler = new CreateTeamActivityHandler(
            repository.Object,
            ContextReaderReturning(TeamActivityContextLookup.Ambiguous(
                $"Oznaka \"{ContextSlug}\" nije jedinstvena.")).Object);

        var result = await handler.HandleAsync(Command());

        Assert.Multiple(() =>
        {
            Assert.That(result.Status, Is.EqualTo(CreateTeamActivityStatus.InvalidRequest));
            Assert.That(result.Error, Does.Contain(ContextSlug));
        });
        repository.Verify(
            x => x.AddAsync(It.IsAny<TeamActivity>(), It.IsAny<CancellationToken>()),
            Times.Never);
    }
}
