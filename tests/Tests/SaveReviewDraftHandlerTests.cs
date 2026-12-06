using System;
using System.Threading.Tasks;
using NUnit.Framework;
using Studium.Application;
using Studium.Domain.Enums;
using Studium.Domain.Models;
using Studium.Infrastructure;

namespace Studium.Tests
{
    public class SaveReviewDraftHandlerTests
    {
        [Test]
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

            Assert.That(uspesno, Is.True);
            Assert.That(sacuvani, Is.Not.Null);
            Assert.That(sacuvani!.State, Is.EqualTo(ReviewState.Nacrt));
            Assert.That(sacuvani.AutorId, Is.EqualTo("NastavnikMika"));
        }

        [TestCase("", "Nastavnik1")]
        [TestCase("Dobar rad", "")]
        [TestCase(null, "Nastavnik1")]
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

            Assert.That(uspesno, Is.False);
            Assert.That(stanjeNakonPokusaja, Is.Not.Null);
            Assert.That(stanjeNakonPokusaja!.Komentar, Is.EqualTo("Originalni komentar"));
            Assert.That(stanjeNakonPokusaja.AutorId, Is.EqualTo("OriginalniAutor"));
            Assert.That(stanjeNakonPokusaja.Outcome, Is.EqualTo(ReviewOutcome.PotrebnaDorada));
        }

        [Test]
        public async Task HandleAsync_OdbijaPrazanRadId_INistaNeCuva()
        {
            var repo = new InMemoryReviewRepository();
            var handler = new SaveReviewDraftHandler(repo);

            var uspesno = await handler.HandleAsync(new SaveReviewDraftCommand
            {
                Komentar = "Komentar bez rada",
                AutorId = "Nastavnik1"
            });

            Assert.That(uspesno, Is.False);
            Assert.That(await repo.GetAllByRadIdAsync(Guid.Empty), Is.Empty);
        }

        [Test]
        public async Task PublishHandler_OdbijaPrazanRadId()
        {
            var publish = new PublishReviewHandler(new InMemoryReviewRepository());

            var uspesno = await publish.HandleAsync(new PublishReviewCommand
            {
                AutorId = "Nastavnik1",
                Outcome = ReviewOutcome.Prihvacen
            });

            Assert.That(uspesno, Is.False);
        }

        [Test]
        public async Task HandleAsync_IstovremenoCuvanjeRazlicitihAutora_SamoJedanNacrtIJedanVlasnik()
        {
            var repo = new InMemoryReviewRepository();
            var handler = new SaveReviewDraftHandler(repo);
            var radId = Guid.NewGuid();
            var autori = Enumerable.Range(1, 20).Select(i => $"Nastavnik{i}").ToArray();

            var rezultati = await Task.WhenAll(autori.Select(autor => Task.Run(() =>
                handler.HandleAsync(new SaveReviewDraftCommand
                {
                    RadId = radId,
                    Komentar = $"Komentar {autor}",
                    AutorId = autor
                }))));

            var svi = await repo.GetAllByRadIdAsync(radId);
            var pobednik = autori[Array.IndexOf(rezultati, true)];

            Assert.That(rezultati.Count(r => r), Is.EqualTo(1));
            Assert.That(svi, Has.Count.EqualTo(1));
            Assert.That(svi[0].AutorId, Is.EqualTo(pobednik));
            Assert.That(svi[0].Komentar, Is.EqualTo($"Komentar {pobednik}"));
        }
}
}
