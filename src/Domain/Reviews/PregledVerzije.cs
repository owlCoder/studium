using System;

namespace Studium.Domain.Reviews
{
    public class PregledVerzije
    {
        public Guid Id { get; private set; }
        
        
        public Guid SubmissionId { get; private set; } 
        
        public string Komentar { get; private set; }
        public string Ishod { get; private set; }
        public bool JeObjavljen { get; private set; }
        public DateTime? NoviRok { get; private set; }
       
        public PregledVerzije(Guid id, Guid submissionId, string komentar, string ishod)
        {
            if (submissionId == Guid.Empty)
                throw new ArgumentException("Pregled mora biti vezan za ID konkretne verzije predaje.");

            Id = id;
            SubmissionId = submissionId;
            Komentar = komentar;
            Ishod = ishod;
        }

        // Konstruktor za objavljenu doradu uz novi rok
        public PregledVerzije(Guid id, Guid submissionId, string komentar, DateTime noviRok)
            : this(id, submissionId, komentar, "Potrebna dorada")
        {
            NoviRok = noviRok;
            JeObjavljen = true;
        }
    }
}