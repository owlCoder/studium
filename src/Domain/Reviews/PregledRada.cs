using System;
using System.Collections.Generic;
using Domain.Results;

namespace Domain.Reviews
{
    public class PregledRada
    {
        public Guid Id { get; private set; }
        public Guid RadId { get; private set; }
        public string Komentar { get; private set; }
        public string AutorId { get; private set; }
        public ReviewOutcome? Outcome { get; private set; }
        public ReviewState State { get; private set; }
        public DateTime? NoviRok { get; private set; }

        private readonly List<KomentarPregleda> _stavkeKomentara = new();
        public IReadOnlyCollection<KomentarPregleda> StavkeKomentara => _stavkeKomentara.AsReadOnly();

        public PregledRada(Guid radId, string komentar, string autorId, ReviewOutcome? outcome = null)
        {
            Id = Guid.NewGuid();
            RadId = radId;
            Komentar = komentar;
            AutorId = autorId;
            Outcome = outcome;
            State = ReviewState.Nacrt;
        }

        /// <summary>Menja nacrt; objavljen pregled vraća <see cref="ReviewErrors.AlreadyPublished"/>.</summary>
        public Result AzurirajNacrt(string komentar, string autorId, ReviewOutcome? outcome)
        {
            if (State != ReviewState.Nacrt)
                return Result.Failure(ReviewErrors.AlreadyPublished);

            Komentar = komentar;
            AutorId = autorId;
            Outcome = outcome;
            return Result.Success();
        }

        public Result DodajStavkuKomentara(string? tekst, int redniBroj)
        {
            var stavka = KomentarPregleda.Kreiraj(tekst, redniBroj);
            if (!stavka.IsSuccess)
                return Result.Failure(stavka.Error);

            _stavkeKomentara.Add(stavka.Value);
            return Result.Success();
        }

        /// <summary>
        /// Objavljuje pregled. Ako pravilo nije ispunjeno, pregled ostaje nepromenjen i vraća se greška:
        /// <see cref="ReviewErrors.AlreadyPublished"/>, <see cref="ReviewErrors.NoviRokRequired"/> ili
        /// <see cref="ReviewErrors.NoviRokNotAllowed"/>.
        /// </summary>
        public Result Objavi(ReviewOutcome outcome, DateTime? noviRok = null)
        {
            if (State == ReviewState.Objavljen)
                return Result.Failure(ReviewErrors.AlreadyPublished);

            if (outcome == ReviewOutcome.PotrebnaDorada && (!noviRok.HasValue || noviRok.Value <= DateTime.UtcNow))
                return Result.Failure(ReviewErrors.NoviRokRequired);

            // Novi rok postoji samo uz doradu: prihvaćen rad sa rokom bi studentu pokazao rok koji ne važi.
            if (outcome != ReviewOutcome.PotrebnaDorada && noviRok.HasValue)
                return Result.Failure(ReviewErrors.NoviRokNotAllowed);

            Outcome = outcome;
            NoviRok = noviRok;
            State = ReviewState.Objavljen;
            return Result.Success();
        }
    }
}
