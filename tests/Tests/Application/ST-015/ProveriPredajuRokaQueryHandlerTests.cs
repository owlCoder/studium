using Moq;
using NUnit.Framework;
using Studium.Application.ST015.Queries;
using Studium.Domain.ST015.Entities;
using Studium.Domain.ST015.Repositories;
using System;
using System.Threading;
using System.Threading.Tasks;

namespace Studium.Tests.Application.ST015;

[TestFixture]
public class ProveriPredajuRokaQueryHandlerTests
{
    private Mock<IRokoviRepository> _repositoryMock = null!;
    private ProveriPredajuRokaQueryHandler _handler = null!;

    [SetUp]
    public void SetUp()
    {
        _repositoryMock = new Mock<IRokoviRepository>();
        _handler = new ProveriPredajuRokaQueryHandler(_repositoryMock.Object);
    }

    [Test]
    public async Task Handle_PrimerIzSpecifikacije_AnaSaProduzenimRokomBlagovremenaDrugiStudentOdbijen()
    {
        var zadatakId = Guid.NewGuid();
        var anaId = Guid.NewGuid();
        var drugiStudentId = Guid.NewGuid();

        var zajednickiRok = new DateTime(2026, 11, 10, 23, 59, 0, DateTimeKind.Utc);
        var aninRok = new DateTime(2026, 11, 12, 23, 59, 0, DateTimeKind.Utc);
        var vremePredaje = new DateTime(2026, 11, 11, 14, 0, 0, DateTimeKind.Utc);

        var zadatak = new Zadatak(zadatakId, zajednickiRok);
        var aninStudentRok = new StudentZadatakRok(anaId, zadatakId);
        aninStudentRok.PostaviPojedinacniRok(aninRok);

        _repositoryMock
            .Setup(r => r.GetZadatakAsync(zadatakId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(zadatak);

        _repositoryMock
            .Setup(r => r.GetStudentRokAsync(anaId, zadatakId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(aninStudentRok);

        _repositoryMock
            .Setup(r => r.GetStudentRokAsync(drugiStudentId, zadatakId, It.IsAny<CancellationToken>()))
            .ReturnsAsync((StudentZadatakRok?)null);

        var aninRezultat = await _handler.Handle(
            new ProveriPredajuRokaQuery(anaId, zadatakId, vremePredaje, anaId, false),
            CancellationToken.None);

        var drugiRezultat = await _handler.Handle(
            new ProveriPredajuRokaQuery(drugiStudentId, zadatakId, vremePredaje, drugiStudentId, false),
            CancellationToken.None);

        Assert.That(aninRezultat.Prihvacena, Is.True);
        Assert.That(aninRezultat.Zakasnela, Is.False);
        Assert.That(aninRezultat.Kasnjenje, Is.EqualTo(TimeSpan.Zero));

        Assert.That(drugiRezultat.Prihvacena, Is.False);
        Assert.That(drugiRezultat.Zakasnela, Is.True);
        Assert.That(drugiRezultat.RazlogOdbijanja, Is.Not.Empty);
    }

    [Test]
    public async Task Handle_ZakasnjenjeDozvoljenoIPredajaPreDodatnogDatuma_PrihvataIBeleziTacnoKasnjenje()
    {
        var zadatakId = Guid.NewGuid();
        var studentId = Guid.NewGuid();
        var zajednickiRok = new DateTime(2026, 11, 10, 12, 0, 0, DateTimeKind.Utc);
        var dodatniDatum = new DateTime(2026, 11, 13, 12, 0, 0, DateTimeKind.Utc);
        var vremePredaje = new DateTime(2026, 11, 11, 18, 30, 0, DateTimeKind.Utc);

        var zadatak = new Zadatak(zadatakId, zajednickiRok);
        zadatak.DozvoliZakasnelePredaje(dodatniDatum);

        _repositoryMock
            .Setup(r => r.GetZadatakAsync(zadatakId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(zadatak);

        _repositoryMock
            .Setup(r => r.GetStudentRokAsync(studentId, zadatakId, It.IsAny<CancellationToken>()))
            .ReturnsAsync((StudentZadatakRok?)null);

        var rezultat = await _handler.Handle(
            new ProveriPredajuRokaQuery(studentId, zadatakId, vremePredaje, studentId, false),
            CancellationToken.None);

        Assert.That(rezultat.Prihvacena, Is.True);
        Assert.That(rezultat.Zakasnela, Is.True);
        Assert.That(rezultat.PrimenljiviRedovniRok, Is.EqualTo(zajednickiRok));
        Assert.That(rezultat.Kasnjenje, Is.EqualTo(TimeSpan.FromHours(30.5)));
    }

    [Test]
    public async Task Handle_PredajaPosleDodatnogDatumaZaKasnjenje_OdbijaPredaju()
    {
        var zadatakId = Guid.NewGuid();
        var studentId = Guid.NewGuid();
        var zajednickiRok = new DateTime(2026, 11, 10, 12, 0, 0, DateTimeKind.Utc);
        var dodatniDatum = new DateTime(2026, 11, 12, 12, 0, 0, DateTimeKind.Utc);
        var vremePredaje = new DateTime(2026, 11, 12, 12, 0, 1, DateTimeKind.Utc);

        var zadatak = new Zadatak(zadatakId, zajednickiRok);
        zadatak.DozvoliZakasnelePredaje(dodatniDatum);

        _repositoryMock
            .Setup(r => r.GetZadatakAsync(zadatakId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(zadatak);

        _repositoryMock
            .Setup(r => r.GetStudentRokAsync(studentId, zadatakId, It.IsAny<CancellationToken>()))
            .ReturnsAsync((StudentZadatakRok?)null);

        var rezultat = await _handler.Handle(
            new ProveriPredajuRokaQuery(studentId, zadatakId, vremePredaje, studentId, false),
            CancellationToken.None);

        Assert.That(rezultat.Prihvacena, Is.False);
        Assert.That(rezultat.Zakasnela, Is.True);
    }

    [Test]
    public async Task Handle_PredajaDoradePreRokaDorade_PrihvataKaoBlagovremenu()
    {
        var zadatakId = Guid.NewGuid();
        var studentId = Guid.NewGuid();
        var zajednickiRok = new DateTime(2026, 11, 10, 12, 0, 0, DateTimeKind.Utc);
        var rokDorade = new DateTime(2026, 11, 18, 12, 0, 0, DateTimeKind.Utc);
        var vremePredaje = new DateTime(2026, 11, 17, 10, 0, 0, DateTimeKind.Utc);

        var zadatak = new Zadatak(zadatakId, zajednickiRok);
        var studentRok = new StudentZadatakRok(studentId, zadatakId);
        studentRok.PostaviRokDorade(rokDorade);

        _repositoryMock
            .Setup(r => r.GetZadatakAsync(zadatakId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(zadatak);

        _repositoryMock
            .Setup(r => r.GetStudentRokAsync(studentId, zadatakId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(studentRok);

        var rezultat = await _handler.Handle(
            new ProveriPredajuRokaQuery(studentId, zadatakId, vremePredaje, studentId, false, JeDorada: true),
            CancellationToken.None);

        Assert.That(rezultat.Prihvacena, Is.True);
        Assert.That(rezultat.Zakasnela, Is.False);
        Assert.That(rezultat.PrimenljiviRedovniRok, Is.EqualTo(rokDorade));
    }

    [Test]
    public void Handle_DrugiStudentPokusavaProveru_BacaUnauthorizedAccessException()
    {
        var zadatakId = Guid.NewGuid();
        var studentId = Guid.NewGuid();
        var drugiStudentId = Guid.NewGuid();

        var query = new ProveriPredajuRokaQuery(studentId, zadatakId, DateTime.UtcNow, drugiStudentId, false);

        Assert.ThrowsAsync<UnauthorizedAccessException>(async () =>
            await _handler.Handle(query, CancellationToken.None));
    }
}