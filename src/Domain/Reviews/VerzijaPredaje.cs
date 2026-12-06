using System;

namespace Studium.Domain.Reviews
{
    public class VerzijaPredaje
    {
        public Guid Id { get; private set; }
        public Guid ZadatakId { get; private set; }
        public int BrojVerzije { get; private set; }
        public DateTime VremePredaje { get; private set; }

        public Guid StudentId { get; private set; }
        public string Sadrzaj { get; private set; } = string.Empty;
        public Guid? PrethodnaVerzijaId { get; private set; }
        public VerzijaPredaje(Guid id, Guid zadatakId, int brojVerzije)
        {
            Id = id;
            ZadatakId = zadatakId;
            BrojVerzije = brojVerzije;
            VremePredaje = DateTime.UtcNow;
        }
        //konstruktor za doradu
        public VerzijaPredaje(
            Guid id,
            Guid zadatakId,
            Guid studentId,
            int brojVerzije,
            string sadrzaj,
            DateTime vremePredaje,
            Guid? prethodnaVerzijaId = null)
        {
            Id = id;
            ZadatakId = zadatakId;
            StudentId = studentId;
            BrojVerzije = brojVerzije;
            Sadrzaj = sadrzaj;
            VremePredaje = vremePredaje;
            PrethodnaVerzijaId = prethodnaVerzijaId;
        }
    }
}