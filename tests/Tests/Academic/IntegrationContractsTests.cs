using Domain.Academic;
using Infrastructure.Academic;
using NUnit.Framework;

namespace Tests.Academic;

/// <summary>
/// Provera ugovora koje ST-004 nudi timovima ST-003 i ST-006.
/// </summary>
[TestFixture]
public sealed class IntegrationContractsTests
{
    private static readonly Guid CourseId = Guid.Parse("11111111-1111-1111-1111-111111111111");

    private InMemoryCourseOfferingRepository _repository = null!;

    [SetUp]
    public void SetUp()
    {
        _repository = new InMemoryCourseOfferingRepository();
    }

    private async Task<CourseOffering> AddOffering(Guid? courseId = null)
    {
        var offering = CourseOffering.Create(Guid.NewGuid(), courseId ?? CourseId, Guid.NewGuid()).Value!;
        await _repository.TryAddAsync(offering);
        return offering;
    }

    // ---------- ST-003: ICourseOfferingLookup ----------

    [Test]
    public void HasActiveOfferings_CourseWithoutOfferings_ReturnsFalse()
    {
        Assert.That(_repository.HasActiveOfferings(CourseId), Is.False);
    }

    [Test]
    public async Task HasActiveOfferings_OfferingInPreparation_ReturnsFalse()
    {
        await AddOffering();

        Assert.That(_repository.HasActiveOfferings(CourseId), Is.False);
    }

    [Test]
    public async Task HasActiveOfferings_ActiveOffering_ReturnsTrue()
    {
        var offering = await AddOffering();
        offering.ChangeState(OfferingState.Active);

        Assert.That(_repository.HasActiveOfferings(CourseId), Is.True);
    }

    [Test]
    public async Task HasActiveOfferings_CompletedOffering_ReturnsFalse()
    {
        var offering = await AddOffering();
        offering.ChangeState(OfferingState.Active);
        offering.ChangeState(OfferingState.Completed);

        Assert.That(_repository.HasActiveOfferings(CourseId), Is.False);
    }

    [Test]
    public async Task HasActiveOfferings_ActiveOfferingOfOtherCourse_ReturnsFalse()
    {
        var other = await AddOffering(Guid.NewGuid());
        other.ChangeState(OfferingState.Active);

        Assert.That(_repository.HasActiveOfferings(CourseId), Is.False);
    }

    // ---------- ST-006: IOfferingStateReader ----------

    [Test]
    public async Task ListState_UnknownOffering_ReturnsEmptyList()
    {
        var states = await _repository.ListStateAsync(Guid.NewGuid());

        Assert.That(states, Is.Empty);
    }

    [Test]
    public async Task GetState_NewOffering_ReturnsInPreparation()
    {
        var offering = await AddOffering();

        var state = (await _repository.ListStateAsync(offering.Id)).Single();

        Assert.That(state, Is.EqualTo(OfferingState.InPreparation));
    }

    [Test]
    public async Task GetState_AfterActivation_ReturnsActive()
    {
        var offering = await AddOffering();
        offering.ChangeState(OfferingState.Active);

        var state = (await _repository.ListStateAsync(offering.Id)).Single();

        Assert.That(state, Is.EqualTo(OfferingState.Active));
    }
}
