using System;
using Domain.Reviews;
using Domain.Reviews.Services;
using NUnit.Framework;

namespace Tests.Domain.Reviews
{
    public class PregledRadaTests
    {
        [Test]
        public void Kreiraj_SaValidnimRadId_CuvaIdPredaje()
        {
            var radId = Guid.NewGuid();

            var pregled = new PregledRada(radId, "Nacrt komentara", "nastavnik1");

            Assert.That(pregled.RadId, Is.EqualTo(radId));
            Assert.That(pregled.State, Is.EqualTo(ReviewState.Nacrt));
        }

        [Test]
        public void Objavi_PotrebnaDoradaBezRoka_VracaNoviRokRequiredIOstajeNacrt()
        {
            var pregled = new PregledRada(Guid.NewGuid(), "Potrebne izmene", "nastavnik1");

            var result = PregledRadaService.Objavi(pregled, ReviewOutcome.PotrebnaDorada, noviRok: null);

            Assert.That(result.Error, Is.EqualTo(ReviewErrors.NoviRokRequired));
            Assert.That(pregled.State, Is.EqualTo(ReviewState.Nacrt));
        }

        [Test]
        public void Objavi_PotrebnaDoradaSaRokomUProslosti_VracaNoviRokRequired()
        {
            var pregled = new PregledRada(Guid.NewGuid(), "Potrebne izmene", "nastavnik1");

            var result = PregledRadaService.Objavi(pregled, ReviewOutcome.PotrebnaDorada, DateTime.UtcNow.AddMinutes(-1));

            Assert.That(result.Error, Is.EqualTo(ReviewErrors.NoviRokRequired));
        }

        [Test]
        public void Objavi_PotrebnaDoradaSaValidnimRokom_UspesnoObjavljuje()
        {
            var pregled = new PregledRada(Guid.NewGuid(), "Potrebne izmene", "nastavnik1");
            var noviRok = DateTime.UtcNow.AddDays(5);

            var result = PregledRadaService.Objavi(pregled, ReviewOutcome.PotrebnaDorada, noviRok);

            Assert.That(result.IsSuccess, Is.True);
            Assert.That(pregled.State, Is.EqualTo(ReviewState.Objavljen));
            Assert.That(pregled.Outcome, Is.EqualTo(ReviewOutcome.PotrebnaDorada));
            Assert.That(pregled.NoviRok, Is.EqualTo(noviRok));
        }

        [Test]
        public void Objavi_Prihvacen_UspesnoObjavljujeBezRoka()
        {
            var pregled = new PregledRada(Guid.NewGuid(), "Odličan rad", "nastavnik1");

            var result = PregledRadaService.Objavi(pregled, ReviewOutcome.Prihvacen);

            Assert.That(result.IsSuccess, Is.True);
            Assert.That(pregled.State, Is.EqualTo(ReviewState.Objavljen));
            Assert.That(pregled.Outcome, Is.EqualTo(ReviewOutcome.Prihvacen));
            Assert.That(pregled.NoviRok, Is.Null);
        }

        [Test]
        public void Objavi_PrihvacenSaNovimRokom_VracaNoviRokNotAllowedIOstajeNacrt()
        {
            var pregled = new PregledRada(Guid.NewGuid(), "Odličan rad", "nastavnik1");

            var result = PregledRadaService.Objavi(pregled, ReviewOutcome.Prihvacen, DateTime.UtcNow.AddDays(5));

            Assert.That(result.Error, Is.EqualTo(ReviewErrors.NoviRokNotAllowed));
            Assert.That(pregled.State, Is.EqualTo(ReviewState.Nacrt));
            Assert.That(pregled.NoviRok, Is.Null);
        }

        [Test]
        public void Objavi_DrugiPut_VracaAlreadyPublishedINeMenjaIshod()
        {
            var pregled = new PregledRada(Guid.NewGuid(), "Odličan rad", "nastavnik1");
            PregledRadaService.Objavi(pregled, ReviewOutcome.Prihvacen);

            var result = PregledRadaService.Objavi(pregled, ReviewOutcome.PotrebnaDorada, DateTime.UtcNow.AddDays(5));

            Assert.That(result.Error, Is.EqualTo(ReviewErrors.AlreadyPublished));
            Assert.That(pregled.Outcome, Is.EqualTo(ReviewOutcome.Prihvacen));
            Assert.That(pregled.NoviRok, Is.Null);
        }

        [Test]
        public void AzurirajNacrt_Nacrt_UspesnoMenja()
        {
            var pregled = new PregledRada(Guid.NewGuid(), "Stari", "nastavnik1");

            var result = PregledRadaService.AzurirajNacrt(pregled, "Novi", "nastavnik1", ReviewOutcome.Prihvacen);

            Assert.That(result.IsSuccess, Is.True);
            Assert.That(pregled.Komentar, Is.EqualTo("Novi"));
        }

        [Test]
        public void AzurirajNacrt_ObjavljenPregled_VracaAlreadyPublishedINeMenja()
        {
            var pregled = new PregledRada(Guid.NewGuid(), "Konačan", "nastavnik1");
            PregledRadaService.Objavi(pregled, ReviewOutcome.Prihvacen);

            var result = PregledRadaService.AzurirajNacrt(pregled, "Kasna izmena", "nastavnik1", ReviewOutcome.Prihvacen);

            Assert.That(result.Error, Is.EqualTo(ReviewErrors.AlreadyPublished));
            Assert.That(pregled.Komentar, Is.EqualTo("Konačan"));
        }

        [Test]
        public void DodajStavkuKomentara_ValidanTekst_Dodaje_PrazanVracaEmptyComment()
        {
            var pregled = new PregledRada(Guid.NewGuid(), "Komentar", "nastavnik1");

            var ok = PregledRadaService.DodajStavkuKomentara(pregled, "Proveriti testove", 1);
            var prazan = PregledRadaService.DodajStavkuKomentara(pregled, "   ", 2);

            Assert.That(ok.IsSuccess, Is.True);
            Assert.That(prazan.Error, Is.EqualTo(ReviewErrors.EmptyComment));
            Assert.That(pregled.StavkeKomentara, Has.Count.EqualTo(1));
        }
    }
}
