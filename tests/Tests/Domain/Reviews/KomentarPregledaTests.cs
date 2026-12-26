using System;
using NUnit.Framework;
using Domain.Reviews;
using Domain.Reviews.Services;

public class KomentarPregledaTests
{
    [Test]
    public void Kreiraj_KomentarSaValidnimPodacima_UspesnoKreira()
    {
        // Arrange & Act
        var result = KomentarPregledaService.Kreiraj("Proveriti sintaksnu analizu", 1);

        // Assert
        Assert.That(result.IsSuccess, Is.True);
        var komentar = result.Value!;
        Assert.That(komentar.Id, Is.Not.EqualTo(Guid.Empty));
        Assert.That(komentar.Tekst, Is.EqualTo("Proveriti sintaksnu analizu"));
        Assert.That(komentar.RedniBroj, Is.EqualTo(1));
    }

    [TestCase("")]
    [TestCase("   ")]
    [TestCase(null)]
    public void Kreiraj_KomentarPrazanTekst_VracaEmptyComment(string? tekst)
    {
        var result = KomentarPregledaService.Kreiraj(tekst, 1);

        Assert.That(result.IsSuccess, Is.False);
        Assert.That(result.Error, Is.EqualTo(ReviewErrors.EmptyComment));
        Assert.That(result.Value, Is.Null);
    }
}
