using Application.Reviews;
using Domain.Reviews;
using NUnit.Framework;
using Tests.Application.Reviews;

namespace Tests.Infrastructure.Reviews;

public class ReviewDraftIntegrationTests
{
    [Test]
    public async Task CeoTok_Nacrt_Izmena_Objava_Uvid_ZatimZakljucano()
    {
        var w = new ReviewTestWorld();
        var save = w.SaveHandler();
        var publish = w.PublishHandler();
        var get = w.GetHandler();

        // 1. Angažovan nastavnik čuva početni nacrt.
        Assert.That((await save.HandleAsync(new SaveReviewDraftCommand
        {
            RadId = w.SubmissionId, Komentar = "Početni nacrt", AutorId = w.TeacherId, Outcome = ReviewOutcome.PotrebnaDorada
        })).IsSuccess, Is.True);

        // 2. Student ne vidi nacrt.
        var preObjave = await get.HandleAsync(new GetPublishedReviewQuery { RadId = w.SubmissionId, KorisnikId = w.StudentId });
        Assert.That(preObjave.Error, Is.EqualTo(ReviewErrors.NotPublished));

        // 3. Drugi nastavnik ne može da objavi tuđi nacrt.
        Assert.That((await publish.HandleAsync(new PublishReviewCommand
        {
            RadId = w.SubmissionId, AutorId = w.SecondTeacherId, Outcome = ReviewOutcome.Prihvacen
        })).Error, Is.EqualTo(ReviewErrors.Forbidden));

        // 4. Vlasnik menja nacrt i objavljuje.
        var izmena = new SaveReviewDraftCommand
        {
            RadId = w.SubmissionId, Komentar = "Dorađen komentar", AutorId = w.TeacherId, Outcome = ReviewOutcome.Prihvacen
        };
        Assert.That((await save.HandleAsync(izmena)).IsSuccess, Is.True);
        var objava = new PublishReviewCommand { RadId = w.SubmissionId, AutorId = w.TeacherId, Outcome = ReviewOutcome.Prihvacen };
        Assert.That((await publish.HandleAsync(objava)).IsSuccess, Is.True);

        // 5. Student vidi objavljen pregled.
        var uvid = await get.HandleAsync(new GetPublishedReviewQuery { RadId = w.SubmissionId, KorisnikId = w.StudentId });
        Assert.That(uvid.IsSuccess, Is.True);
        Assert.That(uvid.Value!.Komentar, Is.EqualTo("Dorađen komentar"));
        Assert.That(uvid.Value.Outcome, Is.EqualTo(ReviewOutcome.Prihvacen));

        // 6. Posle objave nema izmene ni ponovne objave.
        Assert.That((await save.HandleAsync(izmena)).Error, Is.EqualTo(ReviewErrors.AlreadyPublished));
        Assert.That((await publish.HandleAsync(objava)).Error, Is.EqualTo(ReviewErrors.AlreadyPublished));
    }
}
