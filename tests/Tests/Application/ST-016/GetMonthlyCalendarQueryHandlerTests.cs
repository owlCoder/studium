using Moq;
using NUnit.Framework;
using Studium.Application.ST016.Queries;
using Studium.Domain.ST016.Enums;
using Studium.Domain.ST016.Repositories;
using Studium.Domain.ST016.ValueObjects;

namespace Studium.Tests.Application.ST016;

[TestFixture]
public class GetMonthlyCalendarQueryHandlerTests
{
    [Test]
    public async Task Handle_PretvaraDogadjajeUDto()
    {
        var mockRepo = new Mock<ICalendarReadRepository>();
        var izvodjenjeId = Guid.NewGuid();
        var korisnikId = Guid.NewGuid();
        var dogadjajiIzBaze = new List<CalendarEvent>
        {
            new(Guid.NewGuid(), izvodjenjeId, "Zadatak 1", new DateTime(2026, 11, 10), VrstaAktivnosti.Zadatak, "/url")
        };

        mockRepo.Setup(r => r.GetMonthlyEventsAsync(izvodjenjeId, korisnikId, 2026, 11, It.IsAny<CancellationToken>()))
                .ReturnsAsync(dogadjajiIzBaze);

        var handler = new GetMonthlyCalendarQueryHandler(mockRepo.Object);

        var rezultat = await handler.Handle(new GetMonthlyCalendarQuery(izvodjenjeId, korisnikId, 2026, 11), CancellationToken.None);

        var lista = rezultat.ToList();
        Assert.That(lista, Has.Count.EqualTo(1));
        Assert.That(lista[0].Naziv, Is.EqualTo("Zadatak 1"));
        Assert.That(lista[0].Tip, Is.EqualTo("Zadatak"));
        Assert.That(lista[0].Link, Is.EqualTo("/url"));
    }

    [Test]
    public async Task Handle_SortiraDogadjajeHronoloskiIPrenosiNapomenuProduzenja()
    {
        var mockRepo = new Mock<ICalendarReadRepository>();
        var izvodjenjeId = Guid.NewGuid();
        var korisnikId = Guid.NewGuid();
        var dogadjaji = new List<CalendarEvent>
        {
            new(Guid.NewGuid(), izvodjenjeId, "Odbrana", new DateTime(2026, 11, 25, 10, 0, 0), VrstaAktivnosti.Odbrana, "/odbrana"),
            new(Guid.NewGuid(), izvodjenjeId, "Predavanje", new DateTime(2026, 11, 5, 9, 0, 0), VrstaAktivnosti.Predavanje, "/predavanje", "Produženo do 12.11.")
        };

        mockRepo.Setup(r => r.GetMonthlyEventsAsync(izvodjenjeId, korisnikId, 2026, 11, It.IsAny<CancellationToken>()))
                .ReturnsAsync(dogadjaji);

        var handler = new GetMonthlyCalendarQueryHandler(mockRepo.Object);
        var rezultat = (await handler.Handle(new GetMonthlyCalendarQuery(izvodjenjeId, korisnikId, 2026, 11), CancellationToken.None)).ToList();

        Assert.That(rezultat, Has.Count.EqualTo(2));
        Assert.That(rezultat[0].Naziv, Is.EqualTo("Predavanje"));
        Assert.That(rezultat[0].NapomenaProduzenja, Is.EqualTo("Produženo do 12.11."));
        Assert.That(rezultat[1].Naziv, Is.EqualTo("Odbrana"));
    }

    [Test]
    public async Task Handle_MesecBezDogadjaja_VracaPraznuListu()
    {
        var mockRepo = new Mock<ICalendarReadRepository>();
        var izvodjenjeId = Guid.NewGuid();
        var korisnikId = Guid.NewGuid();

        mockRepo.Setup(r => r.GetMonthlyEventsAsync(izvodjenjeId, korisnikId, 2026, 8, It.IsAny<CancellationToken>()))
                .ReturnsAsync([]);

        var handler = new GetMonthlyCalendarQueryHandler(mockRepo.Object);
        var rezultat = await handler.Handle(new GetMonthlyCalendarQuery(izvodjenjeId, korisnikId, 2026, 8), CancellationToken.None);

        Assert.That(rezultat, Is.Empty);
    }

    [TestCase(0)]
    [TestCase(13)]
    [TestCase(-1)]
    public void Handle_NeispravanMesec_BacaArgumentOutOfRangeException(int neispravanMesec)
    {
        var mockRepo = new Mock<ICalendarReadRepository>();
        var handler = new GetMonthlyCalendarQueryHandler(mockRepo.Object);

        Assert.ThrowsAsync<ArgumentOutOfRangeException>(async () =>
            await handler.Handle(new GetMonthlyCalendarQuery(Guid.NewGuid(), Guid.NewGuid(), 2026, neispravanMesec), CancellationToken.None));

        mockRepo.VerifyNoOtherCalls();
    }

    [Test]
    public void Handle_PrazanKorisnikId_BacaArgumentException()
    {
        var mockRepo = new Mock<ICalendarReadRepository>();
        var handler = new GetMonthlyCalendarQueryHandler(mockRepo.Object);

        Assert.ThrowsAsync<ArgumentException>(async () =>
            await handler.Handle(new GetMonthlyCalendarQuery(Guid.NewGuid(), Guid.Empty, 2026, 11), CancellationToken.None));

        mockRepo.VerifyNoOtherCalls();
    }

    [Test]
    public void Handle_PrazanIzvodjenjeId_BacaArgumentException()
    {
        var mockRepo = new Mock<ICalendarReadRepository>();
        var handler = new GetMonthlyCalendarQueryHandler(mockRepo.Object);

        Assert.ThrowsAsync<ArgumentException>(async () =>
            await handler.Handle(new GetMonthlyCalendarQuery(Guid.Empty, Guid.NewGuid(), 2026, 11), CancellationToken.None));

        mockRepo.VerifyNoOtherCalls();
    }
}