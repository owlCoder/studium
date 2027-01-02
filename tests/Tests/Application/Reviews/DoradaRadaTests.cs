using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using NUnit.Framework;
using Application.Reviews.Dorada;
using Domain.Reviews;

namespace Tests.Application.Reviews
{
    [TestFixture]
    public class DoradaRadaTests
    {
        private FakeDoradaRepository _repo = null!;
        private OdobriDoraduHandler _odobri = null!;
        private PredajDoraduHandler _predaj = null!;

        [SetUp]
        public void SetUp()
        {
            _repo = new FakeDoradaRepository();
            _odobri = new OdobriDoraduHandler(_repo, _repo);
            _predaj = new PredajDoraduHandler(_repo, _repo);
        }

        [Test]
        public async Task OdobriDoradu_ObjavljenZadatakINoviRok_UspesnoOtvaraDoradu()
        {
            // Arrange
            var sada = new DateTime(2026, 12, 6, 12, 0, 0, DateTimeKind.Utc);
            var zadatakId = Guid.NewGuid();
            var v1 = new VerzijaPredaje(Guid.NewGuid(), zadatakId, Guid.NewGuid(), 1, "Rad v1", sada.AddHours(-1));
            _repo.PostaviStatusZadatka(zadatakId, jeObjavljen: true);
            await _repo.AddVerzijaAsync(v1);

            // Act
            var rez = await _odobri.HandleAsync(new OdobriDoraduCommand(v1.Id, "Doraditi zaključak", sada.AddDays(4), sada));

            // Assert
            Assert.That(rez.IsSuccess, Is.True);
            Assert.That(rez.Value!.Ishod, Is.EqualTo("Potrebna dorada"));
            Assert.That(rez.Value.NoviRok, Is.EqualTo(sada.AddDays(4)));
        }

        [Test]
        public async Task OdobriDoradu_ZatvorenZadatak_VracaGresku()
        {
            // Arrange (Negativan test )
            var sada = new DateTime(2026, 12, 6, 12, 0, 0, DateTimeKind.Utc);
            var zadatakId = Guid.NewGuid();
            var v1 = new VerzijaPredaje(Guid.NewGuid(), zadatakId, Guid.NewGuid(), 1, "Rad v1", sada.AddHours(-1));
            _repo.PostaviStatusZadatka(zadatakId, jeObjavljen: false);
            await _repo.AddVerzijaAsync(v1);

            // Act
            var rez = await _odobri.HandleAsync(new OdobriDoraduCommand(v1.Id, "Dorada", sada.AddDays(4), sada));

            // Assert
            Assert.That(rez.IsSuccess, Is.False);
            Assert.That(rez.Error, Is.EqualTo(ReviewErrors.TaskNotPublished));
        }

        [Test]
        public async Task OdobriDoradu_BezNovogRoka_VracaGresku()
        {
            // Arrange (Negativan test)
            var sada = new DateTime(2026, 12, 6, 12, 0, 0, DateTimeKind.Utc);
            var zadatakId = Guid.NewGuid();
            var v1 = new VerzijaPredaje(Guid.NewGuid(), zadatakId, Guid.NewGuid(), 1, "Rad v1", sada.AddHours(-1));
            _repo.PostaviStatusZadatka(zadatakId, jeObjavljen: true);
            await _repo.AddVerzijaAsync(v1);

            // Act
            var rez = await _odobri.HandleAsync(new OdobriDoraduCommand(v1.Id, "Dorada", null, sada));

            // Assert
            Assert.That(rez.IsSuccess, Is.False);
            Assert.That(rez.Error, Is.EqualTo(ReviewErrors.NoviRokRequired));
        }

        [Test]
        public async Task PredajDoradu_UOkviruNovogRoka_CuvaNovuVerzijuBezGubitkaPrethodneIPregleda()
        {
            // Arrange (Pozitivan test)
            var sada = new DateTime(2026, 12, 6, 12, 0, 0, DateTimeKind.Utc);
            var zadatakId = Guid.NewGuid();
            var studentId = Guid.NewGuid();
            var v1 = new VerzijaPredaje(Guid.NewGuid(), zadatakId, studentId, 1, "Prvi rad", sada.AddHours(-2));
            _repo.PostaviStatusZadatka(zadatakId, jeObjavljen: true);
            await _repo.AddVerzijaAsync(v1);
            await _odobri.HandleAsync(new OdobriDoraduCommand(v1.Id, "Popravi greške", sada.AddDays(4), sada));

            // Act
            var rez = await _predaj.HandleAsync(new PredajDoraduCommand(v1.Id, studentId, "Ispravljen rad v2", sada.AddDays(1)));

            // Assert
            Assert.That(rez.IsSuccess, Is.True);
            var verzije = await _repo.GetVerzijeStudentaAsync(studentId, zadatakId);
            Assert.That(verzije.Count, Is.EqualTo(2));
            Assert.That(verzije[0].Sadrzaj, Is.EqualTo("Prvi rad"));          // prethodni rad sačuvan
            Assert.That(verzije[1].Sadrzaj, Is.EqualTo("Ispravljen rad v2"));  // nova verzija dodata
            Assert.That(verzije[1].PrethodnaVerzijaId, Is.EqualTo(v1.Id));
            Assert.That(await _repo.GetPregledBySubmissionIdAsync(v1.Id), Is.Not.Null); // prethodni pregled sačuvan
        }

        [Test]
        public async Task PredajDoradu_IstekaoRokIliTudjiStudent_VracaGresku()
        {
            // Arrange (Negativni testovi - rok i vlasništvo nad podacima)
            var sada = new DateTime(2026, 12, 6, 12, 0, 0, DateTimeKind.Utc);
            var zadatakId = Guid.NewGuid();
            var studentId = Guid.NewGuid();
            var v1 = new VerzijaPredaje(Guid.NewGuid(), zadatakId, studentId, 1, "Prvi rad", sada.AddHours(-2));
            _repo.PostaviStatusZadatka(zadatakId, jeObjavljen: true);
            await _repo.AddVerzijaAsync(v1);
            await _odobri.HandleAsync(new OdobriDoraduCommand(v1.Id, "Popravi", sada.AddDays(2), sada));

            // Act & Assert — drugi student
            var rezTudji = await _predaj.HandleAsync(new PredajDoraduCommand(v1.Id, Guid.NewGuid(), "Tuđa izmena", sada.AddDays(1)));
            Assert.That(rezTudji.Error, Is.EqualTo(ReviewErrors.NotRevisionOwner));

            // Act & Assert — posle isteka novog roka
            var rezKasno = await _predaj.HandleAsync(new PredajDoraduCommand(v1.Id, studentId, "Kasna izmena", sada.AddDays(3)));
            Assert.That(rezKasno.Error, Is.EqualTo(ReviewErrors.RevisionDeadlinePassed));
        }

        [Test]
        public async Task IntegracioniTok_ZatvorenZadatakSePonovoOtvara_OdobravaDoraduICuvaObeVerzije()
        {
            // Arrange 
            var sada = new DateTime(2026, 12, 6, 12, 0, 0, DateTimeKind.Utc);
            var zadatakId = Guid.NewGuid();
            var studentId = Guid.NewGuid();
            var v1 = new VerzijaPredaje(Guid.NewGuid(), zadatakId, studentId, 1, "Inicijalni rad", sada.AddDays(-1));
            _repo.PostaviStatusZadatka(zadatakId, jeObjavljen: false);
            await _repo.AddVerzijaAsync(v1);

            // Act 1: Zatvoren zadatak odbija otvaranje dorade
            var blokirano = await _odobri.HandleAsync(new OdobriDoraduCommand(v1.Id, "Dorada", sada.AddDays(5), sada));
            Assert.That(blokirano.Error, Is.EqualTo(ReviewErrors.TaskNotPublished));

            // Act 2: Zadatak se ponovo otvara, nastavnik odobrava doradu, student predaje v2
            _repo.PostaviStatusZadatka(zadatakId, jeObjavljen: true);
            var odobreno = await _odobri.HandleAsync(new OdobriDoraduCommand(v1.Id, "Doraditi testove", sada.AddDays(5), sada));
            var predato = await _predaj.HandleAsync(new PredajDoraduCommand(v1.Id, studentId, "Popravljen rad v2", sada.AddDays(1)));

            // Assert
            Assert.That(odobreno.IsSuccess && predato.IsSuccess, Is.True);
            Assert.That((await _repo.GetVerzijeStudentaAsync(studentId, zadatakId)).Count, Is.EqualTo(2));
            Assert.That((await _repo.GetPregledBySubmissionIdAsync(v1.Id))!.Komentar, Is.EqualTo("Doraditi testove"));
        }

        [Test]
        public async Task PredajDoradu_PrazanSadrzajIliNeodobrenaDorada_VracaGresku()
        {
            var sada = new DateTime(2026, 12, 6, 12, 0, 0, DateTimeKind.Utc);
            var zadatakId = Guid.NewGuid();
            var studentId = Guid.NewGuid();
            var v1 = new VerzijaPredaje(Guid.NewGuid(), zadatakId, studentId, 1, "Prvi rad", sada.AddHours(-2));
            _repo.PostaviStatusZadatka(zadatakId, jeObjavljen: true);
            await _repo.AddVerzijaAsync(v1);

            var prazan = await _predaj.HandleAsync(new PredajDoraduCommand(v1.Id, studentId, "   ", sada));
            var neodobrena = await _predaj.HandleAsync(new PredajDoraduCommand(v1.Id, studentId, "Rad v2", sada));
            var nepostojeca = await _predaj.HandleAsync(new PredajDoraduCommand(Guid.NewGuid(), studentId, "Rad v2", sada));

            Assert.Multiple(() =>
            {
                Assert.That(prazan.Error, Is.EqualTo(ReviewErrors.EmptyRevisionContent));
                Assert.That(neodobrena.Error, Is.EqualTo(ReviewErrors.RevisionNotApproved));
                Assert.That(nepostojeca.Error, Is.EqualTo(ReviewErrors.VersionNotFound));
            });
        }

        [Test]
        public async Task NullKomanda_VracaInvalidInput_BezIzuzetka()
        {
            Assert.That((await _odobri.HandleAsync(null)).Error, Is.EqualTo(ReviewErrors.InvalidInput));
            Assert.That((await _predaj.HandleAsync(null)).Error, Is.EqualTo(ReviewErrors.InvalidInput));
        }

        private sealed class FakeDoradaRepository : IDoradaRepository, IZadatakStatusReader
        {
            private readonly Dictionary<Guid, bool> _statusiZadataka = new();
            private readonly List<VerzijaPredaje> _verzije = new();
            private readonly List<PregledVerzije> _pregledi = new();

            public void PostaviStatusZadatka(Guid zadatakId, bool jeObjavljen)
                => _statusiZadataka[zadatakId] = jeObjavljen;

            public Task<bool?> JeZadatakObjavljenAsync(Guid zadatakId, CancellationToken ct = default)
                => Task.FromResult<bool?>(_statusiZadataka.TryGetValue(zadatakId, out var status) ? status : null);

            public Task<VerzijaPredaje?> GetVerzijaByIdAsync(Guid verzijaId, CancellationToken ct = default)
                => Task.FromResult(_verzije.FirstOrDefault(v => v.Id == verzijaId));

            public Task<IReadOnlyList<VerzijaPredaje>> GetVerzijeStudentaAsync(Guid studentId, Guid zadatakId, CancellationToken ct = default)
                => Task.FromResult<IReadOnlyList<VerzijaPredaje>>(
                    _verzije.Where(v => v.StudentId == studentId && v.ZadatakId == zadatakId).ToList());

            public Task AddVerzijaAsync(VerzijaPredaje verzija, CancellationToken ct = default)
            {
                _verzije.Add(verzija);
                return Task.CompletedTask;
            }

            public Task<PregledVerzije?> GetPregledBySubmissionIdAsync(Guid submissionId, CancellationToken ct = default)
                => Task.FromResult(_pregledi.FirstOrDefault(p => p.SubmissionId == submissionId));

            public Task AddPregledAsync(PregledVerzije pregled, CancellationToken ct = default)
            {
                _pregledi.Add(pregled);
                return Task.CompletedTask;
            }
        }
    }
}
