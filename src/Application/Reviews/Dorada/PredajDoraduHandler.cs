using System;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using Domain.Reviews;
using Domain.Results;

namespace Application.Reviews.Dorada
{
    public record PredajDoraduCommand(
        Guid PrethodnaVerzijaId,
        Guid StudentId,
        string NoviSadrzaj,
        DateTime VremePredaje);

    public class PredajDoraduHandler
    {
        private readonly IDoradaRepository _doradaRepo;
        private readonly IZadatakStatusReader _zadatakReader;

        public PredajDoraduHandler(IDoradaRepository doradaRepo, IZadatakStatusReader zadatakReader)
        {
            _doradaRepo = doradaRepo;
            _zadatakReader = zadatakReader;
        }

        /// <summary>Predaja dorade kao nove verzije; greške su u <see cref="ReviewErrors"/>.</summary>
        public async Task<Result<VerzijaPredaje>> HandleAsync(
            PredajDoraduCommand? komanda,
            CancellationToken ct = default)
        {
            if (komanda is null)
                return Result<VerzijaPredaje>.Failure(ReviewErrors.InvalidInput);

            if (string.IsNullOrWhiteSpace(komanda.NoviSadrzaj))
                return Result<VerzijaPredaje>.Failure(ReviewErrors.EmptyRevisionContent);

            var prethodna = await _doradaRepo.GetVerzijaByIdAsync(komanda.PrethodnaVerzijaId, ct);
            if (prethodna is null)
                return Result<VerzijaPredaje>.Failure(ReviewErrors.VersionNotFound);

            // Poštovanje vlasništva nad podacima
            if (prethodna.StudentId != komanda.StudentId)
                return Result<VerzijaPredaje>.Failure(ReviewErrors.NotRevisionOwner);

            if (await _zadatakReader.JeZadatakObjavljenAsync(prethodna.ZadatakId, ct) != true)
                return Result<VerzijaPredaje>.Failure(ReviewErrors.TaskNotPublished);

            var pregled = await _doradaRepo.GetPregledBySubmissionIdAsync(prethodna.Id, ct);
            if (pregled is null || !pregled.JeObjavljen || pregled.Ishod != "Potrebna dorada" || !pregled.NoviRok.HasValue)
                return Result<VerzijaPredaje>.Failure(ReviewErrors.RevisionNotApproved);

            if (komanda.VremePredaje > pregled.NoviRok.Value)
                return Result<VerzijaPredaje>.Failure(ReviewErrors.RevisionDeadlinePassed);

            // Kreira se nova verzija predaje; prethodni rad i komentar ostaju dostupni
            var sveVerzije = await _doradaRepo.GetVerzijeStudentaAsync(komanda.StudentId, prethodna.ZadatakId, ct);
            int sledeciBrojVerzije = sveVerzije.Any() ? sveVerzije.Max(v => v.BrojVerzije) + 1 : prethodna.BrojVerzije + 1;

            var novaVerzija = new VerzijaPredaje(
                Guid.NewGuid(),
                prethodna.ZadatakId,
                komanda.StudentId,
                sledeciBrojVerzije,
                komanda.NoviSadrzaj,
                komanda.VremePredaje,
                prethodna.Id);

            await _doradaRepo.AddVerzijaAsync(novaVerzija, ct);
            return Result<VerzijaPredaje>.Success(novaVerzija);
        }
    }
}
