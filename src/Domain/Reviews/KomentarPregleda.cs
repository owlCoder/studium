using System;
using Domain.Results;

namespace Domain.Reviews
{
    public class KomentarPregleda
    {
        public Guid Id { get; private set; }
        public string Tekst { get; private set; }
        public int RedniBroj { get; private set; }

        private KomentarPregleda(string tekst, int redniBroj)
        {
            Id = Guid.NewGuid();
            Tekst = tekst;
            RedniBroj = redniBroj;
        }

        /// <summary>Pravi stavku komentara; prazan tekst vraća <see cref="ReviewErrors.EmptyComment"/>.</summary>
        public static Result<KomentarPregleda> Kreiraj(string? tekst, int redniBroj) =>
            string.IsNullOrWhiteSpace(tekst)
                ? Result<KomentarPregleda>.Failure(ReviewErrors.EmptyComment)
                : Result<KomentarPregleda>.Success(new KomentarPregleda(tekst, redniBroj));
    }
}
