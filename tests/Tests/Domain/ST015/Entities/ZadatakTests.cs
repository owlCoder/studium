using NUnit.Framework;
using Studium.Domain.ST015.Entities;

namespace Studium.Tests.Domain.ST015;

[TestFixture]
public class ZadatakTests
{
    [Test]
    public void EvaluirajPredaju_PrimerIzSpecifikacije_AnaBlagovremenaDrugiStudentOdbijen()
    {
        // Arrange
        var zadatak = new Zadatak(Guid.NewGuid(), new DateTime(2026, 11, 10, 23, 59, 0));
        var anaRok = new StudentZadatakRok(Guid.NewGuid(), zadatak.Id);
        anaRok.PostaviPojedinacniRok(new DateTime(2026, 11, 12, 23, 59, 0));
        var vremePredaje = new DateTime(2026, 11, 11, 12, 0, 0);

        // Act
        var ishodAna = zadatak.EvaluirajPredaju(vremePredaje, anaRok);
        var ishodDrugiStudent = zadatak.EvaluirajPredaju(vremePredaje);

        // Assert
        Assert.That(ishodAna.Prihvacena, Is.True);
        Assert.That(ishodAna.Zakasnela, Is.False);
        Assert.That(ishodAna.Kasnjenje, Is.EqualTo(TimeSpan.Zero));
        Assert.That(ishodDrugiStudent.Prihvacena, Is.False);
    }

    [Test]
    public void EvaluirajPredaju_TacnoUTrenutkuRoka_SmatraSeBlagovremenom()
    {
        // Arrange
        var rok = new DateTime(2026, 11, 10, 23, 59, 0);
        var zadatak = new Zadatak(Guid.NewGuid(), rok);

        // Act
        var ishod = zadatak.EvaluirajPredaju(rok);

        // Assert
        Assert.That(ishod.Prihvacena, Is.True);
        Assert.That(ishod.Zakasnela, Is.False);
        Assert.That(ishod.Kasnjenje, Is.EqualTo(TimeSpan.Zero));
    }

    [Test]
    public void EvaluirajPredaju_ZakasnelaPredajaDozvoljena_PrihvataIBeleziKasnjenje()
    {
        // Arrange
        var rok = new DateTime(2026, 11, 10, 20, 0, 0);
        var zadatak = new Zadatak(Guid.NewGuid(), rok);
        zadatak.DozvoliZakasnelePredaje(new DateTime(2026, 11, 12, 20, 0, 0));

        // Act
        var ishod = zadatak.EvaluirajPredaju(new DateTime(2026, 11, 11, 22, 0, 0));

        // Assert
        Assert.That(ishod.Prihvacena, Is.True);
        Assert.That(ishod.Zakasnela, Is.True);
        Assert.That(ishod.Kasnjenje, Is.EqualTo(TimeSpan.FromHours(26)));
    }

    [Test]
    public void EvaluirajPredaju_PrekoracenDodatniDatumZaKasnjenje_OdbijaPredaju()
    {
        // Arrange
        var rok = new DateTime(2026, 11, 10, 20, 0, 0);
        var zadatak = new Zadatak(Guid.NewGuid(), rok);
        zadatak.DozvoliZakasnelePredaje(new DateTime(2026, 11, 12, 20, 0, 0));

        // Act
        var ishod = zadatak.EvaluirajPredaju(new DateTime(2026, 11, 12, 20, 1, 0));

        // Assert
        Assert.That(ishod.Prihvacena, Is.False);
        Assert.That(ishod.Zakasnela, Is.True);
        Assert.That(ishod.RazlogOdbijanja, Is.Not.Empty);
    }

    [Test]
    public void DozvoliZakasnelePredaje_DatumPreZajednickogRoka_BacaInvalidOperationException()
    {
        // Arrange
        var rok = new DateTime(2026, 11, 10, 20, 0, 0);
        var zadatak = new Zadatak(Guid.NewGuid(), rok);

        // Act & Assert
        Assert.Throws<InvalidOperationException>(() =>
            zadatak.DozvoliZakasnelePredaje(new DateTime(2026, 11, 10, 19, 59, 0)));
    }

    [Test]
    public void PromeniZajednickiRok_ValidanNoviRok_AzuriraZajednickiRok()
    {
        // Arrange
        var zadatak = new Zadatak(Guid.NewGuid(), new DateTime(2026, 11, 10, 20, 0, 0));
        var noviRok = new DateTime(2026, 11, 14, 20, 0, 0);

        // Act
        zadatak.PromeniZajednickiRok(noviRok);

        // Assert
        Assert.That(zadatak.ZajednickiRok, Is.EqualTo(noviRok));
    }

    [Test]
    public void PromeniZajednickiRok_PosleDodatnogDatumaZaKasnjenje_BacaInvalidOperationException()
    {
        // Arrange
        var zadatak = new Zadatak(Guid.NewGuid(), new DateTime(2026, 11, 10, 20, 0, 0));
        zadatak.DozvoliZakasnelePredaje(new DateTime(2026, 11, 12, 20, 0, 0));

        // Act & Assert
        Assert.Throws<InvalidOperationException>(() =>
            zadatak.PromeniZajednickiRok(new DateTime(2026, 11, 13, 20, 0, 0)));
    }

    [Test]
    public void ZabraniZakasnelePredaje_ResetujeGranicuKasnjenja()
    {
        // Arrange
        var zadatak = new Zadatak(Guid.NewGuid(), new DateTime(2026, 11, 10, 20, 0, 0));
        zadatak.DozvoliZakasnelePredaje(new DateTime(2026, 11, 12, 20, 0, 0));

        // Act
        zadatak.ZabraniZakasnelePredaje();

        // Assert
        Assert.That(zadatak.DozvoljenoKasnjenje, Is.False);
        Assert.That(zadatak.DodatniDatumZaKasnjenje, Is.Null);
    }
}