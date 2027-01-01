using Application.Contracts;
using Application.Interfaces.Repositories;
using Application.Results.TeamTask;
using Application.Services;
using Domain.Enums;
using Domain.Models;
using Moq;
using NUnit.Framework;
using TeamTaskEntity = Domain.Models.TeamTask;


namespace Tests.Application;
internal sealed class FakeTimeProvider : TimeProvider
{
    private readonly DateTimeOffset _now;

    public FakeTimeProvider(DateTimeOffset now) => _now = now;

    public override DateTimeOffset GetUtcNow() => _now;
}

[TestFixture]
public sealed class TeamTaskServiceTests
{
    private static readonly Guid TeamId = Guid.NewGuid();
    private static readonly Guid PhaseId = Guid.NewGuid();
    private static readonly Guid AuthorId = Guid.NewGuid();
    private static readonly Guid ResponsibleId = Guid.NewGuid();

    private Mock<ITeamTaskRepository> _repository = null!;
    private Mock<ITeamMembershipReader> _membershipReader = null!;
    private FakeTimeProvider _timeProvider = null!;

    [SetUp]
    public void SetUp()
    {
        _repository = new Mock<ITeamTaskRepository>();
        _membershipReader = new Mock<ITeamMembershipReader>();
        _timeProvider = new FakeTimeProvider(new DateTimeOffset(2026, 12, 7, 10, 0, 0, TimeSpan.Zero));
    }

    private TeamTaskService CreateSut() =>
        new(_repository.Object, _membershipReader.Object, _timeProvider);

    private static CreateTeamTaskRequest ValidRequest() => new()
    {
        Id = Guid.NewGuid(),
        TeamId = TeamId,
        Name = "  Priprema izveštaja  ",
        Description = "  Opis zaduženja  ",
        PhaseId = PhaseId,
        ResponsibleMemberId = ResponsibleId,
        CreatedBy = AuthorId
    };

    private void SetupValidMembership()
    {
        _membershipReader.Setup(m => m.TeamExists(TeamId)).Returns(true);
        _membershipReader.Setup(m => m.IsMember(TeamId, AuthorId)).Returns(true);
        _membershipReader.Setup(m => m.IsMember(TeamId, ResponsibleId)).Returns(true);
    }

    [Test]
    public void Create_ValidRequest_AddsTaskAndReturnsSuccess()
    {
        SetupValidMembership();
        var request = ValidRequest();
        TeamTaskEntity? saved = null;

        _repository.Setup(r => r.Add(It.IsAny<TeamTaskEntity>()))
            .Callback<TeamTaskEntity>(t => saved = t)
            .Returns((TeamTaskEntity t) => TeamTaskResult<TeamTaskEntity>.Success(t)); // ???

        var result = CreateSut().Create(request);

        Assert.That(result.IsSuccess, Is.True); // ???
        _repository.Verify(r => r.Add(It.IsAny<TeamTaskEntity>()), Times.Once);
        Assert.That(saved, Is.Not.Null);
        Assert.That(saved!.Id, Is.EqualTo(request.Id));
        Assert.That(saved.TeamID, Is.EqualTo(TeamId));
        Assert.That(saved.Name, Is.EqualTo("Priprema izveštaja"));
        Assert.That(saved.Description, Is.EqualTo("Opis zaduženja"));
        Assert.That(saved.Status, Is.EqualTo(TeamTaskStatus.Planned));
        Assert.That(saved.PhaseId, Is.EqualTo(PhaseId));
        Assert.That(saved.ResponsibleMemberId, Is.EqualTo(ResponsibleId));
        Assert.That(saved.LastChangedBy, Is.EqualTo(AuthorId));                               // ???
        Assert.That(saved.LastChangedAt, Is.EqualTo(_timeProvider.GetUtcNow().UtcDateTime)); // ???
    }

    [TestCase(null)]
    [TestCase("")]
    [TestCase("   ")]
    public void Create_EmptyName_ReturnsFailureAndDoesNotSave(string? name)
    {
        var request = ValidRequest();
        request.Name = name!;

        var result = CreateSut().Create(request);

        Assert.That(result.IsSuccess, Is.False);
        _repository.Verify(r => r.Add(It.IsAny<TeamTaskEntity>()), Times.Never);
    }

    [Test]
    public void Create_EmptyPhase_ReturnsFailureAndDoesNotSave()
    {
        var request = ValidRequest();
        request.PhaseId = Guid.Empty;

        var result = CreateSut().Create(request);

        Assert.That(result.IsSuccess, Is.False);
        Assert.That(result.Error.Code, Is.EqualTo("validacija.faza_obavezna")); // ???
        _repository.Verify(r => r.Add(It.IsAny<TeamTaskEntity>()), Times.Never);
    }

    [Test]
    public void Create_TeamDoesNotExist_ReturnsFailureAndDoesNotSave()
    {
        _membershipReader.Setup(m => m.TeamExists(TeamId)).Returns(false);

        var result = CreateSut().Create(ValidRequest());

        Assert.That(result.IsSuccess, Is.False);
        Assert.That(result.Error.Code, Is.EqualTo("Zaduzenje.tim_ne_postoji"));
        _repository.Verify(r => r.Add(It.IsAny<TeamTaskEntity>()), Times.Never);
    }

    [Test]
    public void Create_AuthorIsNotMember_ReturnsFailureAndDoesNotSave()
    {
        SetupValidMembership();
        _membershipReader.Setup(m => m.IsMember(TeamId, AuthorId)).Returns(false);

        var result = CreateSut().Create(ValidRequest());

        Assert.That(result.IsSuccess, Is.False);
        Assert.That(result.Error.Code, Is.EqualTo("zaduzenje.zabranjen_pristup"));
        _repository.Verify(r => r.Add(It.IsAny<TeamTaskEntity>()), Times.Never);
    }

    [Test]
    public void Create_ResponsibleFromAnotherTeam_ReturnsFailureAndDoesNotSave()
    {
        SetupValidMembership();
        _membershipReader.Setup(m => m.IsMember(TeamId, ResponsibleId)).Returns(false);

        var result = CreateSut().Create(ValidRequest());

        Assert.That(result.IsSuccess, Is.False);
        Assert.That(result.Error.Code, Is.EqualTo("zaduzenje.odgovorni_nije_clan_tima"));
        _repository.Verify(r => r.Add(It.IsAny<TeamTaskEntity>()), Times.Never);
    }

    [Test]
    public void Create_RepositoryFails_ReturnsRepositoryFailure()
    {
        SetupValidMembership();
        var failure = TeamTaskResult<TeamTaskEntity>.Failure(
            "repozitorijum.greska", "Upis nije uspeo", new TeamTaskEntity()); // ???

        _repository.Setup(r => r.Add(It.IsAny<TeamTaskEntity>())).Returns(failure);

        var result = CreateSut().Create(ValidRequest());

        Assert.That(result.IsSuccess, Is.False);
        Assert.That(result.Error.Code, Is.EqualTo("repozitorijum.greska"));
        _repository.Verify(r => r.Add(It.IsAny<TeamTaskEntity>()), Times.Once);
    }
}
