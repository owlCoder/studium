using System;
using Studium.Domain.Enums;
using Studium.Domain.Models;
using Xunit;

namespace Studium.Domain.Tests
{
    public class PregledRadaTests
    {
        [Fact]
        public void Kreiraj_SaValidnimRadId_CuvaIdPredaje()
        {
            var radId = Guid.NewGuid();

            var pregled = new PregledRada(radId, "Nacrt komentara", "nastavnik1");

            Assert.Equal(radId, pregled.RadId);
            Assert.Equal(ReviewState.Nacrt, pregled.State);
        }

        [Fact]
        public void Objavi_PotrebnaDoradaBezRoka_BacaIzuzetak()
        {
            var pregled = new PregledRada(Guid.NewGuid(), "Potrebne izmene", "nastavnik1");

            Assert.Throws<InvalidOperationException>(() =>
                pregled.Objavi(ReviewOutcome.PotrebnaDorada, noviRok: null));
        }

        [Fact]
        public void Objavi_PotrebnaDoradaSaValidnimRokom_UspesnoObjavljuje()
        {
            var pregled = new PregledRada(Guid.NewGuid(), "Potrebne izmene", "nastavnik1");
            var noviRok = DateTime.UtcNow.AddDays(5);

            pregled.Objavi(ReviewOutcome.PotrebnaDorada, noviRok);

            Assert.Equal(ReviewState.Objavljen, pregled.State);
            Assert.Equal(ReviewOutcome.PotrebnaDorada, pregled.Outcome);
            Assert.Equal(noviRok, pregled.NoviRok);
        }

        [Fact]
        public void Objavi_Prihvacen_UspesnoObjavljujeBezRoka()
        {
            var pregled = new PregledRada(Guid.NewGuid(), "Odličan rad", "nastavnik1");

            pregled.Objavi(ReviewOutcome.Prihvacen);

            Assert.Equal(ReviewState.Objavljen, pregled.State);
            Assert.Equal(ReviewOutcome.Prihvacen, pregled.Outcome);
            Assert.Null(pregled.NoviRok);
        }
    }
}