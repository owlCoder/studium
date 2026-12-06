using Moq;
using NUnit.Framework;
using Studium.Domain.ST015.Entities;
using Studium.Domain.ST015.Repositories;
using Studium.Infrastructure.ST016.Repositories;

namespace Studium.Tests.Infrastructure.ST016;

[TestFixture]
public class InMemoryCalendarReadRepositoryTests
{
    private Mock<IRokoviRepository> _rokoviRepoMock = null!;
    private InMemoryCalendarReadRepository _repo = null!;

    private readonly Guid _izvodjenjeId = Guid.Parse("aaaaaaaa-aaaa-aaaa-aaaa-aaaaaaaaaaaa");
    private readonly Guid _anaId = Guid.Parse("11111111-1111-1111-1111-111111111111");
    private readonly Guid _markoId = Guid.Parse("22222222-2222-2222-2222-222222222222");
    private readonly Guid _nastavnikId = Guid.Parse("33333333-3333-3333-3333-333333333333");
    private readonly Guid _zadatakId = Guid.Parse("44444444-4444-4444-4444-444444444444");

    [SetUp]
    public void SetUp()
    {
        _rokoviRepoMock = new Mock<IRokoviRepository>();

        var zadatak = new Zadatak(_zadatakId, new DateTime(2026, 11, 10, 23, 59, 0));
        _rokoviRepoMock
            .Setup(r => r.GetZadatakAsync(_zadatakId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(() => zadatak);

        var aninRok = new StudentZadatakRok(_anaId, _zadatakId);
        aninRok.PostaviPojedinacniRok(new DateTime(2026, 11, 12, 23, 59, 0));
        _rokoviRepoMock
            .Setup(r => r.GetStudentRokAsync(_anaId, _zadatakId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(aninRok);

        _rokoviRepoMock
            .Setup(r => r.GetStudentRokAsync(_markoId, _zadatakId, It.IsAny<CancellationToken>()))
            .ReturnsAsync((StudentZadatakRok?)null);

        _repo = new InMemoryCalendarReadRepository(_rokoviRepoMock.Object);
        _repo.DodajStudentaNaIzvodjenje(_izvodjenjeId, _anaId);
        _repo.DodajStudentaNaIzvodjenje(_izvodjenjeId, _markoId);
        _repo.DodajNastavnikaNaIzvodjenje(_izvodjenjeId, _nastavnikId);
        _repo.DodajZadatakNaIzvodjenje(new ZadatakNaIzvodjenju(_zadatakId, _izvodjenjeId, "Projekat ST-015", Objavljeno: true));
    }

    [Test]
    public async Task GetMonthlyEventsAsync_AnaSaProduzenimRokom_VidiProduzenRok()
    {
        var dogadjaji = (await _repo.GetMonthlyEventsAsync(_izvodjenjeId, _anaId, 2026, 11, CancellationToken.None)).ToList();

        Assert.That(dogadjaji, Has.Count.EqualTo(1));
        Assert.That(dogadjaji[0].Vreme.Day, Is.EqualTo(12));
        Assert.That(dogadjaji[0].NapomenaProduzenja, Is.Null);
    }

    [Test]
    public async Task GetMonthlyEventsAsync_MarkoBezProduzenja_VidiZajednickiRok()
    {
        var dogadjaji = (await _repo.GetMonthlyEventsAsync(_izvodjenjeId, _markoId, 2026, 11, CancellationToken.None)).ToList();

        Assert.That(dogadjaji, Has.Count.EqualTo(1));
        Assert.That(dogadjaji[0].Vreme.Day, Is.EqualTo(10));
    }

    [Test]
    public async Task GetMonthlyEventsAsync_IzmenaRokaUZadatku_AutomatskiMenjaPrikazKalendara()
    {
        var izmenjeniZadatak = new Zadatak(_zadatakId, new DateTime(2026, 11, 20, 23, 59, 0));
        _rokoviRepoMock
            .Setup(r => r.GetZadatakAsync(_zadatakId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(izmenjeniZadatak);

        var dogadjajiMarko = (await _repo.GetMonthlyEventsAsync(_izvodjenjeId, _markoId, 2026, 11, CancellationToken.None)).ToList();

        Assert.That(dogadjajiMarko[0].Vreme.Day, Is.EqualTo(20));
    }

    [Test]
    public async Task GetMonthlyEventsAsync_Nastavnik_VidiZajednickiRokIPosebnaProduzenja()
    {
        var dogadjaji = (await _repo.GetMonthlyEventsAsync(_izvodjenjeId, _nastavnikId, 2026, 11, CancellationToken.None)).ToList();

        Assert.That(dogadjaji, Has.Count.EqualTo(1));
        Assert.That(dogadjaji[0].Vreme.Day, Is.EqualTo(10));
        Assert.That(dogadjaji[0].NapomenaProduzenja, Does.Contain(_anaId.ToString()));
        Assert.That(dogadjaji[0].NapomenaProduzenja, Does.Contain("12.11.2026"));
    }

    [Test]
    public async Task GetDailyEventsAsync_TacanDan_VracaSamoDogadjajeZaTajDan()
    {
        var dogadjajiAna = (await _repo.GetDailyEventsAsync(_izvodjenjeId, _anaId, new DateOnly(2026, 11, 12), CancellationToken.None)).ToList();
        var dogadjajiMarko = (await _repo.GetDailyEventsAsync(_izvodjenjeId, _markoId, new DateOnly(2026, 11, 12), CancellationToken.None)).ToList();

        Assert.That(dogadjajiAna, Has.Count.EqualTo(1));
        Assert.That(dogadjajiMarko, Is.Empty);
    }

    [Test]
    public void GetMonthlyEventsAsync_KorisnikNijeClanIzvodjenja_BacaUnauthorizedAccessException()
    {
        var uljezId = Guid.NewGuid();

        Assert.ThrowsAsync<UnauthorizedAccessException>(async () =>
            await _repo.GetMonthlyEventsAsync(_izvodjenjeId, uljezId, 2026, 11, CancellationToken.None));
    }

    [Test]
    public void GetMonthlyEventsAsync_NeispravanMesec_BacaArgumentOutOfRangeException()
    {
        Assert.ThrowsAsync<ArgumentOutOfRangeException>(async () =>
            await _repo.GetMonthlyEventsAsync(_izvodjenjeId, _anaId, 2026, 13, CancellationToken.None));
    }

    [Test]
    public async Task MozePristupitiIzvoruAsync_NeobjavljenZadatak_StudentNemaPristupANastavnikIma()
    {
        var nacrtId = Guid.NewGuid();
        _repo.DodajZadatakNaIzvodjenje(new ZadatakNaIzvodjenju(nacrtId, _izvodjenjeId, "Nacrt zadatka", Objavljeno: false));

        var studentPristup = await _repo.MozePristupitiIzvoruAsync(_izvodjenjeId, _anaId, nacrtId, CancellationToken.None);
        var nastavnikPristup = await _repo.MozePristupitiIzvoruAsync(_izvodjenjeId, _nastavnikId, nacrtId, CancellationToken.None);

        Assert.That(studentPristup, Is.False);
        Assert.That(nastavnikPristup, Is.True);
    }
}