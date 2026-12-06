using System;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using Studium.Domain.Reviews;

namespace Studium.Application.Reviews.Dorada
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

        public async Task<(bool Uspesno, VerzijaPredaje? NovaVerzija, string Poruka)> HandleAsync(
            PredajDoraduCommand komanda,
            CancellationToken ct = default)
        {
            if (string.IsNullOrWhiteSpace(komanda.NoviSadrzaj))
                return (false, null, "Sadržaj ispravljenog rada ne može biti prazan.");

            var prethodna = await _doradaRepo.GetVerzijaByIdAsync(komanda.PrethodnaVerzijaId, ct);
            if (prethodna is null)
                return (false, null, "Prethodna verzija rada nije pronađena.");

            // Poštovanje vlasništva nad podacima
            if (prethodna.StudentId != komanda.StudentId)
                return (false, null, "Student može predati doradu isključivo za sopstveni rad.");

            if (await _zadatakReader.JeZadatakObjavljenAsync(prethodna.ZadatakId, ct) != true)
                return (false, null, "Zadatak nije objavljen i predaja dorade nije moguća.");

            var pregled = await _doradaRepo.GetPregledBySubmissionIdAsync(prethodna.Id, ct);
            if (pregled is null || !pregled.JeObjavljen || pregled.Ishod != "Potrebna dorada" || !pregled.NoviRok.HasValue)
                return (false, null, "Dorada nije odobrena ili pregled još nije objavljen studentu.");

            if (komanda.VremePredaje > pregled.NoviRok.Value)
                return (false, null, "Novi rok za predaju dorade je istekao.");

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
            return (true, novaVerzija, string.Empty);
        }
    }
}