using Application.Announcements;
using Application.Engagements;
using Domain.Staff;
using Infrastructure.Announcements;
using Infrastructure.Demo;
using Moq;
using NUnit.Framework;

namespace Tests.Application.Announcements;

[TestFixture]
public sealed class StaffAnnouncementAccessTests
{
    private static readonly Guid Ers = Guid.Parse("33333333-0000-0000-0000-000000000001");
    private static readonly Guid Oib = Guid.Parse("33333333-0000-0000-0000-000000000002");
    private static readonly Guid UserId = Guid.NewGuid();

    private string _path = string.Empty;
    private JsonPublishRightStore _publishRights = new(string.Empty);

    [SetUp]
    public void SetUp()
    {
        _path = Path.Combine(Path.GetTempPath(), "prava-objave-" + Guid.NewGuid().ToString("N") + ".json");
        _publishRights = new JsonPublishRightStore(_path);
    }

    [TearDown]
    public void TearDown()
    {
        File.Delete(_path);
    }
    
    private StaffAnnouncementAccess AccessWithRole(Guid offeringId, Responsibility role)
    {
        var staff = new Mock<IStaffOfferingsReader>();
        staff.Setup(s => s.ListActiveForUserAsync(UserId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(new[] { new TeachingOfferingDto(offeringId, "Predmet", "2026/27", role) });
        return new StaffAnnouncementAccess(staff.Object, _publishRights);
    }

    [Test]
    public async Task CanPublishAsync_KadaJeNastavnikDrugogPredmeta_VracaAccessDenied()
    {
        // Arrange
        var access = AccessWithRole(Oib, Responsibility.Teacher);

        // Act
        var result = await access.CanPublishAsync(UserId, Ers);

        // Assert
        Assert.That(result.Error, Is.EqualTo(AnnouncementAccessErrorCodes.AccessDenied));
    }

    [Test]
    public async Task CanPublishAsync_KadaJeNastavnikNaIzvodjenju_Uspeva()
    {
        var access = AccessWithRole(Ers, Responsibility.Teacher);

        var result = await access.CanPublishAsync(UserId, Ers);

        Assert.That(result.IsSuccess, Is.True);
    }

    [Test]
    public async Task CanPublishAsync_KadaAsistentNemaPravoObjave_VracaAccessDenied()
    {
        var access = AccessWithRole(Ers, Responsibility.Assistant);

        var write = await access.CanWriteAsync(UserId, Ers);
        var publish = await access.CanPublishAsync(UserId, Ers);

        Assert.That(write.IsSuccess, Is.True);
        Assert.That(publish.Error, Is.EqualTo(AnnouncementAccessErrorCodes.AccessDenied));
    }

    [Test]
    public async Task CanPublishAsync_KadaAsistentImaPravoObjave_Uspeva_APoOpozivuNe()
    {
        var access = AccessWithRole(Ers, Responsibility.Assistant);
        _publishRights.Grant(UserId, Ers);

        var granted = await access.CanPublishAsync(UserId, Ers);
        _publishRights.Revoke(UserId, Ers);
        var revoked = await access.CanPublishAsync(UserId, Ers);

        Assert.That(granted.IsSuccess, Is.True);
        Assert.That(revoked.Error, Is.EqualTo(AnnouncementAccessErrorCodes.AccessDenied));
    }

    [Test]
    public async Task CanPublishAsync_KadaAsistentImaPravoNaDrugomIzvodjenju_VracaAccessDenied()
    {
        var access = AccessWithRole(Ers, Responsibility.Assistant);
        _publishRights.Grant(UserId, Oib);

        var result = await access.CanPublishAsync(UserId, Ers);

        Assert.That(result.Error, Is.EqualTo(AnnouncementAccessErrorCodes.AccessDenied));
    }

    [Test]
    public async Task CanWriteAsync_KadaJeSaradnikUklonjenSaIzvodjenja_VracaAccessDenied()
    {
        // Demo asistentkinja je uklonjena sa ERS, a i dalje je angažovana na OIB (US-7.2).
        var access = new StaffAnnouncementAccess(DemoData.CreateStaffOfferingsReader(), _publishRights);

        var removed = await access.CanWriteAsync(DemoData.DemoAssistantId, Ers);
        var active = await access.CanWriteAsync(DemoData.DemoAssistantId, Oib);

        Assert.That(removed.Error, Is.EqualTo(AnnouncementAccessErrorCodes.AccessDenied));
        Assert.That(active.IsSuccess, Is.True);
    }
}
