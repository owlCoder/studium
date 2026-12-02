using System;
using System.Threading.Tasks;
using Xunit;
using Studium.Domain.Enums;
using Studium.Domain.Models;
using Studium.Infrastructure;

namespace Studium.Tests
{
    public class InMemoryReviewRepositoryTests
    {
        [Fact]
        public async Task AddAsync_DodajeNoviPregled_UkolikoNePostoji()
        {
            var repo = new InMemoryReviewRepository();
            var radId = Guid.NewGuid();
            var pregled = new PregledRada(radId, "Neki komentar", "Autor123", ReviewOutcome.Prihvacen);

            await repo.AddAsync(pregled);
            var sacuvani = await repo.GetByRadIdAsync(radId);

            Assert.NotNull(sacuvani);
            Assert.Equal("Neki komentar", sacuvani!.Komentar);
            Assert.Equal("Autor123", sacuvani.AutorId);
        }

        [Fact]
        public async Task UpdateAsync_AzuriraPostojeciPregled()
        {
            var repo = new InMemoryReviewRepository();
            var radId = Guid.NewGuid();
            var pregled = new PregledRada(radId, "Stari", "Autor1");
            await repo.AddAsync(pregled);

            pregled.AzurirajNacrt("Novi", "Autor1", ReviewOutcome.Prihvacen);
            await repo.UpdateAsync(pregled);
            var sacuvani = await repo.GetByRadIdAsync(radId);

            Assert.NotNull(sacuvani);
            Assert.Equal("Novi", sacuvani!.Komentar);
            Assert.Equal(ReviewOutcome.Prihvacen, sacuvani.Outcome);
        }
    }
}