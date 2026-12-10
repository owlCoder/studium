using NUnit.Framework;
using Studium.Domain.ST015.Entities;

namespace Studium.Tests.Domain.ST015;

[TestFixture]
public sealed class DeadlineBusinessRulesTests
{
    [Test]
    public void StudentZadatakRok_NeprihvataPrazneIdentifikatore()
    {
        Assert.Throws<ArgumentException>(() =>
            new StudentZadatakRok(Guid.Empty, Guid.NewGuid()));
        Assert.Throws<ArgumentException>(() =>
            new StudentZadatakRok(Guid.NewGuid(), Guid.Empty));
    }

    [Test]
    public void StudentZadatakRok_NeprihvataPodrazumevaniDatumIcuvaPrethodniRok()
    {
        var rok = new StudentZadatakRok(Guid.NewGuid(), Guid.NewGuid());
        var postojeciRok = new DateTime(2026, 12, 15, 12, 0, 0, DateTimeKind.Utc);
        rok.PostaviPojedinacniRok(postojeciRok);

        Assert.Throws<ArgumentException>(() => rok.PostaviPojedinacniRok(default));
        Assert.That(rok.PojedinacniRok, Is.EqualTo(postojeciRok));

        rok.PostaviRokDorade(postojeciRok);
        Assert.Throws<ArgumentException>(() => rok.PostaviRokDorade(default));
        Assert.That(rok.RokDorade, Is.EqualTo(postojeciRok));
    }

    [Test]
    public void Zadatak_NeprihvataPrazanIdIPodrazumevaniRok()
    {
        Assert.Throws<ArgumentException>(() =>
            new Zadatak(Guid.Empty, new DateTime(2026, 12, 15)));
        Assert.Throws<ArgumentException>(() =>
            new Zadatak(Guid.NewGuid(), default));
    }

    [Test]
    public void DozvoliZakasnelePredaje_DodatniDatumMoraBitiStrogoPosleZajednickogRoka()
    {
        var zajednickiRok = new DateTime(2026, 12, 15, 12, 0, 0, DateTimeKind.Utc);
        var zadatak = new Zadatak(Guid.NewGuid(), zajednickiRok);

        Assert.Throws<InvalidOperationException>(() => zadatak.DozvoliZakasnelePredaje(zajednickiRok));
        Assert.Throws<InvalidOperationException>(() => zadatak.DozvoliZakasnelePredaje(zajednickiRok.AddTicks(-1)));
        Assert.That(zadatak.DozvoljenoKasnjenje, Is.False);
        Assert.That(zadatak.DodatniDatumZaKasnjenje, Is.Null);
    }

    [Test]
    public void EvaluirajPredaju_TacnoNaPrimenljivomRoku_PrihvataKaoBlagovremenu()
    {
        var rok = new DateTime(2026, 12, 15, 12, 0, 0, DateTimeKind.Utc);
        var zadatak = new Zadatak(Guid.NewGuid(), rok);

        var rezultat = zadatak.EvaluirajPredaju(rok);

        Assert.Multiple(() =>
        {
            Assert.That(rezultat.Prihvacena, Is.True);
            Assert.That(rezultat.Zakasnela, Is.False);
            Assert.That(rezultat.Kasnjenje, Is.EqualTo(TimeSpan.Zero));
        });
    }

    [Test]
    public void EvaluirajPredaju_JedanTickPosleRokaBezKasnjenja_OdbijaPredaju()
    {
        var rok = new DateTime(2026, 12, 15, 12, 0, 0, DateTimeKind.Utc);
        var zadatak = new Zadatak(Guid.NewGuid(), rok);

        var rezultat = zadatak.EvaluirajPredaju(rok.AddTicks(1));

        Assert.Multiple(() =>
        {
            Assert.That(rezultat.Prihvacena, Is.False);
            Assert.That(rezultat.Zakasnela, Is.True);
            Assert.That(rezultat.Kasnjenje, Is.EqualTo(TimeSpan.FromTicks(1)));
            Assert.That(rezultat.RazlogOdbijanja, Is.Not.Empty);
        });
    }

    [Test]
    public void EvaluirajPredaju_TacnoNaDodatnomDatumu_PrihvataZakasneluPredaju()
    {
        var rok = new DateTime(2026, 12, 15, 12, 0, 0, DateTimeKind.Utc);
        var dodatniDatum = rok.AddDays(2);
        var zadatak = new Zadatak(Guid.NewGuid(), rok);
        zadatak.DozvoliZakasnelePredaje(dodatniDatum);

      var rezultat = zadatak.EvaluirajPredaju(dodatniDatum);

        Assert.Multiple(() =>
        {
            Assert.That(rezultat.Prihvacena, Is.True);
            Assert.That(rezultat.Zakasnela, Is.True);
            Assert.That(rezultat.Kasnjenje, Is.EqualTo(TimeSpan.FromDays(2)));
        });
    }

    [Test]
    public void EvaluirajPredaju_JedanTickPosleDodatnogDatuma_OdbijaPredaju()
    {
        var rok = new DateTime(2026, 12, 15, 12, 0, 0, DateTimeKind.Utc);
        var dodatniDatum = rok.AddDays(2);
        var zadatak = new Zadatak(Guid.NewGuid(), rok);
        zadatak.DozvoliZakasnelePredaje(dodatniDatum);

        var rezultat = zadatak.EvaluirajPredaju(dodatniDatum.AddTicks(1));

        Assert.That(rezultat.Prihvacena, Is.False);
        Assert.That(rezultat.RazlogOdbijanja, Is.Not.Empty);
    }

    [Test]
    public void EvaluirajPredaju_PojedinacniRokKasnijiOdDodatnogDatuma_PrimenjujeKasnijiRok()
    {
        var zajednickiRok = new DateTime(2026, 12, 15, 12, 0, 0, DateTimeKind.Utc);
        var pojedinacniRok = zajednickiRok.AddDays(4);
        var dodatniDatum = zajednickiRok.AddDays(2);
        var zadatak = new Zadatak(Guid.NewGuid(), zajednickiRok);
        zadatak.DozvoliZakasnelePredaje(dodatniDatum);

        var studentRok = new StudentZadatakRok(Guid.NewGuid(), zadatak.Id);
        studentRok.PostaviPojedinacniRok(pojedinacniRok);

        var rezultat = zadatak.EvaluirajPredaju(pojedinacniRok.AddHours(-1), studentRok);

        Assert.Multiple(() =>
        {
            Assert.That(rezultat.Prihvacena, Is.True);
            Assert.That(rezultat.Zakasnela, Is.False);
            Assert.That(rezultat.PrimenljiviRedovniRok, Is.EqualTo(pojedinacniRok));
        });
    }

    [Test]
    public void EvaluirajPredaju_PojedinacniRokZaDrugiZadatak_BacaArgumentException()
    {
       var zadatak = new Zadatak(Guid.NewGuid(), new DateTime(2026, 12, 15));
        var rokDrugogZadatka = new StudentZadatakRok(Guid.NewGuid(), Guid.NewGuid());

        Assert.Throws<ArgumentException>(() =>
            zadatak.EvaluirajPredaju(new DateTime(2026, 12, 14), rokDrugogZadatka));
    }

    [Test]
    public void EvaluirajPredaju_PodrazumevanoVremePredaje_BacaArgumentException()
    {
        var zadatak = new Zadatak(Guid.NewGuid(), new DateTime(2026, 12, 15));

        Assert.Throws<ArgumentException>(() => zadatak.EvaluirajPredaju(default));
    }
}