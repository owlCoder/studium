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
    public class GetPublishedReviewHandlerTests
    {
        [Test]
        public async Task HandleAsync_KadaJePregledObjavljen_StudentVidiKomentarIIshod()
        {
            // Arrange (Pozitivan test)
            var radId = Guid.NewGuid();
            var pregled = new PregledRada(radId, "Odličan rad, sve jasno struktuirano.", "nastavnik1", null);
            pregled.Objavi(ReviewOutcome.Prihvacen, null);

            var repoMock = new Mock<Studium.Application.Interfaces.Repositories.IReviewRepository>();
            repoMock.Setup(r => r.GetByRadIdAsync(radId, It.IsAny<CancellationToken>()))
                    .ReturnsAsync(pregled);

            var handler = new GetPublishedReviewHandler(repoMock.Object);

            // Act
            var rezultat = await handler.HandleAsync(new GetPublishedReviewQuery { RadId = radId });

            // Assert
            Assert.IsNotNull(rezultat);
            Assert.AreEqual(radId, rezultat!.RadId);
            Assert.AreEqual("Odličan rad, sve jasno struktuirano.", rezultat.Komentar);
            Assert.AreEqual(ReviewOutcome.Prihvacen, rezultat.Outcome);
            Assert.AreEqual("nastavnik1", rezultat.AutorId);
        }

        [Test]
        public async Task HandleAsync_KadaJePregledSamoNacrt_StudentNeVidiPregled()
        {
            // Arrange (Negativan test - student ne sme da vidi nacrt)
            var radId = Guid.NewGuid();
            var nacrt = new PregledRada(radId, "Radna verzija komentara.", "nastavnik1", ReviewOutcome.PotrebnaDorada);

            var repoMock = new Mock<Studium.Application.Interfaces.Repositories.IReviewRepository>();
            repoMock.Setup(r => r.GetByRadIdAsync(radId, It.IsAny<CancellationToken>()))
                    .ReturnsAsync(nacrt);

            var handler = new GetPublishedReviewHandler(repoMock.Object);

            // Act
            var rezultat = await handler.HandleAsync(new GetPublishedReviewQuery { RadId = radId });

            // Assert
            Assert.IsNull(rezultat);
        }

        [Test]
        public async Task HandleAsync_KadaPregledNePostoji_VracaNull()
        {
            // Arrange (Negativan test)
            var radId = Guid.NewGuid();
            var repoMock = new Mock<Studium.Application.Interfaces.Repositories.IReviewRepository>();
            repoMock.Setup(r => r.GetByRadIdAsync(radId, It.IsAny<CancellationToken>()))
                    .ReturnsAsync((PregledRada?)null);

            var handler = new GetPublishedReviewHandler(repoMock.Object);

            // Act
            var rezultat = await handler.HandleAsync(new GetPublishedReviewQuery { RadId = radId });

            // Assert
            Assert.IsNull(rezultat);
        }
    }
}