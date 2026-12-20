using System;
using System.Threading.Tasks;
using NUnit.Framework;
using Domain.Reviews;
using Domain.Reviews.Services;
using Infrastructure.Reviews;

namespace Tests.Infrastructure.Reviews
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

            Assert.That(PregledRadaService.AzurirajNacrt(pregled, "Novi", "Autor1", ReviewOutcome.Prihvacen).IsSuccess, Is.True);
            Assert.That((await repo.UpdateAsync(pregled)).IsSuccess, Is.True);
            var sacuvani = await repo.GetByRadIdAsync(radId);

            Assert.That(sacuvani, Is.Not.Null);
            Assert.That(sacuvani!.Komentar, Is.EqualTo("Novi"));
            Assert.That(sacuvani.Outcome, Is.EqualTo(ReviewOutcome.Prihvacen));
        }

        [Test]
        public async Task AddAsync_DrugiPregledZaIstiRad_OdbijaINeDuplira()
        {
            var repo = new InMemoryReviewRepository();
            var radId = Guid.NewGuid();

            var prvi = await repo.AddAsync(new PregledRada(radId, "Prvi", "Autor1"));
            var drugi = await repo.AddAsync(new PregledRada(radId, "Drugi", "Autor2"));
            var svi = await repo.GetAllByRadIdAsync(radId);

            Assert.That(prvi.IsSuccess, Is.True);
            Assert.That(drugi.Error, Is.EqualTo(ReviewErrors.AlreadyExists));
            Assert.That(svi, Has.Count.EqualTo(1));
            Assert.That(svi[0].AutorId, Is.EqualTo("Autor1"));
        }

        [Test]
        public async Task GetById_IGetByRadId_VracajuIstiPregled_ANepostojeciNull()
        {
            var repo = new InMemoryReviewRepository();
            var pregled = new PregledRada(Guid.NewGuid(), "Komentar", "Autor1");
            await repo.AddAsync(pregled);

            Assert.That(await repo.GetByIdAsync(pregled.Id), Is.SameAs(pregled));
            Assert.That(await repo.GetByRadIdAsync(pregled.RadId), Is.SameAs(pregled));
            Assert.That(await repo.GetByIdAsync(Guid.NewGuid()), Is.Null);
            Assert.That(await repo.GetByRadIdAsync(Guid.NewGuid()), Is.Null);
            Assert.That(await repo.GetAllByRadIdAsync(Guid.NewGuid()), Is.Empty);
        }

        [Test]
        public async Task UpdateAsync_NepostojeciPregled_VracaNotFoundINeDodajeNista()
        {
            var repo = new InMemoryReviewRepository();
            var pregled = new PregledRada(Guid.NewGuid(), "Komentar", "Autor1");

            var result = await repo.UpdateAsync(pregled);

            Assert.That(result.Error, Is.EqualTo(ReviewErrors.NotFound));
            Assert.That(await repo.GetByRadIdAsync(pregled.RadId), Is.Null);
            Assert.That(await repo.GetByIdAsync(pregled.Id), Is.Null);
        }
}
}
