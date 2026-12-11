using System;

namespace Domain.Reviews
{
    /// <summary>
    /// Stavka komentara pregleda. Klasa samo definiše podatke; pravljenje uz proveru teksta je u
    /// <see cref="Services.KomentarPregledaService"/>, pa je konstruktor <c>internal</c>.
    /// </summary>
    public class KomentarPregleda
    {
        public Guid Id { get; private set; }
        public string Tekst { get; private set; }
        public int RedniBroj { get; private set; }

        internal KomentarPregleda(string tekst, int redniBroj)
        {
            Id = Guid.NewGuid();
            Tekst = tekst;
            RedniBroj = redniBroj;
        }
    }
}
