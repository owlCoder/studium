using Application.Engagements;
using Domain.Staff;
using Infrastructure.Demo;
using Infrastructure.Submissions;
using Moq;
using NUnit.Framework;

namespace Tests.Infrastructure.Submissions;

/// <summary>ST-013: pravo na pregled predaja iz evidencije angažovanja (ST-005, US-7.2).</summary>
[TestFixture]
public sealed class EngagementStaffAccessCheckerTests
{
    private static readonly Guid Ers = DemoActivities.ErsOfferingId;
    private static readonly Guid Oib = Guid.Parse("33333333-0000-0000-0000-000000000002");
    private static readonly Guid ErsPrethodnaGodina = Guid.Parse("33333333-0000-0000-0000-000000000003");

    private EngagementStaffAccessChecker _checker = null!;

    [SetUp]
    public void SetUp() =>
        _checker = new EngagementStaffAccessChecker(DemoData.CreateStaffOfferingsReader());

    // --- Pozitivni ---

    [Test]
    public async Task OdgovorniNastavnikNaIzvodjenju_ImaPristup() =>
        Assert.That(await _checker.IsStaffAssignedToOfferingAsync(DemoData.DemoTeacherId, Ers), Is.True);

    [Test]
    public async Task AsistentNaIzvodjenju_ImaPristup() =>
        Assert.That(await _checker.IsStaffAssignedToOfferingAsync(DemoData.DemoAssistantId, Oib), Is.True);

    // --- Negativni ---

    [Test]
    public async Task UklonjenoAngazovanje_NemaPristup() =>
        // Demo asistentkinja je uklonjena sa ERS (US-7.8).
        Assert.That(await _checker.IsStaffAssignedToOfferingAsync(DemoData.DemoAssistantId, Ers), Is.False);

    [Test]
    public async Task Student_NemaPristup() =>
        Assert.That(await _checker.IsStaffAssignedToOfferingAsync(DemoData.DemoStudentId, Ers), Is.False);

    [Test]
    public async Task NastavnikNaDrugomIzvodjenju_NemaPristup() =>
        Assert.That(await _checker.IsStaffAssignedToOfferingAsync(DemoData.DemoTeacherId, Guid.NewGuid()), Is.False);

    [Test]
    public async Task NastavnikNaDrugomIzvodjenjuIstogPredmeta_NemaPristup() =>
        // ERS 2025/26 je isti predmet kao ERS 2026/27, ali drugo izvođenje.
        Assert.That(await _checker.IsStaffAssignedToOfferingAsync(DemoData.DemoTeacherId, ErsPrethodnaGodina), Is.False);

    // --- Granični ---

    [Test]
    public async Task PrazniIdentifikatori_NemaPristupINeCitaEvidenciju()
    {
        var reader = new Mock<IStaffOfferingsReader>(MockBehavior.Strict);
        var checker = new EngagementStaffAccessChecker(reader.Object);

        var emptyUser = await checker.IsStaffAssignedToOfferingAsync(Guid.Empty, Ers);
        var emptyOffering = await checker.IsStaffAssignedToOfferingAsync(DemoData.DemoTeacherId, Guid.Empty);

        Assert.Multiple(() =>
        {
            Assert.That(emptyUser, Is.False);
            Assert.That(emptyOffering, Is.False);
        });
    }

    [Test]
    public async Task NepoznataUloga_NemaPristup()
    {
        var userId = Guid.NewGuid();
        var reader = new Mock<IStaffOfferingsReader>();
        reader.Setup(r => r.ListActiveForUserAsync(userId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(new[] { new TeachingOfferingDto(Ers, "ERS", "2026/27", Responsibility.Unknown) });

        var checker = new EngagementStaffAccessChecker(reader.Object);

        Assert.That(await checker.IsStaffAssignedToOfferingAsync(userId, Ers), Is.False);
    }

    [Test]
    public void BezEvidencijeAngazovanja_KonstruktorOdbija() =>
        Assert.Throws<ArgumentNullException>(() => new EngagementStaffAccessChecker(null!));
}
