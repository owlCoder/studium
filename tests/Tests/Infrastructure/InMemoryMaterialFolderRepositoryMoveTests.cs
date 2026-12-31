using Application.Materials;
using Domain.Materials;
using Infrastructure.Materials;
using NUnit.Framework;

namespace Tests.Infrastructure;

/// <summary>
/// Memorijski repozitorijum fascikli, ST-010, US-08: provera ciklusa i izmena su nedeljive.
/// Pravila premeštanja i greške pokriva <c>MoveMaterialFolderHandlerTests</c>.
/// </summary>
[TestFixture]
public sealed class InMemoryMaterialFolderRepositoryMoveTests
{
    // Preplitanje niti zavisi od rasporeda, pa se slučaj ponavlja.
    private const int Repetitions = 2000;

    // A u B i B u A istovremeno: svako premeštanje je ispravno samo za sebe, a oba zajedno su ciklus.
    [Test]
    public async Task MoveAsync_TwoFoldersIntoEachOther_OnlyOneSucceeds()
    {
        for (var i = 0; i < Repetitions; i++)
        {
            var offeringId = Guid.NewGuid();
            var repository = new InMemoryMaterialFolderRepository();
            var first = new MaterialFolder(Guid.NewGuid(), offeringId, MaterialFolder.RootId, "A", 0);
            var second = new MaterialFolder(Guid.NewGuid(), offeringId, MaterialFolder.RootId, "B", 1);
            await repository.AddAsync(first);
            await repository.AddAsync(second);

            // Obe niti kreću u istom trenutku, da bi se premeštanja zaista preklopila.
            using var start = new Barrier(participantCount: 2);
            Task<MaterialResult<Unit>> Move(Guid id, Guid targetId) => Task.Run(() =>
            {
                start.SignalAndWait();
                return repository.MoveAsync(id, targetId);
            });
            var results = await Task.WhenAll(Move(first.Id, second.Id), Move(second.Id, first.Id));

            Assert.That(results.Count(r => r.IsSuccess), Is.EqualTo(1));
            Assert.That(results.Single(r => r.IsFailure).Error.Code, Is.EqualTo("fascikla.ciklus"));
            var folders = (await repository.ListByOfferingAsync(offeringId)).Value;
            Assert.That(MaterialStructureTree.Build(folders, []).IsSuccess, Is.True);
        }
    }

    [Test]
    public async Task MoveAsync_CancelledRequest_ChangesNothing()
    {
        var repository = new InMemoryMaterialFolderRepository();
        var offeringId = Guid.NewGuid();
        var parent = new MaterialFolder(Guid.NewGuid(), offeringId, MaterialFolder.RootId, "A", 0);
        var folder = new MaterialFolder(Guid.NewGuid(), offeringId, MaterialFolder.RootId, "B", 1);
        await repository.AddAsync(parent);
        await repository.AddAsync(folder);

        var result = await repository.MoveAsync(folder.Id, parent.Id, new CancellationToken(canceled: true));

        Assert.That(result.Error.Code, Is.EqualTo("zahtev.otkazan"));
        Assert.That((await repository.GetByIdAsync(folder.Id)).Value.ParentFolderId, Is.EqualTo(MaterialFolder.RootId));
    }
}
