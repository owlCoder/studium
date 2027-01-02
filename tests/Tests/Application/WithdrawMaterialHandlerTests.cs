using Application.Materials;
using Domain.Materials;
using Infrastructure.Materials;
using Moq;
using NUnit.Framework;

namespace Tests.Application;

/// <summary>
/// ST-009, US-09 (tačka 1): nastavnik povlači objavljen materijal.
/// Greške se vraćaju kao MaterialResult (ADR-0005), ne kao izuzeci.
/// </summary>
[TestFixture]
public sealed class WithdrawMaterialHandlerTests
{
    private static readonly Guid TeacherId = Guid.NewGuid();
    private static readonly Guid OtherUserId = Guid.NewGuid();
    private static readonly Guid OfferingId = Guid.NewGuid();

    private const string AccessDeniedMessage = "Samo nastavno osoblje izvođenja može povući materijal.";
    private const string NotPublishedMessage = "Povući se može samo objavljen materijal.";

    private static InMemoryOfferingStaffChecker StaffOnOffering() =>
        new([(TeacherId, OfferingId)]);

    private static Material Draft(Guid? offeringId = null) =>
        new(Guid.NewGuid(), offeringId ?? OfferingId, "Predavanje 1", "Uvod");

    private static Material Published(Guid? offeringId = null)
    {
        var material = Draft(offeringId);
        material.Publish();
        return material;
    }

    // Moq bez Setup-a za UpdateAsync vraća null umesto MaterialResult, pa se uspeh zadaje izričito.
    private static Mock<IMaterialRepository> RepositoryWith(Material material)
    {
        var repository = new Mock<IMaterialRepository>();
        repository
            .Setup(x => x.GetByIdAsync(material.Id, It.IsAny<CancellationToken>()))
            .ReturnsAsync(MaterialResult<Material>.Success(material));
        repository
            .Setup(x => x.UpdateAsync(It.IsAny<Material>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(MaterialResult<Unit>.Success(new Unit()));
        return repository;
    }

    private static void VerifyNothingSaved(Mock<IMaterialRepository> repository) =>
        repository.Verify(x => x.UpdateAsync(
            It.IsAny<Material>(),
            It.IsAny<CancellationToken>()), Times.Never);

    private static void AssertFailure(MaterialResult<Unit> result, string code, string message)
    {
        Assert.Multiple(() =>
        {
            Assert.That(result.IsFailure, Is.True);
            Assert.That(result.Error.Code, Is.EqualTo(code));
            Assert.That(result.Error.Message, Is.EqualTo(message));
        });
    }

    // Pozitivno ponašanje

    [Test]
    public async Task HandleAsync_TeacherWithdrawsPublishedMaterialAndSavesIt()
    {
        var material = Published();
        var repository = RepositoryWith(material);
        var handler = new WithdrawMaterialHandler(repository.Object, StaffOnOffering());

        var result = await handler.HandleAsync(new WithdrawMaterialCommand(TeacherId, material.Id));

        Assert.Multiple(() =>
        {
            Assert.That(result.IsSuccess, Is.True);
            Assert.That(result.Error.Code, Is.Empty);
        });
        repository.Verify(x => x.UpdateAsync(
            It.Is<Material>(m =>
                m.Id == material.Id &&
                m.PublicationState == MaterialPublicationState.Withdrawn),
            It.IsAny<CancellationToken>()), Times.Once);
    }

    [Test]
    public async Task HandleAsync_WithdrawnMaterialStaysInRepositoryAndIsNotDeleted()
    {
        var repository = new InMemoryMaterialRepository();
        var material = Published();
        await repository.AddAsync(material);
        var handler = new WithdrawMaterialHandler(repository, StaffOnOffering());

        var result = await handler.HandleAsync(new WithdrawMaterialCommand(TeacherId, material.Id));

        var saved = (await repository.GetByIdAsync(material.Id)).Value;
        Assert.Multiple(() =>
        {
            Assert.That(result.IsSuccess, Is.True);
            Assert.That(saved.Id, Is.EqualTo(material.Id));
            Assert.That(saved.PublicationState, Is.EqualTo(MaterialPublicationState.Withdrawn));
            Assert.That(saved.Name, Is.EqualTo("Predavanje 1"));
        });
    }

    [Test]
    public async Task HandleAsync_WithdrawsOnlyRequestedMaterial()
    {
        var repository = new InMemoryMaterialRepository();
        var target = Published();
        var other = Published();
        await repository.AddAsync(target);
        await repository.AddAsync(other);
        var handler = new WithdrawMaterialHandler(repository, StaffOnOffering());

        await handler.HandleAsync(new WithdrawMaterialCommand(TeacherId, target.Id));

        var otherSaved = (await repository.GetByIdAsync(other.Id)).Value;
        Assert.That(otherSaved.PublicationState, Is.EqualTo(MaterialPublicationState.Published));
    }

    // Negativno ponašanje: pristup

    [Test]
    public async Task HandleAsync_UnknownMaterial_ReturnsNotFoundAndSavesNothing()
    {
        var repository = new Mock<IMaterialRepository>();
        repository
            .Setup(x => x.GetByIdAsync(It.IsAny<Guid>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(MaterialResult<Material>.Failure("materijal.nije_pronadjen", "Materijal ne postoji.", new Material()));
        var handler = new WithdrawMaterialHandler(repository.Object, StaffOnOffering());

        var result = await handler.HandleAsync(new WithdrawMaterialCommand(TeacherId, Guid.NewGuid()));

        AssertFailure(result, "materijal.nije_pronadjen", "Materijal nije pronađen.");
        VerifyNothingSaved(repository);
    }

    [Test]
    public async Task HandleAsync_UserNotStaffOfOffering_IsDeniedAndStateStaysPublished()
    {
        var material = Published();
        var repository = RepositoryWith(material);
        var handler = new WithdrawMaterialHandler(repository.Object, StaffOnOffering());

        var result = await handler.HandleAsync(new WithdrawMaterialCommand(OtherUserId, material.Id));

        AssertFailure(result, "materijal.pristup_odbijen", AccessDeniedMessage);
        Assert.That(material.PublicationState, Is.EqualTo(MaterialPublicationState.Published));
        VerifyNothingSaved(repository);
    }

    [Test]
    public async Task HandleAsync_StaffOfAnotherOffering_IsDenied()
    {
        var material = Published(offeringId: Guid.NewGuid());
        var repository = RepositoryWith(material);
        var handler = new WithdrawMaterialHandler(repository.Object, StaffOnOffering());

        var result = await handler.HandleAsync(new WithdrawMaterialCommand(TeacherId, material.Id));

        AssertFailure(result, "materijal.pristup_odbijen", AccessDeniedMessage);
        VerifyNothingSaved(repository);
    }

    [Test]
    public async Task HandleAsync_EmptyUserId_IsDeniedWithoutAskingStaffChecker()
    {
        var material = Published();
        var repository = RepositoryWith(material);
        var checker = new Mock<IOfferingStaffChecker>();
        var handler = new WithdrawMaterialHandler(repository.Object, checker.Object);

        var result = await handler.HandleAsync(new WithdrawMaterialCommand(Guid.Empty, material.Id));

        AssertFailure(result, "materijal.pristup_odbijen", AccessDeniedMessage);
        checker.Verify(x => x.IsStaffOnOfferingAsync(
            It.IsAny<Guid>(), It.IsAny<Guid>(), It.IsAny<CancellationToken>()), Times.Never);
        VerifyNothingSaved(repository);
    }

    [Test]
    public async Task HandleAsync_NotStaffAndDraft_IsDeniedBeforeStateIsRevealed()
    {
        var material = Draft();
        var repository = RepositoryWith(material);
        var handler = new WithdrawMaterialHandler(repository.Object, StaffOnOffering());

        var result = await handler.HandleAsync(new WithdrawMaterialCommand(OtherUserId, material.Id));

        // Odbijen pristup, a ne materijal.nije_objavljen: stanje se ne otkriva korisniku bez prava.
        AssertFailure(result, "materijal.pristup_odbijen", AccessDeniedMessage);
    }

    // Negativno ponašanje: stanje

    [Test]
    public async Task HandleAsync_Draft_ReturnsNotPublishedAndStateStaysDraft()
    {
        var material = Draft();
        var repository = RepositoryWith(material);
        var handler = new WithdrawMaterialHandler(repository.Object, StaffOnOffering());

        var result = await handler.HandleAsync(new WithdrawMaterialCommand(TeacherId, material.Id));

        AssertFailure(result, "materijal.nije_objavljen", NotPublishedMessage);
        Assert.That(material.PublicationState, Is.EqualTo(MaterialPublicationState.Draft));
        VerifyNothingSaved(repository);
    }

    // Negativno ponašanje: otkazivanje i greška repozitorijuma

    [Test]
    public async Task HandleAsync_CancelledRequest_ReturnsCancelledNotAccessDenied()
    {
        var material = Published();
        var repository = RepositoryWith(material);
        var handler = new WithdrawMaterialHandler(repository.Object, StaffOnOffering());
        using var cts = new CancellationTokenSource();
        cts.Cancel();

        var result = await handler.HandleAsync(new WithdrawMaterialCommand(TeacherId, material.Id), cts.Token);

        AssertFailure(result, "zahtev.otkazan", "Zahtev je otkazan.");
        Assert.That(material.PublicationState, Is.EqualTo(MaterialPublicationState.Published));
        VerifyNothingSaved(repository);
    }

    [Test]
    public async Task HandleAsync_RepositoryUpdateFails_ErrorIsReturnedNotSuccess()
    {
        var material = Published();
        var repository = RepositoryWith(material);
        repository
            .Setup(x => x.UpdateAsync(It.IsAny<Material>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(MaterialResult<Unit>.Failure(
                "materijal.nije_pronadjen",
                $"Materijal sa identifikatorom '{material.Id}' ne postoji.",
                new Unit()));
        var handler = new WithdrawMaterialHandler(repository.Object, StaffOnOffering());

        var result = await handler.HandleAsync(new WithdrawMaterialCommand(TeacherId, material.Id));

        AssertFailure(result, "materijal.nije_pronadjen", $"Materijal sa identifikatorom '{material.Id}' ne postoji.");
    }

    [Test]
    public async Task HandleAsync_TokenCancelledAfterChecks_RepositoryCancellationIsReported()
    {
        var material = Published();
        var repository = RepositoryWith(material);
        repository
            .Setup(x => x.UpdateAsync(It.IsAny<Material>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(MaterialResult<Unit>.Failure("zahtev.otkazan", "Zahtev je otkazan.", new Unit()));
        var handler = new WithdrawMaterialHandler(repository.Object, StaffOnOffering());

        var result = await handler.HandleAsync(new WithdrawMaterialCommand(TeacherId, material.Id));

        AssertFailure(result, "zahtev.otkazan", "Zahtev je otkazan.");
    }

    // Granično ponašanje

    [Test]
    public async Task HandleAsync_WithdrawnTwice_SecondReturnsNotPublishedAndSavesOnce()
    {
        var material = Published();
        var repository = RepositoryWith(material);
        var handler = new WithdrawMaterialHandler(repository.Object, StaffOnOffering());

        var first = await handler.HandleAsync(new WithdrawMaterialCommand(TeacherId, material.Id));
        var second = await handler.HandleAsync(new WithdrawMaterialCommand(TeacherId, material.Id));

        Assert.Multiple(() =>
        {
            Assert.That(first.IsSuccess, Is.True);
            Assert.That(second.IsFailure, Is.True);
            Assert.That(second.Error.Code, Is.EqualTo("materijal.nije_objavljen"));
            Assert.That(material.PublicationState, Is.EqualTo(MaterialPublicationState.Withdrawn));
        });
        repository.Verify(x => x.UpdateAsync(
            It.IsAny<Material>(), It.IsAny<CancellationToken>()), Times.Once);
    }
}
