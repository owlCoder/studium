using Domain;
using Application.Submissions;
using Domain.Reviews;
using Domain.Reviews.Services;
using Infrastructure.Reviews;
using Infrastructure.Submissions;
using NUnit.Framework;

namespace Tests.Infrastructure.Reviews;

public class PublishedReviewStatusReaderTests
{
    private readonly Guid _rad = Guid.NewGuid();

    private static async Task<InMemoryReviewRepository> RepoWith(PregledRada pregled)
    {
        var repo = new InMemoryReviewRepository();
        await repo.AddAsync(pregled);
        return repo;
    }

    [Test]
    public async Task ObjavljenPrihvacen_JeAccepted()
    {
        var pregled = new PregledRada(_rad, "Ok", "n1");
        PregledRadaService.Objavi(pregled, ReviewOutcome.Prihvacen);
        var reader = new PublishedReviewStatusReader(await RepoWith(pregled));

        var statuses = (await reader.GetStatusesAsync(new[] { _rad })).Value!;

        Assert.That(statuses[_rad], Is.EqualTo(SubmissionStatus.Accepted));
    }

    [Test]
    public async Task ObjavljenaDorada_JeNeedsRevision()
    {
        var pregled = new PregledRada(_rad, "Doraditi", "n1");
        PregledRadaService.Objavi(pregled, ReviewOutcome.PotrebnaDorada, DateTime.UtcNow.AddDays(2));
        var reader = new PublishedReviewStatusReader(await RepoWith(pregled));

        var statuses = (await reader.GetStatusesAsync(new[] { _rad })).Value!;

        Assert.That(statuses[_rad], Is.EqualTo(SubmissionStatus.NeedsRevision));
    }

    [Test]
    public async Task Nacrt_NijePregledan()
    {
        var reader = new PublishedReviewStatusReader(
            await RepoWith(new PregledRada(_rad, "Radna verzija", "n1", ReviewOutcome.Prihvacen)));

        var statuses = (await reader.GetStatusesAsync(new[] { _rad })).Value!;

        Assert.That(statuses.ContainsKey(_rad), Is.False);
    }

    [Test]
    public async Task ObjavljenPregled_ImaPrednostNadStanjemIzSkladista_OstaloSeCitaIzSkladista()
    {
        var drugi = Guid.NewGuid();
        var store = new InMemorySubmissionReviewStore();
        store.SetStatus(_rad, SubmissionStatus.Accepted);
        store.SetStatus(drugi, SubmissionStatus.Accepted);
        var pregled = new PregledRada(_rad, "Doraditi", "n1");
        PregledRadaService.Objavi(pregled, ReviewOutcome.PotrebnaDorada, DateTime.UtcNow.AddDays(2));
        var reader = new PublishedReviewStatusReader(await RepoWith(pregled), store);

        var statuses = (await reader.GetStatusesAsync(new[] { _rad, drugi, Guid.NewGuid() })).Value!;

        Assert.That(statuses, Has.Count.EqualTo(2));
        Assert.That(statuses[_rad], Is.EqualTo(SubmissionStatus.NeedsRevision));
        Assert.That(statuses[drugi], Is.EqualTo(SubmissionStatus.Accepted));
    }

    [Test]
    public async Task NepoznatIshodPregleda_VracaGreskuUmestoIzuzetka()
    {
        var pregled = new PregledRada(_rad, "Ok", "n1");
        PregledRadaService.Objavi(pregled, (ReviewOutcome)99);
        var reader = new PublishedReviewStatusReader(await RepoWith(pregled));

        var result = await reader.GetStatusesAsync(new[] { _rad });

        Assert.Multiple(() =>
        {
            Assert.That(result.IsSuccess, Is.False);
            Assert.That(result.Error, Is.EqualTo(SubmissionReviewErrors.UnknownReviewOutcome));
        });
    }

    [Test]
    public async Task PrazanSpisakPredaja_VracaPraznoStanje()
    {
        var reader = new PublishedReviewStatusReader(new InMemoryReviewRepository());

        var result = await reader.GetStatusesAsync(Array.Empty<Guid>());

        Assert.Multiple(() =>
        {
            Assert.That(result.IsSuccess, Is.True);
            Assert.That(result.Value, Is.Empty);
        });
    }
}
