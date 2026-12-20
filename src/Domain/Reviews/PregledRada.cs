using System;
using System.Collections.Generic;

namespace Domain.Reviews
{
    /// <summary>
    /// ST-014: pregled konkretne predaje (RadId). Klasa samo definiše podatke; pravila izmene
    /// (izmena nacrta, stavke komentara, objava) su u <see cref="Services.PregledRadaService"/>.
    /// Setteri su <c>internal</c>, pa stanje može da menja samo domenski servis, ne i ostali slojevi.
    /// </summary>
    public class PregledRada
    {
        public Guid Id { get; private set; }
        public Guid RadId { get; private set; }
        public string Komentar { get; internal set; }
        public string AutorId { get; internal set; }
        public ReviewOutcome? Outcome { get; internal set; }
        public ReviewState State { get; internal set; }
        public DateTime? NoviRok { get; internal set; }

        internal List<KomentarPregleda> Stavke { get; } = new();
        public IReadOnlyCollection<KomentarPregleda> StavkeKomentara => Stavke.AsReadOnly();

        public PregledRada(Guid radId, string komentar, string autorId, ReviewOutcome? outcome = null)
        {
            Id = Guid.NewGuid();
            RadId = radId;
            Komentar = komentar;
            AutorId = autorId;
            Outcome = outcome;
            State = ReviewState.Nacrt;
        }
    }
}
