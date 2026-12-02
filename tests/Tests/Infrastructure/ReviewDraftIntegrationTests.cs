using System;
using System.Threading.Tasks;
using Xunit;
using Studium.Application;
using Studium.Domain.Enums;
using Studium.Infrastructure;

namespace Studium.Tests.Infrastructure
{
    public class ReviewDraftIntegrationTests
    {
        [Fact]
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
            Assert.True(await saveDraftHandler.HandleAsync(createCmd));

            // 2. Drugi nastavnik ne može da izmeni tuđi nacrt
            var strangerUpdateCmd = new SaveReviewDraftCommand
            {
                RadId = radId,
                Komentar = "Neovlašćena izmena",
                AutorId = strangerAutorId,
                Outcome = ReviewOutcome.Prihvacen
            };
            Assert.False(await saveDraftHandler.HandleAsync(strangerUpdateCmd));

            // 3. Vlasnik menja svoj nacrt
            var ownerUpdateCmd = new SaveReviewDraftCommand
            {
                RadId = radId,
                Komentar = "Doradjen komentar pre objave",
                AutorId = ownerAutorId,
                Outcome = ReviewOutcome.Prihvacen
            };
            Assert.True(await saveDraftHandler.HandleAsync(ownerUpdateCmd));

            var draftBeforePublish = await repository.GetByRadIdAsync(radId);
            Assert.NotNull(draftBeforePublish);
            Assert.Equal(ReviewState.Nacrt, draftBeforePublish!.State);
            Assert.Equal("Doradjen komentar pre objave", draftBeforePublish.Komentar);

            // 4. Drugi nastavnik ne može da objavi tuđi nacrt
            var strangerPublishCmd = new PublishReviewCommand
            {
                RadId = radId,
                AutorId = strangerAutorId,
                Outcome = ReviewOutcome.Prihvacen
            };
            Assert.False(await publishHandler.HandleAsync(strangerPublishCmd));

            // 5. Vlasnik objavljuje pregled i završava ocenjivanje
            var ownerPublishCmd = new PublishReviewCommand
            {
                RadId = radId,
                AutorId = ownerAutorId,
                Outcome = ReviewOutcome.Prihvacen
            };
            Assert.True(await publishHandler.HandleAsync(ownerPublishCmd));

            var publishedReview = await repository.GetByRadIdAsync(radId);
            Assert.NotNull(publishedReview);
            Assert.Equal(ReviewState.Objavljen, publishedReview!.State);
            Assert.Equal(ReviewOutcome.Prihvacen, publishedReview.Outcome);

            // 6. Nakon objave više nije moguća izmena niti ponovno objavljivanje
            Assert.False(await saveDraftHandler.HandleAsync(ownerUpdateCmd));
            Assert.False(await publishHandler.HandleAsync(ownerPublishCmd));
        }
    }
}