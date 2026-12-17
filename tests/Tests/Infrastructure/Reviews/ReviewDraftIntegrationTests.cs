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
        Assert.That(await save.HandleAsync(new SaveReviewDraftCommand
        {
            RadId = w.SubmissionId, Komentar = "Početni nacrt", AutorId = w.TeacherId, Outcome = ReviewOutcome.PotrebnaDorada
        }), Is.EqualTo(ReviewCommandResult.Success));

        // 2. Student ne vidi nacrt.
        var preObjave = await get.HandleAsync(new GetPublishedReviewQuery { RadId = w.SubmissionId, KorisnikId = w.StudentId });
        Assert.That(preObjave.Access, Is.EqualTo(ReviewAccess.Allowed));
        Assert.That(preObjave.Review, Is.Null);

        // 3. Drugi nastavnik ne može da objavi tuđi nacrt.
        Assert.That(await publish.HandleAsync(new PublishReviewCommand
        {
            RadId = w.SubmissionId, AutorId = w.SecondTeacherId, Outcome = ReviewOutcome.Prihvacen
        }), Is.EqualTo(ReviewCommandResult.Forbidden));

        // 4. Vlasnik menja nacrt i objavljuje.
        var izmena = new SaveReviewDraftCommand
        {
            RadId = w.SubmissionId, Komentar = "Dorađen komentar", AutorId = w.TeacherId, Outcome = ReviewOutcome.Prihvacen
        };
        Assert.That(await save.HandleAsync(izmena), Is.EqualTo(ReviewCommandResult.Success));
        var objava = new PublishReviewCommand { RadId = w.SubmissionId, AutorId = w.TeacherId, Outcome = ReviewOutcome.Prihvacen };
        Assert.That(await publish.HandleAsync(objava), Is.EqualTo(ReviewCommandResult.Success));

        // 5. Student vidi objavljen pregled.
        var uvid = await get.HandleAsync(new GetPublishedReviewQuery { RadId = w.SubmissionId, KorisnikId = w.StudentId });
        Assert.That(uvid.Review, Is.Not.Null);
        Assert.That(uvid.Review!.Komentar, Is.EqualTo("Dorađen komentar"));
        Assert.That(uvid.Review.Outcome, Is.EqualTo(ReviewOutcome.Prihvacen));

        // 6. Posle objave nema izmene ni ponovne objave.
        Assert.That(await save.HandleAsync(izmena), Is.EqualTo(ReviewCommandResult.AlreadyPublished));
        Assert.That(await publish.HandleAsync(objava), Is.EqualTo(ReviewCommandResult.AlreadyPublished));
    }
}
