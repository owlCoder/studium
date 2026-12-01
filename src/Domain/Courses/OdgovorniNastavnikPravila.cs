using System;
using System.Collections.Generic;
using System.Linq;
using Domain.Common;

namespace Studium.Domain.Courses
{
    /// <summary>
    /// ST-005: pravila koja zavise od skupa angažovanja jednog izvođenja.
    /// Čiste funkcije bez pristupa bazi; skup angažovanja i stanje izvođenja (ST-004) dobijaju se spolja.
    /// </summary>
    public static class OdgovorniNastavnikPravila
    {
        /// <summary>
        /// Ista osoba ne može imati dva aktivna angažovanja na istom izvođenju
        /// (projektna odluka tima; nije eksplicitno u specifikaciji).
        /// </summary>
        public static Result ProveriDodjelu(
            IEnumerable<AngazovanjeNastavnika>? postojecaAngazovanja,
            Guid izvodjenjeId,
            Guid korisnikId)
        {
            if (postojecaAngazovanja is null)
                return Result.Failure("Spisak angažovanja nije zadat.");

            bool vecAngazovan = postojecaAngazovanja.Any(a =>
                a.Aktivno && a.IzvodjenjeId == izvodjenjeId && a.KorisnikId == korisnikId);

            return vecAngazovan
                ? Result.Failure("Korisnik je već angažovan na ovom izvođenju.")
                : Result.Success();
        }

        /// <summary>
        /// Aktivno izvođenje mora imati bar jednog odgovornog nastavnika. Zato se prekid poslednjeg
        /// aktivnog odgovornog odbija, što pokriva i slučaj kada odgovorni pokuša da ukloni sebe.
        /// </summary>
        public static Result ProveriPrekid(
            IEnumerable<AngazovanjeNastavnika>? angazovanjaIzvodjenja,
            AngazovanjeNastavnika? zaPrekid,
            bool izvodjenjeJeAktivno)
        {
            if (angazovanjaIzvodjenja is null)
                return Result.Failure("Spisak angažovanja nije zadat.");
            if (zaPrekid is null)
                return Result.Failure("Angažovanje za prekid nije zadato.");

            if (!zaPrekid.Aktivno)
                return Result.Failure("Angažovanje je već prekinuto.");

            if (!izvodjenjeJeAktivno || zaPrekid.UlogaNaPredmetu != UlogaNaPredmetu.OdgovorniNastavnik)
                return Result.Success();

            bool postojiDrugiOdgovorni = angazovanjaIzvodjenja.Any(a =>
                a.Aktivno
                && a.IzvodjenjeId == zaPrekid.IzvodjenjeId
                && a.UlogaNaPredmetu == UlogaNaPredmetu.OdgovorniNastavnik
                && a.Id != zaPrekid.Id);

            return postojiDrugiOdgovorni
                ? Result.Success()
                : Result.Failure(
                    "Aktivno izvođenje mora imati najmanje jednog odgovornog nastavnika. " +
                    "Prvo odredite drugog odgovornog.");
        }
    }
}
