using System;
using System.Threading.Tasks;
using NUnit.Framework;
using Studium.Application;
using Studium.Domain.Enums;
using Studium.Infrastructure;

namespace Studium.Tests.Infrastructure
{
    public class ReviewDraftIntegrationTests
    {
        [Test]
        public async Task FullFlow_SaveDraft_UpdateDraft_PublishReview_BlocksSubsequentEdits()
        {
            var repository = new InMemoryReviewRepository();
            var saveDraftHandler = new SaveReviewDraftHandler(repository);
            var publishHandler = new PublishReviewHandler(repository);

            var radId = Guid.NewGuid();
            var ownerAutorId = Guid.NewGuid().ToString();
            var strangerAutorId = Guid.NewGuid().ToString();

            // 1. Nastavnik čuva početni nacrt
            var createCmd = new SaveReviewDraftCommand
            {
                RadId = radId,
                Komentar = "Početni nacrt komentara",
                AutorId = ownerAutorId,
                Outcome = ReviewOutcome.PotrebnaDorada
            };
            Assert.That(await saveDraftHandler.HandleAsync(createCmd), Is.True);

            // 2. Drugi nastavnik ne može da izmeni tuđi nacrt
            var strangerUpdateCmd = new SaveReviewDraftCommand
            {
                RadId = radId,
                Komentar = "Neovlašćena izmena",
                AutorId = strangerAutorId,
                Outcome = ReviewOutcome.Prihvacen
            };
            Assert.That(await saveDraftHandler.HandleAsync(strangerUpdateCmd), Is.False);

            // 3. Vlasnik menja svoj nacrt
            var ownerUpdateCmd = new SaveReviewDraftCommand
            {
                RadId = radId,
                Komentar = "Doradjen komentar pre objave",
                AutorId = ownerAutorId,
                Outcome = ReviewOutcome.Prihvacen
            };
            Assert.That(await saveDraftHandler.HandleAsync(ownerUpdateCmd), Is.True);

            var draftBeforePublish = await repository.GetByRadIdAsync(radId);
            Assert.That(draftBeforePublish, Is.Not.Null);
            Assert.That(draftBeforePublish!.State, Is.EqualTo(ReviewState.Nacrt));
            Assert.That(draftBeforePublish.Komentar, Is.EqualTo("Doradjen komentar pre objave"));

            // 4. Drugi nastavnik ne može da objavi tuđi nacrt
            var strangerPublishCmd = new PublishReviewCommand
            {
                RadId = radId,
                AutorId = strangerAutorId,
                Outcome = ReviewOutcome.Prihvacen
            };
            Assert.That(await publishHandler.HandleAsync(strangerPublishCmd), Is.False);

            // 5. Vlasnik objavljuje pregled i završava ocenjivanje
            var ownerPublishCmd = new PublishReviewCommand
            {
                RadId = radId,
                AutorId = ownerAutorId,
                Outcome = ReviewOutcome.Prihvacen
            };
            Assert.That(await publishHandler.HandleAsync(ownerPublishCmd), Is.True);

            var publishedReview = await repository.GetByRadIdAsync(radId);
            Assert.That(publishedReview, Is.Not.Null);
            Assert.That(publishedReview!.State, Is.EqualTo(ReviewState.Objavljen));
            Assert.That(publishedReview.Outcome, Is.EqualTo(ReviewOutcome.Prihvacen));

            // 6. Nakon objave više nije moguća izmena niti ponovno objavljivanje
            Assert.That(await saveDraftHandler.HandleAsync(ownerUpdateCmd), Is.False);
            Assert.That(await publishHandler.HandleAsync(ownerPublishCmd), Is.False);
        }
    }
}