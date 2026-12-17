using Application.Reviews;
using Domain.Reviews;
using NUnit.Framework;

namespace Tests.Application.Reviews;

public class SaveReviewDraftHandlerTests
{
    private ReviewTestWorld _w = null!;

    [SetUp]
    public void SetUp() => _w = new ReviewTestWorld();

    private SaveReviewDraftCommand Draft(Guid autor, string? komentar = "Detaljan pregled rada", Guid? radId = null) => new()
    {
        RadId = radId ?? _w.SubmissionId,
        Komentar = komentar,
        AutorId = autor,
        Outcome = ReviewOutcome.Prihvacen
    };

    // --- Pozitivni ---

    [Test]
    public async Task AngazovanNastavnik_KreiraNacrt_IBeleziSeKaoAutor()
    {
        var result = await _w.SaveHandler().HandleAsync(Draft(_w.TeacherId));
        var sacuvani = await _w.Repository.GetByRadIdAsync(_w.SubmissionId);

        Assert.That(result, Is.EqualTo(ReviewCommandResult.Success));
        Assert.That(sacuvani, Is.Not.Null);
        Assert.That(sacuvani!.State, Is.EqualTo(ReviewState.Nacrt));
        Assert.That(sacuvani.AutorId, Is.EqualTo(_w.TeacherId.ToString()));
    }

    [Test]
    public async Task Autor_MenjaSvojNacrt()
    {
        var handler = _w.SaveHandler();
        await handler.HandleAsync(Draft(_w.TeacherId, "Prvi komentar"));

        var result = await handler.HandleAsync(Draft(_w.TeacherId, "Izmenjen komentar"));

        Assert.That(result, Is.EqualTo(ReviewCommandResult.Success));
        Assert.That((await _w.Repository.GetByRadIdAsync(_w.SubmissionId))!.Komentar, Is.EqualTo("Izmenjen komentar"));
    }

    // --- Negativni: pravo pristupa ---

    [Test]
    public async Task Student_NeMozeDaNapraviPregled_NiZaSvojuPredaju()
    {
        var result = await _w.SaveHandler().HandleAsync(Draft(_w.StudentId));

        Assert.That(result, Is.EqualTo(ReviewCommandResult.Forbidden));
        Assert.That(await _w.Repository.GetByRadIdAsync(_w.SubmissionId), Is.Null);
    }

    [Test]
    public async Task NastavnikSaDrugogIzvodjenja_Odbijen()
    {
        var result = await _w.SaveHandler().HandleAsync(Draft(_w.OtherOfferingTeacherId));

        Assert.That(result, Is.EqualTo(ReviewCommandResult.Forbidden));
        Assert.That(await _w.Repository.GetByRadIdAsync(_w.SubmissionId), Is.Null);
    }

    [Test]
    public async Task NepostojecaPredaja_NotFound_INistaNeCuva()
    {
        var nepostojeca = Guid.NewGuid();

        var result = await _w.SaveHandler().HandleAsync(Draft(_w.TeacherId, radId: nepostojeca));

        Assert.That(result, Is.EqualTo(ReviewCommandResult.NotFound));
        Assert.That(await _w.Repository.GetByRadIdAsync(nepostojeca), Is.Null);
    }

    [Test]
    public async Task DrugiAngazovanNastavnik_NeMenjaTudjNacrt()
    {
        var handler = _w.SaveHandler();
        await handler.HandleAsync(Draft(_w.TeacherId, "Originalni komentar"));

        var result = await handler.HandleAsync(Draft(_w.SecondTeacherId, "Tuđa izmena"));

        Assert.That(result, Is.EqualTo(ReviewCommandResult.Forbidden));
        Assert.That((await _w.Repository.GetByRadIdAsync(_w.SubmissionId))!.Komentar, Is.EqualTo("Originalni komentar"));
    }

    // --- Negativni: unos ---

    [TestCase("")]
    [TestCase("   ")]
    [TestCase(null)]
    public async Task PrazanKomentar_Invalid_NeMenjaPostojeceStanje(string? komentar)
    {
        var handler = _w.SaveHandler();
        await handler.HandleAsync(Draft(_w.TeacherId, "Originalni komentar"));

        var result = await handler.HandleAsync(Draft(_w.TeacherId, komentar));

        Assert.That(result, Is.EqualTo(ReviewCommandResult.Invalid));
        Assert.That((await _w.Repository.GetByRadIdAsync(_w.SubmissionId))!.Komentar, Is.EqualTo("Originalni komentar"));
    }

    [Test]
    public async Task PrazanRadIliAutor_Invalid()
    {
        var handler = _w.SaveHandler();

        Assert.That(await handler.HandleAsync(Draft(_w.TeacherId, radId: Guid.Empty)), Is.EqualTo(ReviewCommandResult.Invalid));
        Assert.That(await handler.HandleAsync(Draft(Guid.Empty)), Is.EqualTo(ReviewCommandResult.Invalid));
    }

    [Test]
    public async Task ObjavljenPregled_NeMozeDaSeMenja()
    {
        await _w.SaveHandler().HandleAsync(Draft(_w.TeacherId, "Konačan komentar"));
        await _w.PublishHandler().HandleAsync(new PublishReviewCommand
        {
            RadId = _w.SubmissionId, AutorId = _w.TeacherId, Outcome = ReviewOutcome.Prihvacen
        });

        var result = await _w.SaveHandler().HandleAsync(Draft(_w.TeacherId, "Kasna izmena"));

        Assert.That(result, Is.EqualTo(ReviewCommandResult.AlreadyPublished));
        Assert.That((await _w.Repository.GetByRadIdAsync(_w.SubmissionId))!.Komentar, Is.EqualTo("Konačan komentar"));
    }

    // --- Granični: konkurentno čuvanje ---

    [Test]
    public async Task IstovremenoCuvanjeDvaAngazovanaNastavnika_SamoJedanNacrtIJedanVlasnik()
    {
        var handler = _w.SaveHandler();
        var autori = new[] { _w.TeacherId, _w.SecondTeacherId };

        var rezultati = await Task.WhenAll(Enumerable.Range(0, 20).Select(i => Task.Run(() =>
            handler.HandleAsync(Draft(autori[i % 2], $"Komentar {i}")))));

        var svi = await _w.Repository.GetAllByRadIdAsync(_w.SubmissionId);

        Assert.That(svi, Has.Count.EqualTo(1));
        // Uspevaju samo pokušaji vlasnika; drugi nastavnik dobija Forbidden.
        var vlasnik = Guid.Parse(svi[0].AutorId);
        var uspesni = rezultati.Where((r, i) => r == ReviewCommandResult.Success).Count();
        var vlasnikovi = Enumerable.Range(0, 20).Count(i => autori[i % 2] == vlasnik);
        Assert.That(uspesni, Is.EqualTo(vlasnikovi));
        Assert.That(rezultati.Where(r => r != ReviewCommandResult.Success), Is.All.EqualTo(ReviewCommandResult.Forbidden));
    }
}
