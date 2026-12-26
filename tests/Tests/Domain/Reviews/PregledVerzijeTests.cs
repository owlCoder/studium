using System;
using NUnit.Framework;
using Domain.Reviews;

namespace Tests.Domain.Reviews
{
    [TestFixture]
    public class PregledVerzijeTests
    {
        [Test]
        public void Pregled_PamtiIdKonkretneVerzijePredaje()
        {
            
            var verzija1 = new VerzijaPredaje(Guid.NewGuid(), Guid.NewGuid(), 1);
            
            var pregled = PregledVerzije.Kreiraj(Guid.NewGuid(), verzija1.Id, "Dobar rad", "Prihvaćen").Value!;

            // Da li je sačuvan tačan ID te konkretne predaje
            Assert.That(pregled.SubmissionId, Is.EqualTo(verzija1.Id), 
                "Pregled mora pamtiti ID konkretne verzije predaje.");
        }

        [Test]
        public void NovaVerzijaPredaje_NeMenjaVezuPostojecegPregleda()
        {
            
            var prvaVerzija = new VerzijaPredaje(Guid.NewGuid(), Guid.NewGuid(), 1);
            var pregled = PregledVerzije.Kreiraj(Guid.NewGuid(), prvaVerzija.Id, "Ima grešaka", "Dorada").Value!;

        
            var novaVerzija = new VerzijaPredaje(Guid.NewGuid(), prvaVerzija.ZadatakId, 2);

            
            Assert.That(pregled.SubmissionId, Is.EqualTo(prvaVerzija.Id), 
                "Veza postojećeg pregleda mora ostati netaknuta.");
            
            
            Assert.That(pregled.SubmissionId, Is.Not.EqualTo(novaVerzija.Id), 
                "Nova verzija predaje ne sme da promeni vezu na već postojećem pregledu.");
        }

        [Test]
        public void Kreiraj_BezIdVerzije_VracaMissingSubmissionVersion()
        {
            var result = PregledVerzije.Kreiraj(Guid.NewGuid(), Guid.Empty, "Komentar", "Prihvaćen");
            var dorada = PregledVerzije.KreirajDoradu(Guid.NewGuid(), Guid.Empty, "Komentar", DateTime.UtcNow.AddDays(2));

            Assert.That(result.Error, Is.EqualTo(ReviewErrors.MissingSubmissionVersion));
            Assert.That(dorada.Error, Is.EqualTo(ReviewErrors.MissingSubmissionVersion));
        }

        [Test]
        public void KreirajDoradu_PostavljaRokIObjavu()
        {
            var rok = DateTime.UtcNow.AddDays(2);

            var pregled = PregledVerzije.KreirajDoradu(Guid.NewGuid(), Guid.NewGuid(), "Doraditi", rok).Value!;

            Assert.That(pregled.Ishod, Is.EqualTo("Potrebna dorada"));
            Assert.That(pregled.NoviRok, Is.EqualTo(rok));
            Assert.That(pregled.JeObjavljen, Is.True);
        }
    }
}
