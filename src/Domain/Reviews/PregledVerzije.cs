using System;
using Domain.Results;

namespace Domain.Reviews
{
    public class PregledVerzije
    {
        public Guid Id { get; private set; }

        public Guid SubmissionId { get; private set; }

        public string Komentar { get; private set; }
        public string Ishod { get; private set; }
        public bool JeObjavljen { get; private set; }
        public DateTime? NoviRok { get; private set; }

        private PregledVerzije(Guid id, Guid submissionId, string komentar, string ishod)
        {
            Id = id;
            SubmissionId = submissionId;
            Komentar = komentar;
            Ishod = ishod;
        }

        /// <summary>Pregled konkretne verzije predaje; bez ID-a verzije vraća <see cref="ReviewErrors.MissingSubmissionVersion"/>.</summary>
        public static Result<PregledVerzije> Kreiraj(Guid id, Guid submissionId, string komentar, string ishod) =>
            submissionId == Guid.Empty
                ? Result<PregledVerzije>.Failure(ReviewErrors.MissingSubmissionVersion)
                : Result<PregledVerzije>.Success(new PregledVerzije(id, submissionId, komentar, ishod));

        /// <summary>Objavljena dorada uz novi rok.</summary>
        public static Result<PregledVerzije> KreirajDoradu(Guid id, Guid submissionId, string komentar, DateTime noviRok)
        {
            var pregled = Kreiraj(id, submissionId, komentar, "Potrebna dorada");
            if (!pregled.IsSuccess)
                return pregled;

            pregled.Value.NoviRok = noviRok;
            pregled.Value.JeObjavljen = true;
            return pregled;
        }
    }
}
