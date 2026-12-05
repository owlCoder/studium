using System;
using System.Threading.Tasks;
using NUnit.Framework;
using Studium.Domain.Enums;
using Studium.Domain.Models;
using Studium.Infrastructure;

namespace Studium.Tests
{
    public class InMemoryReviewRepositoryTests
    {
        [Test]
        public async Task AddAsync_DodajeNoviPregled_UkolikoNePostoji()
        {
            var repo = new InMemoryReviewRepository();
            var radId = Guid.NewGuid();
            var pregled = new PregledRada(radId, "Neki komentar", "Autor123", ReviewOutcome.Prihvacen);

            await repo.AddAsync(pregled);
            var sacuvani = await repo.GetByRadIdAsync(radId);

            Assert.That(sacuvani, Is.Not.Null);
            Assert.That(sacuvani!.Komentar, Is.EqualTo("Neki komentar"));
            Assert.That(sacuvani.AutorId, Is.EqualTo("Autor123"));
        }

        [Test]
        public async Task UpdateAsync_AzuriraPostojeciPregled()
        {
            var repo = new InMemoryReviewRepository();
            var radId = Guid.NewGuid();
            var pregled = new PregledRada(radId, "Stari", "Autor1");
            await repo.AddAsync(pregled);

            pregled.AzurirajNacrt("Novi", "Autor1", ReviewOutcome.Prihvacen);
            await repo.UpdateAsync(pregled);
            var sacuvani = await repo.GetByRadIdAsync(radId);

            Assert.That(sacuvani, Is.Not.Null);
            Assert.That(sacuvani!.Komentar, Is.EqualTo("Novi"));
            Assert.That(sacuvani.Outcome, Is.EqualTo(ReviewOutcome.Prihvacen));
        }
    }
}