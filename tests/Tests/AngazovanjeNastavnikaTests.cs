using System;
using Domain.Common;
using NUnit.Framework;
using Studium.Domain.Courses;

namespace Studium.Tests.Domain
{
    [TestFixture]
    public class AngazovanjeNastavnikaTests
    {
        private static readonly DateTime Pocetak = new DateTime(2026, 10, 1, 8, 0, 0, DateTimeKind.Utc);

        private static AngazovanjeNastavnika Novo(
            Guid izvodjenje, UlogaNaPredmetu uloga = UlogaNaPredmetu.OdgovorniNastavnik)
        {
            var rezultat = AngazovanjeNastavnika.Kreiraj(izvodjenje, Guid.NewGuid(), uloga, Pocetak);
            Assert.That(rezultat.IsSuccess, Is.True, rezultat.Error);
            return rezultat.Value!;
        }

        private static void OcekujOdbijanje(Result rezultat, string dioPoruke)
        {
            Assert.That(rezultat.IsFailure, Is.True);
            Assert.That(rezultat.Error, Does.Contain(dioPoruke));
        }

        // --- Kreiranje ---

        [Test]
        public void Kreiraj_ValidniPodaci_VracaAktivnoAngazovanje()
        {
            var izvodjenje = Guid.NewGuid();
            var korisnik = Guid.NewGuid();

            var rezultat = AngazovanjeNastavnika.Kreiraj(izvodjenje, korisnik, UlogaNaPredmetu.Asistent, Pocetak);

            Assert.That(rezultat.IsSuccess, Is.True);
            var a = rezultat.Value!;
            Assert.That(a.Id, Is.Not.EqualTo(Guid.Empty));
            Assert.That(a.IzvodjenjeId, Is.EqualTo(izvodjenje));
            Assert.That(a.KorisnikId, Is.EqualTo(korisnik));
            Assert.That(a.UlogaNaPredmetu, Is.EqualTo(UlogaNaPredmetu.Asistent));
            Assert.That(a.Aktivno, Is.True);
        }

        [Test]
        public void Kreiraj_PrazanIzvodjenjeId_Odbija()
        {
            var rezultat = AngazovanjeNastavnika.Kreiraj(Guid.Empty, Guid.NewGuid(), UlogaNaPredmetu.Nastavnik, Pocetak);

            OcekujOdbijanje(rezultat, "Izvođenje je obavezno");
            Assert.That(rezultat.Value, Is.Null);
        }

        [Test]
        public void Kreiraj_PrazanKorisnikId_Odbija()
        {
            var rezultat = AngazovanjeNastavnika.Kreiraj(Guid.NewGuid(), Guid.Empty, UlogaNaPredmetu.Nastavnik, Pocetak);

            OcekujOdbijanje(rezultat, "Korisnik je obavezan");
        }

        [Test]
        public void Kreiraj_NepoznataUloga_Odbija()
        {
            var rezultat = AngazovanjeNastavnika.Kreiraj(Guid.NewGuid(), Guid.NewGuid(), (UlogaNaPredmetu)99, Pocetak);

            OcekujOdbijanje(rezultat, "Nepoznata uloga");
        }

        [Test]
        public void Kreiraj_PodrazumevanoVreme_Odbija()
        {
            var rezultat = AngazovanjeNastavnika.Kreiraj(Guid.NewGuid(), Guid.NewGuid(), UlogaNaPredmetu.Nastavnik, default);

            OcekujOdbijanje(rezultat, "Početak angažovanja je obavezan");
        }

        // --- Prekid angažovanja ---

        [Test]
        public void Prekini_Aktivno_PostavljaKrajIOstavljaIdentitet()
        {
            var a = Novo(Guid.NewGuid(), UlogaNaPredmetu.Asistent);
            var id = a.Id;
            var korisnik = a.KorisnikId;

            var rezultat = a.Prekini(Pocetak.AddDays(10));

            Assert.That(rezultat.IsSuccess, Is.True);
            Assert.That(a.Aktivno, Is.False);
            Assert.That(a.KrajUtc, Is.EqualTo(Pocetak.AddDays(10)));
            Assert.That(a.Id, Is.EqualTo(id));
            Assert.That(a.KorisnikId, Is.EqualTo(korisnik));
        }

        [Test]
        public void Prekini_VecPrekinuto_Odbija()
        {
            var a = Novo(Guid.NewGuid(), UlogaNaPredmetu.Asistent);
            a.Prekini(Pocetak.AddDays(1));

            var rezultat = a.Prekini(Pocetak.AddDays(2));

            OcekujOdbijanje(rezultat, "već prekinuto");
            Assert.That(a.KrajUtc, Is.EqualTo(Pocetak.AddDays(1)));
        }

        [Test]
        public void Prekini_KrajPrePocetka_OdbijaIOstavljaAktivnim()
        {
            var a = Novo(Guid.NewGuid(), UlogaNaPredmetu.Asistent);

            var rezultat = a.Prekini(Pocetak.AddDays(-1));

            OcekujOdbijanje(rezultat, "Kraj ne može biti pre početka");
            Assert.That(a.Aktivno, Is.True);
        }

        // --- Pravilo dodele ---

        [Test]
        public void ProveriDodjelu_KorisnikVecAktivanNaIzvodjenju_Odbija()
        {
            var izvodjenje = Guid.NewGuid();
            var postojece = Novo(izvodjenje, UlogaNaPredmetu.Nastavnik);

            var rezultat = OdgovorniNastavnikPravila.ProveriDodjelu(new[] { postojece }, izvodjenje, postojece.KorisnikId);

            OcekujOdbijanje(rezultat, "već angažovan");
        }

        [Test]
        public void ProveriDodjelu_IstiKorisnikNaDrugomIzvodjenju_Dozvoljava()
        {
            var postojece = Novo(Guid.NewGuid(), UlogaNaPredmetu.Nastavnik);

            var rezultat = OdgovorniNastavnikPravila.ProveriDodjelu(new[] { postojece }, Guid.NewGuid(), postojece.KorisnikId);

            Assert.That(rezultat.IsSuccess, Is.True);
        }

        [Test]
        public void ProveriDodjelu_PrethodnoAngazovanjePrekinuto_Dozvoljava()
        {
            var izvodjenje = Guid.NewGuid();
            var staro = Novo(izvodjenje, UlogaNaPredmetu.Nastavnik);
            staro.Prekini(Pocetak.AddDays(5));

            var rezultat = OdgovorniNastavnikPravila.ProveriDodjelu(new[] { staro }, izvodjenje, staro.KorisnikId);

            Assert.That(rezultat.IsSuccess, Is.True);
        }

        [Test]
        public void ProveriDodjelu_SpisakNijeZadat_OdbijaBezIzuzetka()
        {
            var rezultat = OdgovorniNastavnikPravila.ProveriDodjelu(null, Guid.NewGuid(), Guid.NewGuid());

            OcekujOdbijanje(rezultat, "Spisak angažovanja nije zadat");
        }

        // --- Pravilo prekida: bar jedan odgovorni ---

        [Test]
        public void ProveriPrekid_JedinOdgovorniNaAktivnomIzvodjenju_Odbija()
        {
            var izvodjenje = Guid.NewGuid();
            var odgovorni = Novo(izvodjenje);
            var asistent = Novo(izvodjenje, UlogaNaPredmetu.Asistent);

            var rezultat = OdgovorniNastavnikPravila.ProveriPrekid(new[] { odgovorni, asistent }, odgovorni, true);

            OcekujOdbijanje(rezultat, "najmanje jednog odgovornog");
        }

        [Test]
        public void ProveriPrekid_PostojiDrugiAktivniOdgovorni_Dozvoljava()
        {
            var izvodjenje = Guid.NewGuid();
            var prvi = Novo(izvodjenje);
            var drugi = Novo(izvodjenje);

            var rezultat = OdgovorniNastavnikPravila.ProveriPrekid(new[] { prvi, drugi }, prvi, true);

            Assert.That(rezultat.IsSuccess, Is.True);
        }

        [Test]
        public void ProveriPrekid_DrugiOdgovorniVecPrekinut_Odbija()
        {
            var izvodjenje = Guid.NewGuid();
            var prvi = Novo(izvodjenje);
            var drugi = Novo(izvodjenje);
            drugi.Prekini(Pocetak.AddDays(1));

            var rezultat = OdgovorniNastavnikPravila.ProveriPrekid(new[] { prvi, drugi }, prvi, true);

            OcekujOdbijanje(rezultat, "najmanje jednog odgovornog");
        }

        [Test]
        public void ProveriPrekid_OdgovorniNaDrugomIzvodjenju_NeBrojiSe()
        {
            var prvi = Novo(Guid.NewGuid());
            var tudji = Novo(Guid.NewGuid());

            var rezultat = OdgovorniNastavnikPravila.ProveriPrekid(new[] { prvi, tudji }, prvi, true);

            OcekujOdbijanje(rezultat, "najmanje jednog odgovornog");
        }

        [Test]
        public void ProveriPrekid_Asistent_UvekDozvoljava()
        {
            var izvodjenje = Guid.NewGuid();
            var odgovorni = Novo(izvodjenje);
            var asistent = Novo(izvodjenje, UlogaNaPredmetu.Asistent);

            var rezultat = OdgovorniNastavnikPravila.ProveriPrekid(new[] { odgovorni, asistent }, asistent, true);

            Assert.That(rezultat.IsSuccess, Is.True);
        }

        [Test]
        public void ProveriPrekid_IzvodjenjeNijeAktivno_DozvoljavaPrekidJedinogOdgovornog()
        {
            var odgovorni = Novo(Guid.NewGuid());

            var rezultat = OdgovorniNastavnikPravila.ProveriPrekid(new[] { odgovorni }, odgovorni, false);

            Assert.That(rezultat.IsSuccess, Is.True);
        }

        [Test]
        public void ProveriPrekid_VecPrekinutoAngazovanje_Odbija()
        {
            var izvodjenje = Guid.NewGuid();
            var a = Novo(izvodjenje, UlogaNaPredmetu.Asistent);
            a.Prekini(Pocetak.AddDays(1));

            var rezultat = OdgovorniNastavnikPravila.ProveriPrekid(new[] { a }, a, true);

            OcekujOdbijanje(rezultat, "već prekinuto");
        }

        [Test]
        public void ProveriPrekid_AngazovanjeNijeZadato_OdbijaBezIzuzetka()
        {
            var rezultat = OdgovorniNastavnikPravila.ProveriPrekid(Array.Empty<AngazovanjeNastavnika>(), null, true);

            OcekujOdbijanje(rezultat, "Angažovanje za prekid nije zadato");
        }

        // --- Pravilo: odgovorni nastavnik ne može ukloniti sebe ---

        [Test]
        public void OdgovorniUklanjaSebe_DokNijeOdredjenDrugi_Odbija()
        {
            var izvodjenje = Guid.NewGuid();
            var petar = Novo(izvodjenje); // jedini odgovorni

            var rezultat = OdgovorniNastavnikPravila.ProveriPrekid(new[] { petar }, petar, true);

            OcekujOdbijanje(rezultat, "Prvo odredite drugog odgovornog");
            Assert.That(petar.Aktivno, Is.True);
        }

        [Test]
        public void OdgovorniUklanjaSebe_NakonDodjeleDrugog_Dozvoljava()
        {
            var izvodjenje = Guid.NewGuid();
            var petar = Novo(izvodjenje);
            var ana = Novo(izvodjenje); // admin je dodijelio drugog odgovornog

            var provjera = OdgovorniNastavnikPravila.ProveriPrekid(new[] { petar, ana }, petar, true);
            var prekid = petar.Prekini(Pocetak.AddDays(30));

            Assert.That(provjera.IsSuccess, Is.True);
            Assert.That(prekid.IsSuccess, Is.True);
            Assert.That(petar.Aktivno, Is.False);
            Assert.That(ana.Aktivno, Is.True);
        }
    }
}
