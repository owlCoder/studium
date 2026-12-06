using System;
using Domain.Reviews;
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
        public void Objavi_PotrebnaDoradaBezRoka_BacaIzuzetak()
        {
            var pregled = new PregledRada(Guid.NewGuid(), "Potrebne izmene", "nastavnik1");

            Assert.Throws<InvalidOperationException>(() =>
                pregled.Objavi(ReviewOutcome.PotrebnaDorada, noviRok: null));
        }

        [Test]
        public void Objavi_PotrebnaDoradaSaValidnimRokom_UspesnoObjavljuje()
        {
            var pregled = new PregledRada(Guid.NewGuid(), "Potrebne izmene", "nastavnik1");
            var noviRok = DateTime.UtcNow.AddDays(5);

            pregled.Objavi(ReviewOutcome.PotrebnaDorada, noviRok);

            Assert.That(pregled.State, Is.EqualTo(ReviewState.Objavljen));
            Assert.That(pregled.Outcome, Is.EqualTo(ReviewOutcome.PotrebnaDorada));
            Assert.That(pregled.NoviRok, Is.EqualTo(noviRok));
        }

        [Test]
        public void Objavi_Prihvacen_UspesnoObjavljujeBezRoka()
        {
            var pregled = new PregledRada(Guid.NewGuid(), "Odličan rad", "nastavnik1");

            pregled.Objavi(ReviewOutcome.Prihvacen);

            Assert.That(pregled.State, Is.EqualTo(ReviewState.Objavljen));
            Assert.That(pregled.Outcome, Is.EqualTo(ReviewOutcome.Prihvacen));
            Assert.That(pregled.NoviRok, Is.Null);
        }

        [Test]
        public void Objavi_PrihvacenSaNovimRokom_BacaIzuzetakIOstajeNacrt()
        {
            var pregled = new PregledRada(Guid.NewGuid(), "Odličan rad", "nastavnik1");

            Assert.Throws<InvalidOperationException>(() =>
                pregled.Objavi(ReviewOutcome.Prihvacen, DateTime.UtcNow.AddDays(5)));
            Assert.That(pregled.State, Is.EqualTo(ReviewState.Nacrt));
            Assert.That(pregled.NoviRok, Is.Null);
        }
    }
}
