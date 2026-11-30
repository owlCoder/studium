using System;
using System.Threading.Tasks;
using Xunit;
using Studium.Application;
using Studium.Domain.Enums;
using Studium.Domain.Models;
using Studium.Infrastructure;

namespace Studium.Tests
{
    public class SaveReviewDraftHandlerTests
    {
        [Fact]
        public async Task HandleAsync_KreiraNoviNacrt_I_BeleziAutora_KadaPregledNePostoji()
        {
            var repo = new InMemoryReviewRepository();
            var handler = new SaveReviewDraftHandler(repo);
            var radId = Guid.NewGuid();

            var komanda = new SaveReviewDraftCommand
            {
                RadId = radId,
                Komentar = "Detaljan pregled rada",
                AutorId = "NastavnikMika",
                Outcome = ReviewOutcome.Prihvacen
            };

            var uspesno = await handler.HandleAsync(komanda);
            var sacuvani = await repo.GetByRadIdAsync(radId);

            Assert.True(uspesno);
            Assert.NotNull(sacuvani);
            Assert.Equal(ReviewState.Nacrt, sacuvani!.State);
            Assert.Equal("NastavnikMika", sacuvani.AutorId);
        }

        [Theory]
        [InlineData("", "Nastavnik1")]
        [InlineData("Dobar rad", "")]
        [InlineData(null, "Nastavnik1")]
        public async Task HandleAsync_OdbijaUnos_KadaNedostajuPodaci_NeMenjaPostojeceStanje(string? neispravanKomentar, string? neispravanAutor)
        {
            var repo = new InMemoryReviewRepository();
            var radId = Guid.NewGuid();

            var pocetnoStanje = new PregledRada(radId, "Originalni komentar", "OriginalniAutor", ReviewOutcome.PotrebnaDorada);
            await repo.AddAsync(pocetnoStanje);

            var handler = new SaveReviewDraftHandler(repo);
            var neispravnaKomanda = new SaveReviewDraftCommand
            {
                RadId = radId,
                Komentar = neispravanKomentar,
                AutorId = neispravanAutor
            };

            var uspesno = await handler.HandleAsync(neispravnaKomanda);
            var stanjeNakonPokusaja = await repo.GetByRadIdAsync(radId);

            Assert.False(uspesno);
            Assert.NotNull(stanjeNakonPokusaja);
            Assert.Equal("Originalni komentar", stanjeNakonPokusaja!.Komentar);
            Assert.Equal("OriginalniAutor", stanjeNakonPokusaja.AutorId);
            Assert.Equal(ReviewOutcome.PotrebnaDorada, stanjeNakonPokusaja.Outcome);
        }
    }
}