using Moq;
using NUnit.Framework;
using Studium.Application.ST015.Queries;
using Studium.Domain.ST015.Entities;
using Studium.Domain.ST015.Repositories;

namespace Studium.Tests.Application.ST015;

[TestFixture]
public sealed class ProveriPredajuRokaQueryHandlerConsistencyTests
{
    [Test]
    public async Task Handle_PojedinacniRokKasnijiOdDodatnogDatuma_KoristiIstiObracunKaoDomain()
    {
        var repository = new Mock<IRokoviRepository>();
        var studentId = Guid.NewGuid();
        var zadatakId = Guid.NewGuid();
        var zajednickiRok = new DateTime(2026, 12, 15, 12, 0, 0, DateTimeKind.Utc);
        var dodatniDatum = zajednickiRok.AddDays(2);
        var pojedinacniRok = zajednickiRok.AddDays(4);
        var vremePredaje = pojedinacniRok.AddHours(-1);

        var zadatak = new Zadatak(zadatakId, zajednickiRok);
        zadatak.DozvoliZakasnelePredaje(dodatniDatum);
        var studentRok = new StudentZadatakRok(studentId, zadatakId);
        studentRok.PostaviPojedinacniRok(pojedinacniRok);

        repository.Setup(x => x.GetZadatakAsync(zadatakId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(zadatak);
        repository.Setup(x => x.GetStudentRokAsync(studentId, zadatakId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(studentRok);

        var handler = new ProveriPredajuRokaQueryHandler(repository.Object);
        var rezultat = await handler.Handle(
            new ProveriPredajuRokaQuery(studentId, zadatakId, vremePredaje, studentId, false),
            CancellationToken.None);

        Assert.Multiple(() =>
        {
            Assert.That(rezultat.Prihvacena, Is.True);
            Assert.That(rezultat.Zakasnela, Is.False);
            Assert.That(rezultat.PrimenljiviRedovniRok, Is.EqualTo(pojedinacniRok));
            Assert.That(rezultat.Kasnjenje, Is.EqualTo(TimeSpan.Zero));
        });
    }

    [Test]
    public void Handle_NepostavljenoVremePredaje_OdbijaZahtevPrePozivaRepozitorijuma()
    {
        var repository = new Mock<IRokoviRepository>();
        var handler = new ProveriPredajuRokaQueryHandler(repository.Object);
        var query = new ProveriPredajuRokaQuery(
            Guid.NewGuid(), Guid.NewGuid(), default, Guid.NewGuid(), false);

        Assert.ThrowsAsync<ArgumentException>(() => handler.Handle(query, CancellationToken.None));
        repository.VerifyNoOtherCalls();
    }
}
