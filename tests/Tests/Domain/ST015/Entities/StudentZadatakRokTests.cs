using NUnit.Framework;
using Studium.Domain.ST015.Entities;

namespace Studium.Tests.Domain.ST015;

[TestFixture]
public class StudentZadatakRokTests
{
    [Test]
    public void IzracunajPrimenljiviRok_ImaPojedinacniRok_VracaPojedinacni()
    {
        // Arrange
        var studentRok = new StudentZadatakRok(Guid.NewGuid(), Guid.NewGuid());
        var zajednickiRok = new DateTime(2026, 11, 10);
        var pojedinacniRok = new DateTime(2026, 11, 12);
        studentRok.PostaviPojedinacniRok(pojedinacniRok);

        // Act
        var rezultat = studentRok.IzracunajPrimenljiviRok(zajednickiRok);

        // Assert
        Assert.That(rezultat, Is.EqualTo(pojedinacniRok));
    }

    [Test]
    public void IzracunajPrimenljiviRok_NemaPojedinacniRok_VracaZajednicki()
    {
        // Arrange
        var studentRok = new StudentZadatakRok(Guid.NewGuid(), Guid.NewGuid());
        var zajednickiRok = new DateTime(2026, 11, 10);

        // Act
        var rezultat = studentRok.IzracunajPrimenljiviRok(zajednickiRok);

        // Assert
        Assert.That(rezultat, Is.EqualTo(zajednickiRok));
    }

    [Test]
    public void IzracunajPrimenljiviRok_RokDoradeVaziSamoZaDoradu()
    {
        // Arrange
        var studentRok = new StudentZadatakRok(Guid.NewGuid(), Guid.NewGuid());
        var zajednickiRok = new DateTime(2026, 11, 10);
        var pojedinacniRok = new DateTime(2026, 11, 12);
        var rokDorade = new DateTime(2026, 11, 15);
        studentRok.PostaviPojedinacniRok(pojedinacniRok);
        studentRok.PostaviRokDorade(rokDorade);

        // Act
        var redovniRezultat = studentRok.IzracunajPrimenljiviRok(zajednickiRok, jeDorada: false);
        var doradaRezultat = studentRok.IzracunajPrimenljiviRok(zajednickiRok, jeDorada: true);

        // Assert
        Assert.That(redovniRezultat, Is.EqualTo(pojedinacniRok));
        Assert.That(doradaRezultat, Is.EqualTo(rokDorade));
    }

    [Test]
    public void UkloniPojedinacniRok_VracaNaZajednickiRok()
    {
        // Arrange
        var studentRok = new StudentZadatakRok(Guid.NewGuid(), Guid.NewGuid());
        var zajednickiRok = new DateTime(2026, 11, 10);
        studentRok.PostaviPojedinacniRok(new DateTime(2026, 11, 12));

        // Act
        studentRok.UkloniPojedinacniRok();
        var rezultat = studentRok.IzracunajPrimenljiviRok(zajednickiRok);

        // Assert
        Assert.That(studentRok.PojedinacniRok, Is.Null);
        Assert.That(studentRok.ImaAktivnoProduzenje(zajednickiRok), Is.False);
        Assert.That(rezultat, Is.EqualTo(zajednickiRok));
    }
}