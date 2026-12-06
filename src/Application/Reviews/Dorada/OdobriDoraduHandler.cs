using System;
using System.Threading;
using System.Threading.Tasks;
using Studium.Domain.Reviews;

namespace Studium.Application.Reviews.Dorada
{
    public record OdobriDoraduCommand(
        Guid VerzijaPredajeId,
        string Komentar,
        DateTime? NoviRok,
        DateTime TrenutnoVreme);

    public class OdobriDoraduHandler
    {
        private readonly IDoradaRepository _doradaRepo;
        private readonly IZadatakStatusReader _zadatakReader;

        public OdobriDoraduHandler(IDoradaRepository doradaRepo, IZadatakStatusReader zadatakReader)
        {
            _doradaRepo = doradaRepo;
            _zadatakReader = zadatakReader;
        }

        public async Task<(bool Uspesno, PregledVerzije? Pregled, string Poruka)> HandleAsync(
            OdobriDoraduCommand komanda,
            CancellationToken ct = default)
        {
            var verzija = await _doradaRepo.GetVerzijaByIdAsync(komanda.VerzijaPredajeId, ct);
            if (verzija is null)
                return (false, null, "Verzija predaje na koju se pregled odnosi ne postoji.");

            // Dorada se odobrava dok je zadatak objavljen; zatvoren zadatak se prethodno ponovo otvara
            var zadatakObjavljen = await _zadatakReader.JeZadatakObjavljenAsync(verzija.ZadatakId, ct);
            if (zadatakObjavljen != true)
                return (false, null, "Dorada se može odobriti samo dok je zadatak objavljen.");

            // Dorada se otvara samo uz novi rok koji odredi nastavnik
            if (!komanda.NoviRok.HasValue || komanda.NoviRok.Value <= komanda.TrenutnoVreme)
                return (false, null, "Za doradu je obavezno navesti novi rok u budućnosti.");

            var pregled = new PregledVerzije(Guid.NewGuid(), verzija.Id, komanda.Komentar, komanda.NoviRok.Value);
            await _doradaRepo.AddPregledAsync(pregled, ct);

            return (true, pregled, string.Empty);
        }
    }
}