using System;
using Application.Interfaces.Repositories;
using Application.Results.TeamTask;
using Application.Services;
using Domain.Enums;
using Domain.Models;
using Moq;
using NUnit.Framework;

namespace Tests.Application;

[TestFixture]
public class TeamTaskServiceChangeStatusTests
{
    private static readonly Guid TimId = Guid.NewGuid();
    private static readonly Guid FazaId = Guid.NewGuid();
    private static readonly Guid Clan = Guid.NewGuid();
    private static readonly Guid DrugiClan = Guid.NewGuid();
    private static readonly Guid Spoljni = Guid.NewGuid();
    private static readonly DateTime Sada = new(2026, 12, 5, 12, 0, 0, DateTimeKind.Utc);

    private Mock<ITeamTaskRepository> _repo = null!;
    private Mock<ITeamMembershipReader> _clanstvo = null!;
    private Mock<TimeProvider> _vreme = null!;
    private TeamTaskService _servis = null!;
    private TeamTask _zaduzenje = null!;

    [SetUp]
    public void Setup()
    {
        _repo = new Mock<ITeamTaskRepository>();
        _clanstvo = new Mock<ITeamMembershipReader>();
        _vreme = new Mock<TimeProvider>();

        _zaduzenje = new TeamTask(Guid.NewGuid(), TimId, "Zaduzenje", "Opis", TeamTaskStatus.Planned, FazaId, Clan, Clan, Sada.AddDays(-1));

        _repo.Setup(r => r.GetBy(_zaduzenje.Id)).Returns(TeamTaskResult<TeamTask>.Success(_zaduzenje));
        _repo.Setup(r => r.Update(It.IsAny<TeamTask>())).Returns<TeamTask>(TeamTaskResult<TeamTask>.Success);
        _clanstvo.Setup(c => c.IsMember(TimId, Clan)).Returns(true);
        _clanstvo.Setup(c => c.IsMember(TimId, DrugiClan)).Returns(true);
        _clanstvo.Setup(c => c.IsMember(TimId, Spoljni)).Returns(false);
        _vreme.Setup(v => v.GetUtcNow()).Returns(new DateTimeOffset(Sada));

        _servis = new TeamTaskService(_repo.Object, _clanstvo.Object, _vreme.Object);
    }

    // ---------------- Pozitivni scenariji ----------------

    [Test]
    [TestCase(TeamTaskStatus.Planned, TeamTaskStatus.InProgress)]
    [TestCase(TeamTaskStatus.InProgress, TeamTaskStatus.Finished)]
    [TestCase(TeamTaskStatus.InProgress, TeamTaskStatus.Planned)]
    [TestCase(TeamTaskStatus.Finished, TeamTaskStatus.InProgress)]
    public void ChangeStatus_IspravnaPromena_VracaSuccess(TeamTaskStatus staro, TeamTaskStatus novo)
    {
        _zaduzenje.Status = staro;

        TeamTaskResult<TeamTask> rezultat = _servis.ChangeStatus(_zaduzenje.Id, novo, Clan);

        Assert.That(rezultat.IsSuccess, Is.True);
        Assert.That(_zaduzenje.Status, Is.EqualTo(novo));
        _repo.Verify(r => r.Update(_zaduzenje), Times.Once);
    }

    [Test]
    public void ChangeStatus_BeleziAutoraIVreme()
    {
        _servis.ChangeStatus(_zaduzenje.Id, TeamTaskStatus.InProgress, DrugiClan);

        Assert.That(_zaduzenje.LastChangedBy, Is.EqualTo(DrugiClan));
        Assert.That(_zaduzenje.LastChangedAt, Is.EqualTo(Sada));
    }

    [Test]
    public void ChangeStatus_NeMenjaOstalaPolja()
    {
        _servis.ChangeStatus(_zaduzenje.Id, TeamTaskStatus.InProgress, Clan);

        Assert.That(_zaduzenje.Name, Is.EqualTo("Zaduzenje"));
        Assert.That(_zaduzenje.Description, Is.EqualTo("Opis"));
        Assert.That(_zaduzenje.ResponsibleMemberId, Is.EqualTo(Clan));
        Assert.That(_zaduzenje.TeamID, Is.EqualTo(TimId));
    }

    [Test]
    public void ChangeStatus_UFinished_NePotvrdjujeFazuAutomatski()
    {
        // Pravilo iz specifikacije: zavrsetak zaduzenja ne potvrdjuje fazu automatski.
        _zaduzenje.Status = TeamTaskStatus.InProgress;

        _servis.ChangeStatus(_zaduzenje.Id, TeamTaskStatus.Finished, Clan);

        Assert.That(_zaduzenje.PhaseId, Is.EqualTo(FazaId));
        _repo.Verify(r => r.GetBy(_zaduzenje.Id), Times.Once);
        _repo.Verify(r => r.Update(_zaduzenje), Times.Once);
        _repo.VerifyNoOtherCalls();
    }

    // ---------------- Negativni scenariji ----------------

    [Test]
    public void ChangeStatus_NepoznatStatus_VracaFailure()
    {
        TeamTaskResult<TeamTask> rezultat = _servis.ChangeStatus(_zaduzenje.Id, (TeamTaskStatus)99, Clan);

        Assert.That(rezultat.IsFailure, Is.True);
        Assert.That(rezultat.Error.Code, Is.EqualTo("validacija.nepoznat_status"));
        Assert.That(_zaduzenje.Status, Is.EqualTo(TeamTaskStatus.Planned));
        _repo.Verify(r => r.Update(It.IsAny<TeamTask>()), Times.Never);
    }

    [Test]
    public void ChangeStatus_BezAutora_VracaFailure()
    {
        TeamTaskResult<TeamTask> rezultat = _servis.ChangeStatus(_zaduzenje.Id, TeamTaskStatus.InProgress, Guid.Empty);

        Assert.That(rezultat.IsFailure, Is.True);
        Assert.That(rezultat.Error.Code, Is.EqualTo("validacija.autor_obavezan"));
        _repo.Verify(r => r.Update(It.IsAny<TeamTask>()), Times.Never);
    }

    [Test]
    public void ChangeStatus_ZaduzenjeNePostoji_VracaFailure()
    {
        _repo.Setup(r => r.GetBy(It.IsAny<Guid>()))
             .Returns(TeamTaskResult<TeamTask>.Failure("zaduzenje.nije_pronadjeno", "Zaduzenje nije pronadjeno.", new TeamTask()));

        TeamTaskResult<TeamTask> rezultat = _servis.ChangeStatus(Guid.NewGuid(), TeamTaskStatus.InProgress, Clan);

        Assert.That(rezultat.IsFailure, Is.True);
        Assert.That(rezultat.Error.Code, Is.EqualTo("zaduzenje.nije_pronadjeno"));
        _repo.Verify(r => r.Update(It.IsAny<TeamTask>()), Times.Never);
    }

    [Test]
    public void ChangeStatus_AutorNijeClanTima_VracaFailure()
    {
        TeamTaskResult<TeamTask> rezultat = _servis.ChangeStatus(_zaduzenje.Id, TeamTaskStatus.InProgress, Spoljni);

        Assert.That(rezultat.IsFailure, Is.True);
        Assert.That(rezultat.Error.Code, Is.EqualTo("zaduzenje.zabranjen_pristup"));
        Assert.That(_zaduzenje.Status, Is.EqualTo(TeamTaskStatus.Planned));
        _repo.Verify(r => r.Update(It.IsAny<TeamTask>()), Times.Never);
    }

    [Test]
    public void ChangeStatus_IstiStatus_VracaFailure()
    {
        TeamTaskResult<TeamTask> rezultat = _servis.ChangeStatus(_zaduzenje.Id, TeamTaskStatus.Planned, Clan);

        Assert.That(rezultat.IsFailure, Is.True);
        Assert.That(rezultat.Error.Code, Is.EqualTo("zaduzenje.isti_status"));
        _repo.Verify(r => r.Update(It.IsAny<TeamTask>()), Times.Never);
    }

    [Test]
    public void ChangeStatus_NeuspesanUpis_VracaFailure()
    {
        _repo.Setup(r => r.Update(It.IsAny<TeamTask>()))
             .Returns(TeamTaskResult<TeamTask>.Failure("baza.upis_neuspesan", "Cuvanje nije uspelo.", new TeamTask()));

        TeamTaskResult<TeamTask> rezultat = _servis.ChangeStatus(_zaduzenje.Id, TeamTaskStatus.InProgress, Clan);

        Assert.That(rezultat.IsFailure, Is.True);
        Assert.That(rezultat.Error.Code, Is.EqualTo("baza.upis_neuspesan"));
    }
}

