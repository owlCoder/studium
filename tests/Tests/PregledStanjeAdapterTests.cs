using System;
using System.Threading;
using System.Threading.Tasks;
using Moq;
using NUnit.Framework;
using Studium.Application.Reviews;
using Studium.Domain.Enums;
using Studium.Domain.Models;

namespace Studium.Tests.Application
{
    [TestFixture]
    public class PregledStanjeAdapterTests
    {
        [Test]
        public async Task DobaviStanjePregledaAsync_KadaJeObjavljenaDorada_DozvoljavaNovuPredajuZaST013()
        {
            // Arrange (Pozitivan test integracije sa ST-013)
            var radId = Guid.NewGuid();
            var noviRok = DateTime.UtcNow.AddDays(5);

            var pregled = new PregledRada(radId, "Potrebno dopuniti testove.", "nastavnik1", ReviewOutcome.PotrebnaDorada);
            pregled.Objavi(ReviewOutcome.PotrebnaDorada, noviRok);

            var repoMock = new Mock<Studium.Application.Interfaces.Repositories.IReviewRepository>();
            repoMock.Setup(r => r.GetByRadIdAsync(radId, It.IsAny<CancellationToken>()))
                    .ReturnsAsync(pregled);

            var adapter = new PregledStanjeAdapter(repoMock.Object);

            // Act
            var stanje = await adapter.DobaviStanjePregledaAsync(radId);

            // Assert
            Assert.IsTrue(stanje.ImaObjavljenPregled);
            Assert.AreEqual(ReviewState.Objavljen, stanje.Stanje);
            Assert.AreEqual(ReviewOutcome.PotrebnaDorada, stanje.Ishod);
            Assert.IsTrue(stanje.DozvoljenaDorada);
            Assert.AreEqual(noviRok, stanje.NoviRok);
        }

        [Test]
        public async Task DobaviStanjePregledaAsync_KadaJeSamoNacrt_NeOtkrivaNacrtModuluST013()
        {
            // Arrange (Negativan test integracije - nacrt se ne sme prikazati kao objavljen)
            var radId = Guid.NewGuid();
            var nacrt = new PregledRada(radId, "Nacrt komentara.", "nastavnik1", ReviewOutcome.PotrebnaDorada);

            var repoMock = new Mock<Studium.Application.Interfaces.Repositories.IReviewRepository>();
            repoMock.Setup(r => r.GetByRadIdAsync(radId, It.IsAny<CancellationToken>()))
                    .ReturnsAsync(nacrt);

            var adapter = new PregledStanjeAdapter(repoMock.Object);

            // Act
            var stanje = await adapter.DobaviStanjePregledaAsync(radId);

            // Assert
            Assert.IsFalse(stanje.ImaObjavljenPregled);
            Assert.IsNull(stanje.Stanje);
            Assert.IsNull(stanje.Ishod);
            Assert.IsFalse(stanje.DozvoljenaDorada);
            Assert.IsNull(stanje.NoviRok);
        }
    }
}