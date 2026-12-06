using System;
using NUnit.Framework;
using Studium.Domain.Models;

public class KomentarPregledaTests
{
    [Test]
    public void Kreiraj_KomentarSaValidnimPodacima_UspesnoKreira()
    {
        // Arrange & Act
        var komentar = new KomentarPregleda("Proveriti sintaksnu analizu", 1);

        // Assert
        Assert.That(komentar.Id, Is.Not.EqualTo(Guid.Empty));
        Assert.That(komentar.Tekst, Is.EqualTo("Proveriti sintaksnu analizu"));
        Assert.That(komentar.RedniBroj, Is.EqualTo(1));
    }

    [Test]
    public void Kreiraj_KomentarPrazanTekst_BacaIzuzetak()
    {
        // Arrange & Act & Assert
        Assert.Throws<ArgumentException>(() => new KomentarPregleda("", 1));
        Assert.Throws<ArgumentException>(() => new KomentarPregleda("   ", 2));
    }
}