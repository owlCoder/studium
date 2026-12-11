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
public class GetPrimenljiviRokQueryHandlerTests
{
    private Mock<IRokoviRepository> _repositoryMock = null!;
    private GetPrimenljiviRokQueryHandler _handler = null!;

    [SetUp]
    public void SetUp()
    {
        _repositoryMock = new Mock<IRokoviRepository>();
        _handler = new GetPrimenljiviRokQueryHandler(_repositoryMock.Object);
    }

    [Test]
    public async Task Handle_StudentNemaProduzenRok_VracaZajednickiRok()
    {
        var zadatakId = Guid.NewGuid();
        var studentId = Guid.NewGuid();
        var zajednickiRok = DateTime.UtcNow.AddDays(7);

        var zadatak = new Zadatak(zadatakId, zajednickiRok);

        _repositoryMock
            .Setup(r => r.GetZadatakAsync(zadatakId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(zadatak);

        _repositoryMock
            .Setup(r => r.GetStudentRokAsync(studentId, zadatakId, It.IsAny<CancellationToken>()))
            .ReturnsAsync((StudentZadatakRok?)null);

        var query = new GetPrimenljiviRokQuery(studentId, zadatakId, studentId, false);
        var rezultat = await _handler.Handle(query, CancellationToken.None);

        Assert.That(rezultat.PrimenljiviRedovniRok, Is.EqualTo(zajednickiRok));
        Assert.That(rezultat.DozvoljenoKasnjenje, Is.False);
        Assert.That(rezultat.DodatniDatumZaKasnjenje, Is.Null);
        Assert.That(rezultat.ZaDoradu, Is.False);
    }

    [Test]
    public async Task Handle_StudentImaPojedinacniRokIDozvoljenoKasnjenje_VracaPojedinacniRokIGranicuKasnjenja()
    {
        var zadatakId = Guid.NewGuid();
        var studentId = Guid.NewGuid();
        var zajednickiRok = new DateTime(2026, 11, 10, 23, 59, 0, DateTimeKind.Utc);
        var pojedinacniRok = new DateTime(2026, 11, 12, 23, 59, 0, DateTimeKind.Utc);
        var dodatniDatum = new DateTime(2026, 11, 15, 23, 59, 0, DateTimeKind.Utc);

        var zadatak = new Zadatak(zadatakId, zajednickiRok);
        zadatak.DozvoliZakasnelePredaje(dodatniDatum);

        var studentRok = new StudentZadatakRok(studentId, zadatakId);
        studentRok.PostaviPojedinacniRok(pojedinacniRok);

        _repositoryMock
            .Setup(r => r.GetZadatakAsync(zadatakId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(zadatak);

        _repositoryMock
            .Setup(r => r.GetStudentRokAsync(studentId, zadatakId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(studentRok);

        var query = new GetPrimenljiviRokQuery(studentId, zadatakId, studentId, false);
        var rezultat = await _handler.Handle(query, CancellationToken.None);

        Assert.That(rezultat.PrimenljiviRedovniRok, Is.EqualTo(pojedinacniRok));
        Assert.That(rezultat.DozvoljenoKasnjenje, Is.True);
        Assert.That(rezultat.DodatniDatumZaKasnjenje, Is.EqualTo(dodatniDatum));
        Assert.That(rezultat.ZaDoradu, Is.False);
    }

    [Test]
    public async Task Handle_RokDoradeVaziSamoZaDoradu_NeMenjaRedovniRok()
    {
        var zadatakId = Guid.NewGuid();
        var studentId = Guid.NewGuid();
        var zajednickiRok = new DateTime(2026, 11, 10, 23, 59, 0, DateTimeKind.Utc);
        var pojedinacniRok = new DateTime(2026, 11, 12, 23, 59, 0, DateTimeKind.Utc);
        var rokDorade = new DateTime(2026, 11, 20, 23, 59, 0, DateTimeKind.Utc);

        var zadatak = new Zadatak(zadatakId, zajednickiRok);
        var studentRok = new StudentZadatakRok(studentId, zadatakId);
        studentRok.PostaviPojedinacniRok(pojedinacniRok);
        studentRok.PostaviRokDorade(rokDorade);

        _repositoryMock
            .Setup(r => r.GetZadatakAsync(zadatakId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(zadatak);

        _repositoryMock
            .Setup(r => r.GetStudentRokAsync(studentId, zadatakId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(studentRok);

        var redovniRezultat = await _handler.Handle(
            new GetPrimenljiviRokQuery(studentId, zadatakId, studentId, false, JeDorada: false),
            CancellationToken.None);

        var doradaRezultat = await _handler.Handle(
            new GetPrimenljiviRokQuery(studentId, zadatakId, studentId, false, JeDorada: true),
            CancellationToken.None);

        Assert.That(redovniRezultat.PrimenljiviRedovniRok, Is.EqualTo(pojedinacniRok));
        Assert.That(redovniRezultat.ZaDoradu, Is.False);
        Assert.That(doradaRezultat.PrimenljiviRedovniRok, Is.EqualTo(rokDorade));
        Assert.That(doradaRezultat.ZaDoradu, Is.True);
    }

    [Test]
    public void Handle_ZadatakNePostoji_BacaArgumentException()
    {
        var zadatakId = Guid.NewGuid();
        var studentId = Guid.NewGuid();

        _repositoryMock
            .Setup(r => r.GetZadatakAsync(zadatakId, It.IsAny<CancellationToken>()))
            .ReturnsAsync((Zadatak?)null);

        var query = new GetPrimenljiviRokQuery(studentId, zadatakId, studentId, false);

        Assert.ThrowsAsync<ArgumentException>(async () =>
            await _handler.Handle(query, CancellationToken.None));
    }

    [Test]
    public void Handle_DrugiStudentPokusavaPristup_BacaUnauthorizedAccessException()
    {
        var zadatakId = Guid.NewGuid();
        var studentId = Guid.NewGuid();
        var drugiStudentId = Guid.NewGuid();

        var query = new GetPrimenljiviRokQuery(studentId, zadatakId, drugiStudentId, false);

        Assert.ThrowsAsync<UnauthorizedAccessException>(async () =>
            await _handler.Handle(query, CancellationToken.None));
    }

    [Test]
    public void Handle_NeovlascenNastavnikPokusavaPristup_BacaUnauthorizedAccessException()
    {
        var zadatakId = Guid.NewGuid();
        var studentId = Guid.NewGuid();
        var neovlascenNastavnikId = Guid.NewGuid();

        _repositoryMock
            .Setup(r => r.DaLiNastavnikImaPravoNadZadatkomAsync(neovlascenNastavnikId, zadatakId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(false);

        var query = new GetPrimenljiviRokQuery(studentId, zadatakId, neovlascenNastavnikId, true);

        Assert.ThrowsAsync<UnauthorizedAccessException>(async () =>
            await _handler.Handle(query, CancellationToken.None));
    }
}