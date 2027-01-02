using Application.Academic;
using Domain.Academic;
using Infrastructure.Academic;
using NUnit.Framework;

namespace Tests.Academic;

/// <summary>
/// Provera ugovora IOfferingStatusReader koji ST-004 nudi timu ST-007:
/// stanje i arhiviranost izvođenja, bez null vrednosti i bez izuzetaka.
/// </summary>
[TestFixture]
public sealed class OfferingStatusReaderTests
{
    private InMemoryCourseOfferingRepository _repository = new();

    [SetUp]
    public void SetUp()
    {
        _repository = new InMemoryCourseOfferingRepository();
    }

    private async Task<CourseOffering> AddOffering()
    {
        var offering = CourseOffering.Create(Guid.NewGuid(), Guid.NewGuid(), Guid.NewGuid()).Value!;
        await _repository.TryAddAsync(offering);
        return offering;
    }

    // ---------- pozitivni ----------

    [Test]
    public async Task ListStatuses_NewOffering_ReturnsInPreparationAndNotArchived()
    {
        var offering = await AddOffering();

        var statuses = await _repository.ListStatusesAsync(new[] { offering.Id });

        Assert.That(statuses, Has.Count.EqualTo(1));
        Assert.That(statuses[0].OfferingId, Is.EqualTo(offering.Id));
        Assert.That(statuses[0].State, Is.EqualTo(OfferingState.InPreparation));
        Assert.That(statuses[0].IsArchived, Is.False);
    }

    [Test]
    public async Task ListStatuses_ActiveOffering_ReturnsActive()
    {
        var offering = await AddOffering();
        offering.ChangeState(OfferingState.Active);
        await _repository.UpdateAsync(offering);

        var statuses = await _repository.ListStatusesAsync(new[] { offering.Id });

        Assert.That(statuses[0].State, Is.EqualTo(OfferingState.Active));
        Assert.That(statuses[0].IsArchived, Is.False);
    }

    [Test]
    public async Task ListStatuses_ArchivedOffering_ReturnsCompletedAndArchived()
    {
        var offering = await AddOffering();
        offering.ChangeState(OfferingState.Active);
        offering.ChangeState(OfferingState.Completed);
        offering.Archive();
        await _repository.UpdateAsync(offering);

        var statuses = await _repository.ListStatusesAsync(new[] { offering.Id });

        Assert.That(statuses[0].State, Is.EqualTo(OfferingState.Completed));
        Assert.That(statuses[0].IsArchived, Is.True);
    }

    [Test]
    public async Task ListStatuses_CompletedNotArchived_ReturnsCompletedAndNotArchived()
    {
        var offering = await AddOffering();
        offering.ChangeState(OfferingState.Active);
        offering.ChangeState(OfferingState.Completed);
        await _repository.UpdateAsync(offering);

        var statuses = await _repository.ListStatusesAsync(new[] { offering.Id });

        // ST-091: stanje Završeno nije isto što i svojstvo Arhivirano.
        Assert.That(statuses[0].State, Is.EqualTo(OfferingState.Completed));
        Assert.That(statuses[0].IsArchived, Is.False);
    }

    // ---------- negativni i granični ----------

    [Test]
    public async Task ListStatuses_UnknownOffering_ReturnsEmptyListNotNull()
    {
        var statuses = await _repository.ListStatusesAsync(new[] { Guid.NewGuid() });

        Assert.That(statuses, Is.Not.Null);
        Assert.That(statuses, Is.Empty);
    }

    [Test]
    public async Task ListStatuses_EmptyRequest_ReturnsEmptyList()
    {
        await AddOffering();

        var statuses = await _repository.ListStatusesAsync(Array.Empty<Guid>());

        Assert.That(statuses, Is.Empty);
    }

    [Test]
    public async Task ListStatuses_KnownAndUnknown_ReturnsOnlyKnown()
    {
        var offering = await AddOffering();

        var statuses = await _repository.ListStatusesAsync(new[] { offering.Id, Guid.NewGuid() });

        Assert.That(statuses, Has.Count.EqualTo(1));
        Assert.That(statuses[0].OfferingId, Is.EqualTo(offering.Id));
    }

    [Test]
    public async Task ListStatuses_DoesNotReturnOfferingsThatWereNotRequested()
    {
        var requested = await AddOffering();
        await AddOffering();

        var statuses = await _repository.ListStatusesAsync(new[] { requested.Id });

        Assert.That(statuses.Select(s => s.OfferingId), Is.EqualTo(new[] { requested.Id }));
    }
}
