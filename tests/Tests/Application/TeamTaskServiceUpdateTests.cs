using System;
using Application.Contracts;
using Application.Interfaces.Repositories;
using Application.Results.TeamTask;
using Application.Services;
using Domain.Enums;
using Domain.Models;
using Moq;
using NUnit.Framework;

namespace Tests.Application;

[TestFixture]
public class TeamTaskServiceUpdateTests
{
    private static readonly Guid TimId = Guid.NewGuid();
    private static readonly Guid FazaId = Guid.NewGuid();
    private static readonly Guid NovaFazaId = Guid.NewGuid();
    private static readonly Guid Clan = Guid.NewGuid();
    private static readonly Guid DrugiClan = Guid.NewGuid();
    private static readonly Guid Spoljni = Guid.NewGuid();
    private static readonly DateTime Sada = new(2026, 12, 5, 12, 0, 0, DateTimeKind.Utc);
    private static readonly DateTime Juce = Sada.AddDays(-1);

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

        _zaduzenje = new TeamTask(Guid.NewGuid(), TimId, "Stari naziv", "Stari opis", TeamTaskStatus.Planned, FazaId, Clan, Clan, Juce);

        _repo.Setup(r => r.GetBy(_zaduzenje.Id)).Returns(TeamTaskResult<TeamTask>.Success(_zaduzenje));
        _repo.Setup(r => r.Update(It.IsAny<TeamTask>())).Returns<TeamTask>(TeamTaskResult<TeamTask>.Success);
        _clanstvo.Setup(c => c.IsMember(TimId, Clan)).Returns(true);
        _clanstvo.Setup(c => c.IsMember(TimId, DrugiClan)).Returns(true);
        _clanstvo.Setup(c => c.IsMember(TimId, Spoljni)).Returns(false);
        _vreme.Setup(v => v.GetUtcNow()).Returns(new DateTimeOffset(Sada));

        _servis = new TeamTaskService(_repo.Object, _clanstvo.Object, _vreme.Object);
    }

    private UpdateTeamTaskRequest Zahtev(string naziv = "Novi naziv", Guid? faza = null, Guid? odgovorna = null, Guid? autor = null)
    {
        return new UpdateTeamTaskRequest(_zaduzenje.Id, naziv, "Novi opis", faza ?? NovaFazaId, odgovorna ?? DrugiClan, autor ?? Clan);
    }

    // ---------------- Pozitivni scenariji ----------------

    [Test]
    public void Update_IspravanZahtev_VracaSuccess()
    {
        TeamTaskResult<TeamTask> rezultat = _servis.Update(Zahtev());

        Assert.That(rezultat.IsSuccess, Is.True);
        _repo.Verify(r => r.Update(_zaduzenje), Times.Once);
    }

    [Test]
    public void Update_IspravanZahtev_MenjaNazivOpisFazuIOdgovornuOsobu()
    {
        _servis.Update(Zahtev());

        Assert.That(_zaduzenje.Name, Is.EqualTo("Novi naziv"));
        Assert.That(_zaduzenje.Description, Is.EqualTo("Novi opis"));
        Assert.That(_zaduzenje.PhaseId, Is.EqualTo(NovaFazaId));
        Assert.That(_zaduzenje.ResponsibleMemberId, Is.EqualTo(DrugiClan));
    }

    [Test]
    public void Update_IspravanZahtev_BeleziAutoraIVreme()
    {
        _servis.Update(Zahtev(autor: DrugiClan));

        Assert.That(_zaduzenje.LastChangedBy, Is.EqualTo(DrugiClan));
        Assert.That(_zaduzenje.LastChangedAt, Is.EqualTo(Sada));
    }

    [Test]
    public void Update_NeMenjaIdTimIStatus()
    {
        Guid id = _zaduzenje.Id;

        _servis.Update(Zahtev());

        Assert.That(_zaduzenje.Id, Is.EqualTo(id));
        Assert.That(_zaduzenje.TeamID, Is.EqualTo(TimId));
        Assert.That(_zaduzenje.Status, Is.EqualTo(TeamTaskStatus.Planned));
    }

    [Test]
    public void Update_NazivSaRazmacima_SeSkracuje()
    {
        _servis.Update(Zahtev(naziv: "   Naziv   "));

        Assert.That(_zaduzenje.Name, Is.EqualTo("Naziv"));
    }

    // ---------------- Negativni scenariji ----------------

    [Test]
    public void Update_NullZahtev_VracaFailure()
    {
        TeamTaskResult<TeamTask> rezultat = _servis.Update(null!);

        Assert.That(rezultat.IsFailure, Is.True);
        Assert.That(rezultat.Error.Code, Is.EqualTo("validacija.naziv_obavezan"));
        _repo.Verify(r => r.Update(It.IsAny<TeamTask>()), Times.Never);
    }

    [Test]
    [TestCase("")]
    [TestCase("   ")]
    public void Update_PrazanNaziv_VracaFailure(string naziv)
    {
        TeamTaskResult<TeamTask> rezultat = _servis.Update(Zahtev(naziv: naziv));

        Assert.That(rezultat.IsFailure, Is.True);
        Assert.That(rezultat.Error.Code, Is.EqualTo("validacija.naziv_obavezan"));
        Assert.That(_zaduzenje.Name, Is.EqualTo("Stari naziv"));
        _repo.Verify(r => r.Update(It.IsAny<TeamTask>()), Times.Never);
    }

    [Test]
    public void Update_BezFaze_VracaFailure()
    {
        TeamTaskResult<TeamTask> rezultat = _servis.Update(Zahtev(faza: Guid.Empty));

        Assert.That(rezultat.IsFailure, Is.True);
        Assert.That(rezultat.Error.Code, Is.EqualTo("validacija.faza_obavezna"));
        Assert.That(_zaduzenje.PhaseId, Is.EqualTo(FazaId));
        _repo.Verify(r => r.Update(It.IsAny<TeamTask>()), Times.Never);
    }

    [Test]
    public void Update_BezOdgovorneOsobe_VracaFailure()
    {
        TeamTaskResult<TeamTask> rezultat = _servis.Update(Zahtev(odgovorna: Guid.Empty));

        Assert.That(rezultat.IsFailure, Is.True);
        Assert.That(rezultat.Error.Code, Is.EqualTo("validacija.odgovorna_osoba_obavezna"));
        _repo.Verify(r => r.Update(It.IsAny<TeamTask>()), Times.Never);
    }

    [Test]
    public void Update_BezAutora_VracaFailure()
    {
        TeamTaskResult<TeamTask> rezultat = _servis.Update(Zahtev(autor: Guid.Empty));

        Assert.That(rezultat.IsFailure, Is.True);
        Assert.That(rezultat.Error.Code, Is.EqualTo("validacija.autor_obavezan"));
        _repo.Verify(r => r.Update(It.IsAny<TeamTask>()), Times.Never);
    }

    [Test]
    public void Update_ZaduzenjeNePostoji_VracaFailure()
    {
        _repo.Setup(r => r.GetBy(It.IsAny<Guid>()))
             .Returns(TeamTaskResult<TeamTask>.Failure("zaduzenje.nije_pronadjeno", "Zaduzenje nije pronadjeno.", new TeamTask()));

        TeamTaskResult<TeamTask> rezultat = _servis.Update(Zahtev());

        Assert.That(rezultat.IsFailure, Is.True);
        Assert.That(rezultat.Error.Code, Is.EqualTo("zaduzenje.nije_pronadjeno"));
        _repo.Verify(r => r.Update(It.IsAny<TeamTask>()), Times.Never);
    }

    [Test]
    public void Update_AutorNijeClanTima_VracaFailure()
    {
        TeamTaskResult<TeamTask> rezultat = _servis.Update(Zahtev(autor: Spoljni));

        Assert.That(rezultat.IsFailure, Is.True);
        Assert.That(rezultat.Error.Code, Is.EqualTo("zaduzenje.zabranjen_pristup"));
        Assert.That(_zaduzenje.Name, Is.EqualTo("Stari naziv"));
        _repo.Verify(r => r.Update(It.IsAny<TeamTask>()), Times.Never);
    }

    [Test]
    public void Update_OdgovornaOsobaNijeClanTima_VracaFailure()
    {
        TeamTaskResult<TeamTask> rezultat = _servis.Update(Zahtev(odgovorna: Spoljni));

        Assert.That(rezultat.IsFailure, Is.True);
        Assert.That(rezultat.Error.Code, Is.EqualTo("zaduzenje.odgovorni_nije_clan_tima"));
        Assert.That(_zaduzenje.ResponsibleMemberId, Is.EqualTo(Clan));
        _repo.Verify(r => r.Update(It.IsAny<TeamTask>()), Times.Never);
    }

    [Test]
    public void Update_NeuspesanUpis_VracaFailure()
    {
        _repo.Setup(r => r.Update(It.IsAny<TeamTask>()))
             .Returns(TeamTaskResult<TeamTask>.Failure("baza.upis_neuspesan", "Cuvanje nije uspelo.", new TeamTask()));

        TeamTaskResult<TeamTask> rezultat = _servis.Update(Zahtev());

        Assert.That(rezultat.IsFailure, Is.True);
        Assert.That(rezultat.Error.Code, Is.EqualTo("baza.upis_neuspesan"));
    }
}
