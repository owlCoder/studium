
using System;
using System.Threading.Tasks;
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
    public void HasOfferings_CourseWithoutOfferings_ReturnsFalse()
    {
        Assert.That(_repository.HasOfferings(CourseId), Is.False);
    }

    [Test]
    public async Task HasOfferings_OfferingInPreparation_ReturnsTrue()
    {
        await AddOffering();

        Assert.That(_repository.HasOfferings(CourseId), Is.True);
    }

    [Test]
    public async Task HasOfferings_ActiveOffering_ReturnsTrue()
    {
        var offering = await AddOffering();
        offering.ChangeState(OfferingState.Active);

        Assert.That(_repository.HasOfferings(CourseId), Is.True);
    }

    [Test]
    public async Task HasOfferings_CompletedOffering_ReturnsTrue()
    {
        var offering = await AddOffering();
        offering.ChangeState(OfferingState.Active);
        offering.ChangeState(OfferingState.Completed);

        Assert.That(_repository.HasOfferings(CourseId), Is.True);
    }

    [Test]
    public async Task HasOfferings_OfferingOfOtherCourse_ReturnsFalse()
    {
        await AddOffering(Guid.NewGuid());

        Assert.That(_repository.HasOfferings(CourseId), Is.False);
    }

    // ---------- ST-006: IOfferingStateReader ----------

    [Test]
    public async Task GetState_UnknownOffering_ReturnsNull()
    {
        var state = await _repository.GetStateAsync(Guid.NewGuid());

        Assert.That(state, Is.Null);
    }

    [Test]
    public async Task GetState_NewOffering_ReturnsInPreparation()
    {
        var offering = await AddOffering();

        var state = await _repository.GetStateAsync(offering.Id);

        Assert.That(state, Is.EqualTo(OfferingState.InPreparation));
    }

    [Test]
    public async Task GetState_AfterActivation_ReturnsActive()
    {
        var offering = await AddOffering();
        offering.ChangeState(OfferingState.Active);

        var state = await _repository.GetStateAsync(offering.Id);

        Assert.That(state, Is.EqualTo(OfferingState.Active));
    }
}
