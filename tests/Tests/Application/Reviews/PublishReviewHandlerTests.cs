using Application.Reviews;
using Domain.Reviews;
using Domain.Results;
using NUnit.Framework;

namespace Tests.Application.Reviews;

public class PublishReviewHandlerTests
{
    private ReviewTestWorld _w = null!;

    [SetUp]
    public async Task SetUp()
    {
        _w = new ReviewTestWorld();
        var r = await _w.SaveHandler().HandleAsync(new SaveReviewDraftCommand
        {
            RadId = _w.SubmissionId, Komentar = "Nacrt", AutorId = _w.TeacherId
        });
        Assert.That((r).IsSuccess, Is.True);
    }

    private Task<Result> Objavi(Guid autor, ReviewOutcome outcome, DateTime? noviRok = null, Guid? radId = null) =>
        _w.PublishHandler().HandleAsync(new PublishReviewCommand
        {
            RadId = radId ?? _w.SubmissionId, AutorId = autor, Outcome = outcome, NoviRok = noviRok
        });

    private async Task<PregledRada> Sacuvani() => (await _w.Repository.GetByRadIdAsync(_w.SubmissionId))!;

    [Test]
    public async Task Autor_ObjavljujePrihvacenBezRoka()
    {
        Assert.That((await Objavi(_w.TeacherId, ReviewOutcome.Prihvacen)).IsSuccess, Is.True);
        Assert.That((await Sacuvani()).State, Is.EqualTo(ReviewState.Objavljen));
    }

    [Test]
    public async Task Autor_ObjavljujeDoraduSaRokomUBuducnosti()
    {
        var rok = DateTime.UtcNow.AddDays(3);

        Assert.That((await Objavi(_w.TeacherId, ReviewOutcome.PotrebnaDorada, rok)).IsSuccess, Is.True);
        Assert.That((await Sacuvani()).NoviRok, Is.EqualTo(rok));
    }

    [Test]
    public async Task Prihvacen_SaNovimRokom_Invalid_IOstajeNacrt()
    {
        var result = await Objavi(_w.TeacherId, ReviewOutcome.Prihvacen, DateTime.UtcNow.AddDays(3));

        Assert.That(result.Error, Is.EqualTo(ReviewErrors.NoviRokNotAllowed));
        Assert.That((await Sacuvani()).State, Is.EqualTo(ReviewState.Nacrt));
        Assert.That((await Sacuvani()).NoviRok, Is.Null);
    }

    [Test]
    public async Task Dorada_BezRokaIliSaProslimRokom_Invalid()
    {
        Assert.That((await Objavi(_w.TeacherId, ReviewOutcome.PotrebnaDorada)).Error,
            Is.EqualTo(ReviewErrors.NoviRokRequired));
        Assert.That((await Objavi(_w.TeacherId, ReviewOutcome.PotrebnaDorada, DateTime.UtcNow.AddMinutes(-1))).Error,
            Is.EqualTo(ReviewErrors.NoviRokRequired));
        Assert.That((await Sacuvani()).State, Is.EqualTo(ReviewState.Nacrt));
    }

    [Test]
    public async Task NepoznatIshod_Invalid()
    {
        Assert.That((await Objavi(_w.TeacherId, (ReviewOutcome)99)).Error, Is.EqualTo(ReviewErrors.InvalidInput));
    }

    [Test]
    public async Task Student_NeMozeDaObjavi()
    {
        Assert.That((await Objavi(_w.StudentId, ReviewOutcome.Prihvacen)).Error, Is.EqualTo(ReviewErrors.Forbidden));
        Assert.That((await Sacuvani()).State, Is.EqualTo(ReviewState.Nacrt));
    }

    [Test]
    public async Task NastavnikSaDrugogIzvodjenja_NeMozeDaObjavi()
    {
        Assert.That((await Objavi(_w.OtherOfferingTeacherId, ReviewOutcome.Prihvacen)).Error, Is.EqualTo(ReviewErrors.Forbidden));
    }

    [Test]
    public async Task DrugiAngazovanNastavnik_NeObjavljujeTudjNacrt()
    {
        Assert.That((await Objavi(_w.SecondTeacherId, ReviewOutcome.Prihvacen)).Error, Is.EqualTo(ReviewErrors.Forbidden));
    }

    [Test]
    public async Task PredajaBezNacrta_NotFound()
    {
        var bezNacrta = _w.AddSubmission();

        Assert.That((await Objavi(_w.TeacherId, ReviewOutcome.Prihvacen, radId: bezNacrta)).Error, Is.EqualTo(ReviewErrors.NotFound));
    }

    [Test]
    public async Task PrazanRadId_Invalid()
    {
        Assert.That((await Objavi(_w.TeacherId, ReviewOutcome.Prihvacen, radId: Guid.Empty)).Error, Is.EqualTo(ReviewErrors.InvalidInput));
    }

    [Test]
    public async Task NullKomanda_InvalidInput_BezIzuzetka()
    {
        Assert.That((await _w.PublishHandler().HandleAsync(null)).Error, Is.EqualTo(ReviewErrors.InvalidInput));
    }

    [Test]
    public async Task DrugaObjava_AlreadyPublished()
    {
        await Objavi(_w.TeacherId, ReviewOutcome.Prihvacen);

        Assert.That((await Objavi(_w.TeacherId, ReviewOutcome.Prihvacen)).Error, Is.EqualTo(ReviewErrors.AlreadyPublished));
    }
}
