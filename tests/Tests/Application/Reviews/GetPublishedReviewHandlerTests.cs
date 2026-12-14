using Application.Reviews;
using Domain.Reviews;
using Domain.Results;
using NUnit.Framework;

namespace Tests.Application.Reviews;

[TestFixture]
public class GetPublishedReviewHandlerTests
{
    private ReviewTestWorld _w = null!;

    [SetUp]
    public void SetUp() => _w = new ReviewTestWorld();

    private async Task SacuvajNacrt(string komentar = "Odličan rad, sve jasno strukturirano.")
    {
        var r = await _w.SaveHandler().HandleAsync(new SaveReviewDraftCommand
        {
            RadId = _w.SubmissionId, Komentar = komentar, AutorId = _w.TeacherId
        });
        Assert.That((r).IsSuccess, Is.True);
    }

    private async Task Objavi(ReviewOutcome outcome = ReviewOutcome.Prihvacen, DateTime? noviRok = null)
    {
        var r = await _w.PublishHandler().HandleAsync(new PublishReviewCommand
        {
            RadId = _w.SubmissionId, AutorId = _w.TeacherId, Outcome = outcome, NoviRok = noviRok
        });
        Assert.That((r).IsSuccess, Is.True);
    }

    private Task<Result<PublishedReviewDto>> Uvid(Guid korisnik) =>
        _w.GetHandler().HandleAsync(new GetPublishedReviewQuery { RadId = _w.SubmissionId, KorisnikId = korisnik });

    [Test]
    public async Task StudentVlasnik_VidiObjavljenKomentarIIshod()
    {
        await SacuvajNacrt();
        await Objavi();

        var rezultat = await Uvid(_w.StudentId);

        Assert.That(rezultat.IsSuccess, Is.True);
        Assert.That(rezultat.Value!.RadId, Is.EqualTo(_w.SubmissionId));
        Assert.That(rezultat.Value.Komentar, Is.EqualTo("Odličan rad, sve jasno strukturirano."));
        Assert.That(rezultat.Value.Outcome, Is.EqualTo(ReviewOutcome.Prihvacen));
        Assert.That(rezultat.Value.NoviRok, Is.Null);
    }

    [Test]
    public async Task ObjavljenaDorada_StudentVidiNoviRok()
    {
        var rok = DateTime.UtcNow.AddDays(5);
        await SacuvajNacrt("Doraditi zaključak.");
        await Objavi(ReviewOutcome.PotrebnaDorada, rok);

        var rezultat = await Uvid(_w.StudentId);

        Assert.That(rezultat.Value!.Outcome, Is.EqualTo(ReviewOutcome.PotrebnaDorada));
        Assert.That(rezultat.Value.NoviRok, Is.EqualTo(rok));
    }

    [Test]
    public async Task AngazovanNastavnik_VidiObjavljenPregled()
    {
        await SacuvajNacrt();
        await Objavi();

        Assert.That((await Uvid(_w.SecondTeacherId)).IsSuccess, Is.True);
    }

    [Test]
    public async Task PregledJeSamoNacrt_StudentNeVidiNista()
    {
        await SacuvajNacrt();

        var rezultat = await Uvid(_w.StudentId);

        Assert.That(rezultat.Error, Is.EqualTo(ReviewErrors.NotPublished));
        Assert.That(rezultat.Value, Is.Null);
    }

    [Test]
    public async Task PregledNePostoji_VracaPrazno()
    {
        var rezultat = await Uvid(_w.StudentId);

        Assert.That(rezultat.Error, Is.EqualTo(ReviewErrors.NotPublished));
    }

    [Test]
    public async Task DrugiStudent_Odbijen()
    {
        await SacuvajNacrt();
        await Objavi();

        var rezultat = await Uvid(Guid.NewGuid());

        Assert.That(rezultat.Error, Is.EqualTo(ReviewErrors.Forbidden));
        Assert.That(rezultat.Value, Is.Null);
    }

    [Test]
    public async Task NastavnikSaDrugogIzvodjenja_Odbijen()
    {
        await SacuvajNacrt();
        await Objavi();

        Assert.That((await Uvid(_w.OtherOfferingTeacherId)).Error, Is.EqualTo(ReviewErrors.Forbidden));
    }

    [Test]
    public async Task NepostojecaPredaja_NotFound()
    {
        var rezultat = await _w.GetHandler().HandleAsync(
            new GetPublishedReviewQuery { RadId = Guid.NewGuid(), KorisnikId = _w.StudentId });

        Assert.That(rezultat.Error, Is.EqualTo(ReviewErrors.NotFound));
    }
}
