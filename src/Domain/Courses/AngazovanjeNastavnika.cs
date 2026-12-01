using System;
using Domain.Common;

namespace Studium.Domain.Courses
{
    /// <summary>
    /// ST-005: angažovanje jednog korisnika na jednom izvođenju predmeta.
    /// Domenski entitet sa invarijantama; ne zavisi od drugih slojeva.
    /// Angažovanje se ne briše nego prekida (KrajUtc), da autorstvo ranijih zapisa ostane očuvano.
    /// Greške se vraćaju kao Result (ADR-0005), bez bacanja izuzetaka.
    /// </summary>
    public sealed class AngazovanjeNastavnika
    {
        public Guid Id { get; private set; }
        public Guid IzvodjenjeId { get; private set; }
        public Guid KorisnikId { get; private set; }
        public UlogaNaPredmetu UlogaNaPredmetu { get; private set; }
        public DateTime PocetakUtc { get; private set; }
        public DateTime? KrajUtc { get; private set; }

        public bool Aktivno => KrajUtc is null;

        // Konstruktor je privatan: angažovanje nastaje samo preko Kreiraj, pa neispravan objekat ne može da nastane.
        private AngazovanjeNastavnika() { }

        /// <param name="pocetakUtc">
        /// Vreme dolazi spolja (jedan merodavan izvor vremena, spec. 2.4), ne iz DateTime.UtcNow.
        /// </param>
        public static Result<AngazovanjeNastavnika> Kreiraj(
            Guid izvodjenjeId,
            Guid korisnikId,
            UlogaNaPredmetu uloga,
            DateTime pocetakUtc)
        {
            if (izvodjenjeId == Guid.Empty)
                return Result<AngazovanjeNastavnika>.Failure("Izvođenje je obavezno.");
            if (korisnikId == Guid.Empty)
                return Result<AngazovanjeNastavnika>.Failure("Korisnik je obavezan.");
            if (!Enum.IsDefined(typeof(UlogaNaPredmetu), uloga))
                return Result<AngazovanjeNastavnika>.Failure("Nepoznata uloga na predmetu.");
            if (pocetakUtc == default)
                return Result<AngazovanjeNastavnika>.Failure("Početak angažovanja je obavezan.");

            return Result<AngazovanjeNastavnika>.Success(new AngazovanjeNastavnika
            {
                Id = Guid.NewGuid(),
                IzvodjenjeId = izvodjenjeId,
                KorisnikId = korisnikId,
                UlogaNaPredmetu = uloga,
                PocetakUtc = pocetakUtc
            });
        }

        /// <summary>
        /// Prekida angažovanje. Identitet, izvođenje i korisnik se ne menjaju, pa autorstvo ostaje očuvano.
        /// Pri neuspehu stanje ostaje nepromenjeno.
        /// Pravilo "mora ostati bar jedan odgovorni" proverava se u <see cref="OdgovorniNastavnikPravila"/>.
        /// </summary>
        public Result Prekini(DateTime krajUtc)
        {
            if (!Aktivno)
                return Result.Failure("Angažovanje je već prekinuto.");
            if (krajUtc < PocetakUtc)
                return Result.Failure("Kraj ne može biti pre početka.");

            KrajUtc = krajUtc;
            return Result.Success();
        }
    }
}
