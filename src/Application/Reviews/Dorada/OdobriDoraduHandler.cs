using System;
using System.Threading;
using System.Threading.Tasks;
using Domain.Reviews;
using Domain.Results;

namespace Application.Reviews.Dorada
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

        /// <summary>Odobrava doradu uz novi rok; greške su u <see cref="ReviewErrors"/>.</summary>
        public async Task<Result<PregledVerzije>> HandleAsync(
            OdobriDoraduCommand? komanda,
            CancellationToken ct = default)
        {
            if (komanda is null)
                return Result<PregledVerzije>.Failure(ReviewErrors.InvalidInput);

            var verzija = await _doradaRepo.GetVerzijaByIdAsync(komanda.VerzijaPredajeId, ct);
            if (verzija is null)
                return Result<PregledVerzije>.Failure(ReviewErrors.VersionNotFound);

            // Dorada se odobrava dok je zadatak objavljen; zatvoren zadatak se prethodno ponovo otvara
            var zadatakObjavljen = await _zadatakReader.JeZadatakObjavljenAsync(verzija.ZadatakId, ct);
            if (zadatakObjavljen != true)
                return Result<PregledVerzije>.Failure(ReviewErrors.TaskNotPublished);

            // Dorada se otvara samo uz novi rok koji odredi nastavnik
            if (!komanda.NoviRok.HasValue || komanda.NoviRok.Value <= komanda.TrenutnoVreme)
                return Result<PregledVerzije>.Failure(ReviewErrors.NoviRokRequired);

            var pregled = PregledVerzije.KreirajDoradu(Guid.NewGuid(), verzija.Id, komanda.Komentar, komanda.NoviRok.Value);
            if (!pregled.IsSuccess)
                return pregled;

            await _doradaRepo.AddPregledAsync(pregled.Value, ct);
            return pregled;
        }
    }
}
