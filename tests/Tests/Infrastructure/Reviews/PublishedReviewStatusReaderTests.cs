using Domain;
using Domain.Reviews;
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
        pregled.Objavi(ReviewOutcome.Prihvacen);
        var reader = new PublishedReviewStatusReader(await RepoWith(pregled));

        var statuses = await reader.GetStatusesAsync(new[] { _rad });

        Assert.That(statuses[_rad], Is.EqualTo(SubmissionStatus.Accepted));
    }

    [Test]
    public async Task ObjavljenaDorada_JeNeedsRevision()
    {
        var pregled = new PregledRada(_rad, "Doraditi", "n1");
        pregled.Objavi(ReviewOutcome.PotrebnaDorada, DateTime.UtcNow.AddDays(2));
        var reader = new PublishedReviewStatusReader(await RepoWith(pregled));

        var statuses = await reader.GetStatusesAsync(new[] { _rad });

        Assert.That(statuses[_rad], Is.EqualTo(SubmissionStatus.NeedsRevision));
    }

    [Test]
    public async Task Nacrt_NijePregledan()
    {
        var reader = new PublishedReviewStatusReader(
            await RepoWith(new PregledRada(_rad, "Radna verzija", "n1", ReviewOutcome.Prihvacen)));

        var statuses = await reader.GetStatusesAsync(new[] { _rad });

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
        pregled.Objavi(ReviewOutcome.PotrebnaDorada, DateTime.UtcNow.AddDays(2));
        var reader = new PublishedReviewStatusReader(await RepoWith(pregled), store);

        var statuses = await reader.GetStatusesAsync(new[] { _rad, drugi, Guid.NewGuid() });

        Assert.That(statuses, Has.Count.EqualTo(2));
        Assert.That(statuses[_rad], Is.EqualTo(SubmissionStatus.NeedsRevision));
        Assert.That(statuses[drugi], Is.EqualTo(SubmissionStatus.Accepted));
    }
}
