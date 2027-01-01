using Application.Materials;
using Domain.Materials;
using Infrastructure.Materials;
using Moq;
using NUnit.Framework;

namespace Tests.Application;

/// <summary>
/// ST-009 i ST-010: drugi nastavnik sačuva isti materijal dok je zahtev u obradi (posle učitavanja,
/// pre čuvanja). Zahtev tada vraća <c>materijal.zastarela_verzija</c>, a ranija izmena ostaje sačuvana.
/// Važi za sve izmene materijala: naziv i opis (US-02), objavu (US-08), povlačenje (US-09) i
/// premeštanje (ST-010, US-06).
/// </summary>
[TestFixture]
public sealed class ConcurrentMaterialChangeTests
{
    private static readonly Guid TeacherId = Guid.NewGuid();
    private static readonly Guid OfferingId = Guid.NewGuid();
    private static readonly Guid FolderId = Guid.NewGuid();

    private InMemoryMaterialRepository _materials = null!;
    private Guid _materialId;

    [SetUp]
    public async Task SetUp()
    {
        var store = new InMemoryMaterialStore();
        _materials = new InMemoryMaterialRepository(store);
        var folder = new MaterialFolder(FolderId, OfferingId, MaterialFolder.RootId, "Predavanja", 0);
        Assert.That((await new InMemoryMaterialFolderRepository(store).AddAsync(folder)).IsSuccess, Is.True);
    }

    private async Task AddMaterialAsync(bool published)
    {
        var material = new Material(Guid.NewGuid(), OfferingId, "Predavanje 1", "Uvod", FolderId);
        if (published)
            material.Publish();
        Assert.That((await _materials.AddAsync(material)).IsSuccess, Is.True);
        _materialId = material.Id;
    }

    // Provera prava je između učitavanja i čuvanja, pa se tuđa izmena čuva baš tada.
    private IOfferingStaffChecker StaffCheckerDuringWhich(Action<Material> otherChange)
    {
        var staffChecker = new Mock<IOfferingStaffChecker>();
        staffChecker
            .Setup(s => s.IsStaffOnOfferingAsync(TeacherId, OfferingId, It.IsAny<CancellationToken>()))
            .Returns(async () =>
            {
                var material = (await _materials.GetByIdAsync(_materialId)).Value;
                otherChange(material);
                Assert.That((await _materials.UpdateAsync(material)).IsSuccess, Is.True);
                return true;
            });
        return staffChecker.Object;
    }

    private async Task<Material> AssertStaleAndLoadStoredAsync(MaterialResult<Unit> result)
    {
        Assert.That(result.IsFailure, Is.True);
        Assert.That(result.Error.Code, Is.EqualTo("materijal.zastarela_verzija"));
        return (await _materials.GetByIdAsync(_materialId)).Value;
    }

    [Test]
    public async Task Move_MaterialWithdrawnMeanwhile_StaysWithdrawnInItsFolder()
    {
        await AddMaterialAsync(published: true);
        var handler = new MoveMaterialToFolderHandler(
            _materials, StaffCheckerDuringWhich(m => m.Withdraw()));

        var result = await handler.HandleAsync(new MoveMaterialToFolderCommand(TeacherId, _materialId, MaterialFolder.RootId));

        var stored = await AssertStaleAndLoadStoredAsync(result);
        Assert.Multiple(() =>
        {
            Assert.That(stored.PublicationState, Is.EqualTo(MaterialPublicationState.Withdrawn));
            Assert.That(stored.FolderId, Is.EqualTo(FolderId));
        });
    }

    [Test]
    public async Task UpdateDetails_MaterialWithdrawnMeanwhile_StaysWithdrawnWithOldDetails()
    {
        await AddMaterialAsync(published: true);
        var handler = new UpdateMaterialDetailsHandler(
            _materials, StaffCheckerDuringWhich(m => m.Withdraw()), TimeProvider.System);

        var result = await handler.HandleAsync(
            new UpdateMaterialDetailsCommand(TeacherId, _materialId, "Novi naziv", "Novi opis"));

        var stored = await AssertStaleAndLoadStoredAsync(result);
        Assert.Multiple(() =>
        {
            Assert.That(stored.PublicationState, Is.EqualTo(MaterialPublicationState.Withdrawn));
            Assert.That(stored.Name, Is.EqualTo("Predavanje 1"));
            Assert.That(stored.LastModifiedAt, Is.Null);
        });
    }

    [Test]
    public async Task Publish_MaterialMovedMeanwhile_StaysDraftOnNewPlace()
    {
        await AddMaterialAsync(published: false);
        var handler = new PublishMaterialHandler(
            _materials,
            new InMemoryMaterialAttachmentRepository(),
            new Mock<IAttachmentFileStorage>(MockBehavior.Strict).Object,
            StaffCheckerDuringWhich(m => m.MoveToFolder(MaterialFolder.RootId, sortOrder: 0)));

        var result = await handler.HandleAsync(new PublishMaterialCommand(TeacherId, _materialId));

        var stored = await AssertStaleAndLoadStoredAsync(result);
        Assert.Multiple(() =>
        {
            Assert.That(stored.PublicationState, Is.EqualTo(MaterialPublicationState.Draft));
            Assert.That(stored.FolderId, Is.EqualTo(MaterialFolder.RootId));
        });
    }

    [Test]
    public async Task Withdraw_MaterialMovedMeanwhile_StaysPublishedOnNewPlace()
    {
        await AddMaterialAsync(published: true);
        var handler = new WithdrawMaterialHandler(
            _materials, StaffCheckerDuringWhich(m => m.MoveToFolder(MaterialFolder.RootId, sortOrder: 0)));

        var result = await handler.HandleAsync(new WithdrawMaterialCommand(TeacherId, _materialId));

        var stored = await AssertStaleAndLoadStoredAsync(result);
        Assert.Multiple(() =>
        {
            Assert.That(stored.PublicationState, Is.EqualTo(MaterialPublicationState.Published));
            Assert.That(stored.FolderId, Is.EqualTo(MaterialFolder.RootId));
        });
    }
}
