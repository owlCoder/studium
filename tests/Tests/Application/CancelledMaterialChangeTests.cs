using Application.Materials;
using Domain.Materials;
using Infrastructure.Materials;
using Moq;
using NUnit.Framework;

namespace Tests.Application;

/// <summary>
/// ST-009 i ST-010: zahtev otkazan usred obrade (posle provere prava, pre čuvanja) vraća
/// <c>zahtev.otkazan</c> i ne menja sačuvan materijal. Važi za sve izmene materijala:
/// naziv i opis (US-02), objavu (US-08), povlačenje (US-09) i premeštanje (ST-010, US-06).
/// </summary>
[TestFixture]
public sealed class CancelledMaterialChangeTests
{
    private static readonly Guid TeacherId = Guid.NewGuid();
    private static readonly Guid OfferingId = Guid.NewGuid();
    private static readonly Guid FolderId = Guid.NewGuid();

    private InMemoryMaterialRepository _materials = null!;
    private CancellationTokenSource _cancellation = null!;
    private IOfferingStaffChecker _staffChecker = null!;

    [SetUp]
    public async Task SetUp()
    {
        var store = new InMemoryMaterialStore();
        _materials = new InMemoryMaterialRepository(store);
        var folder = new MaterialFolder(FolderId, OfferingId, MaterialFolder.RootId, "Predavanja", 0);
        Assert.That((await new InMemoryMaterialFolderRepository(store).AddAsync(folder)).IsSuccess, Is.True);
        _cancellation = new CancellationTokenSource();

        // Korisnik ima pravo, ali se zahtev otkazuje baš tokom provere prava.
        var staffChecker = new Mock<IOfferingStaffChecker>();
        staffChecker
            .Setup(s => s.IsStaffOnOfferingAsync(TeacherId, OfferingId, It.IsAny<CancellationToken>()))
            .Callback(() => _cancellation.Cancel())
            .ReturnsAsync(true);
        _staffChecker = staffChecker.Object;
    }

    [TearDown]
    public void TearDown() => _cancellation.Dispose();

    private async Task<Guid> AddMaterialAsync(bool published = false)
    {
        var material = new Material(Guid.NewGuid(), OfferingId, "Predavanje 1", "Uvod", FolderId);
        if (published)
            material.Publish();
        Assert.That((await _materials.AddAsync(material)).IsSuccess, Is.True);
        return material.Id;
    }

    private async Task AssertCancelledAndUnchangedAsync(
        MaterialResult<Unit> result, Guid materialId, MaterialPublicationState expectedState)
    {
        var stored = (await _materials.GetByIdAsync(materialId)).Value;
        Assert.Multiple(() =>
        {
            Assert.That(result.Error.Code, Is.EqualTo("zahtev.otkazan"));
            Assert.That(stored.Name, Is.EqualTo("Predavanje 1"));
            Assert.That(stored.Description, Is.EqualTo("Uvod"));
            Assert.That(stored.LastModifiedAt, Is.Null);
            Assert.That(stored.PublicationState, Is.EqualTo(expectedState));
            Assert.That(stored.FolderId, Is.EqualTo(FolderId));
        });
    }

    [Test]
    public async Task UpdateDetails_CancelledDuringProcessing_KeepsNameAndDescription()
    {
        var id = await AddMaterialAsync();
        var handler = new UpdateMaterialDetailsHandler(_materials, _staffChecker, TimeProvider.System);

        var result = await handler.HandleAsync(
            new UpdateMaterialDetailsCommand(TeacherId, id, "Novi naziv", "Novi opis"), _cancellation.Token);

        await AssertCancelledAndUnchangedAsync(result, id, MaterialPublicationState.Draft);
    }

    [Test]
    public async Task Publish_CancelledDuringProcessing_MaterialStaysDraft()
    {
        var id = await AddMaterialAsync();
        var handler = new PublishMaterialHandler(
            _materials,
            new InMemoryMaterialAttachmentRepository(),
            new Mock<IAttachmentFileStorage>(MockBehavior.Strict).Object,
            _staffChecker);

        var result = await handler.HandleAsync(new PublishMaterialCommand(TeacherId, id), _cancellation.Token);

        await AssertCancelledAndUnchangedAsync(result, id, MaterialPublicationState.Draft);
    }

    [Test]
    public async Task Withdraw_CancelledDuringProcessing_MaterialStaysPublished()
    {
        var id = await AddMaterialAsync(published: true);
        var handler = new WithdrawMaterialHandler(_materials, _staffChecker);

        var result = await handler.HandleAsync(new WithdrawMaterialCommand(TeacherId, id), _cancellation.Token);

        await AssertCancelledAndUnchangedAsync(result, id, MaterialPublicationState.Published);
    }

    [Test]
    public async Task MoveToRoot_CancelledDuringProcessing_MaterialStaysInFolder()
    {
        var id = await AddMaterialAsync();
        var handler = new MoveMaterialToFolderHandler(_materials, _staffChecker);

        var result = await handler.HandleAsync(
            new MoveMaterialToFolderCommand(TeacherId, id, MaterialFolder.RootId), _cancellation.Token);

        await AssertCancelledAndUnchangedAsync(result, id, MaterialPublicationState.Draft);
    }
}
