using Moq;
using NUnit.Framework;
using Application.Materials;
using Domain.Materials;
using Infrastructure.Materials;

namespace Tests.Application;

/// <summary>
/// ST-009, US-08: objava materijala.
/// Greške se vraćaju kao MaterialResult (ADR-0005), ne kao izuzeci.
/// </summary>
[TestFixture]
public sealed class PublishMaterialHandlerTests
{
    private static readonly Guid TeacherId = Guid.NewGuid();
    private static readonly Guid OfferingId = Guid.NewGuid();

    private static InMemoryOfferingStaffChecker StaffOnOffering() =>
        new([(TeacherId, OfferingId)]);

    private static Material Draft() =>
        new(Guid.NewGuid(), OfferingId, "Predavanje 1", "Uvod");

    private static Mock<IMaterialRepository> RepositoryWith(Material material)
    {
        var repository = new Mock<IMaterialRepository>();
        repository
            .Setup(x => x.GetByIdAsync(material.Id, It.IsAny<CancellationToken>()))
            .ReturnsAsync(material);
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

    // --- Promena stanja iz nacrta u objavljen (tačka 1) ---

    [Test]
    public async Task HandleAsync_TeacherPublishesDraftAndSavesIt()
    {
        var material = Draft();
        var repository = RepositoryWith(material);
        var handler = new PublishMaterialHandler(repository.Object, StaffOnOffering());

        var result = await handler.HandleAsync(new PublishMaterialCommand(TeacherId, material.Id));

        Assert.That(result.IsSuccess, Is.True);
        repository.Verify(x => x.UpdateAsync(
            It.Is<Material>(m =>
                m.Id == material.Id &&
                m.PublicationState == MaterialPublicationState.Published),
            It.IsAny<CancellationToken>()), Times.Once);
    }

    [Test]
    public async Task HandleAsync_PublishedStateIsStoredInRepository()
    {
        var repository = new InMemoryMaterialRepository();
        var material = Draft();
        await repository.AddAsync(material);
        var handler = new PublishMaterialHandler(repository, StaffOnOffering());

        await handler.HandleAsync(new PublishMaterialCommand(TeacherId, material.Id));
        var saved = await repository.GetByIdAsync(material.Id);

        Assert.That(saved!.PublicationState, Is.EqualTo(MaterialPublicationState.Published));
    }

    [Test]
    public async Task HandleAsync_PublishesOnlyRequestedMaterial()
    {
        var repository = new InMemoryMaterialRepository();
        var target = Draft();
        var other = Draft();
        await repository.AddAsync(target);
        await repository.AddAsync(other);
        var handler = new PublishMaterialHandler(repository, StaffOnOffering());

        await handler.HandleAsync(new PublishMaterialCommand(TeacherId, target.Id));
        var savedOther = await repository.GetByIdAsync(other.Id);

        Assert.That(savedOther!.PublicationState, Is.EqualTo(MaterialPublicationState.Draft));
    }

    [Test]
    public async Task HandleAsync_UnknownMaterialReturnsNotFoundWithoutAskingStaffChecker()
    {
        var repository = new Mock<IMaterialRepository>();
        var checker = new Mock<IOfferingStaffChecker>();
        var handler = new PublishMaterialHandler(repository.Object, checker.Object);

        var result = await handler.HandleAsync(new PublishMaterialCommand(TeacherId, Guid.NewGuid()));

        AssertFailure(result, "materijal.nije_pronadjen", "Materijal nije pronađen.");
        checker.Verify(x => x.IsStaffOnOfferingAsync(
            It.IsAny<Guid>(), It.IsAny<Guid>(), It.IsAny<CancellationToken>()), Times.Never);
        VerifyNothingSaved(repository);
    }

    [Test]
    public async Task HandleAsync_AlreadyPublishedReturnsNotDraftAndSavesNothing()
    {
        var material = Draft();
        material.Publish();
        var repository = RepositoryWith(material);
        var handler = new PublishMaterialHandler(repository.Object, StaffOnOffering());

        var result = await handler.HandleAsync(new PublishMaterialCommand(TeacherId, material.Id));

        AssertFailure(result, "materijal.nije_nacrt", "Objaviti se može samo materijal u stanju nacrta.");
        Assert.That(material.PublicationState, Is.EqualTo(MaterialPublicationState.Published));
        VerifyNothingSaved(repository);
    }

    // --- Provera nastavnog osoblja izvođenja, ST-005 (tačka 1) ---

    [Test]
    public async Task HandleAsync_RejectsUserWhoIsNotStaffAndSavesNothing()
    {
        var material = Draft();
        var repository = RepositoryWith(material);
        var handler = new PublishMaterialHandler(repository.Object, StaffOnOffering());

        var result = await handler.HandleAsync(new PublishMaterialCommand(Guid.NewGuid(), material.Id));

        AssertFailure(result, "materijal.pristup_odbijen", "Samo nastavno osoblje izvođenja može objaviti materijal.");
        Assert.That(material.PublicationState, Is.EqualTo(MaterialPublicationState.Draft));
        VerifyNothingSaved(repository);
    }

    [Test]
    public async Task HandleAsync_RejectsStaffOfAnotherOfferingAndSavesNothing()
    {
        var material = Draft();
        var repository = RepositoryWith(material);
        var otherOfferingStaff = new InMemoryOfferingStaffChecker([(TeacherId, Guid.NewGuid())]);
        var handler = new PublishMaterialHandler(repository.Object, otherOfferingStaff);

        var result = await handler.HandleAsync(new PublishMaterialCommand(TeacherId, material.Id));

        Assert.That(result.Error.Code, Is.EqualTo("materijal.pristup_odbijen"));
        Assert.That(material.PublicationState, Is.EqualTo(MaterialPublicationState.Draft));
        VerifyNothingSaved(repository);
    }

    [Test]
    public async Task HandleAsync_RejectsMissingUserWithoutAskingStaffChecker()
    {
        var material = Draft();
        var repository = RepositoryWith(material);
        var checker = new Mock<IOfferingStaffChecker>();
        var handler = new PublishMaterialHandler(repository.Object, checker.Object);

        var result = await handler.HandleAsync(new PublishMaterialCommand(Guid.Empty, material.Id));

        Assert.That(result.Error.Code, Is.EqualTo("materijal.pristup_odbijen"));
        checker.Verify(x => x.IsStaffOnOfferingAsync(
            It.IsAny<Guid>(), It.IsAny<Guid>(), It.IsAny<CancellationToken>()), Times.Never);
        VerifyNothingSaved(repository);
    }

    [Test]
    public async Task HandleAsync_ChecksAccessBeforeRevealingPublicationState()
    {
        var material = Draft();
        material.Publish();
        var repository = RepositoryWith(material);
        var handler = new PublishMaterialHandler(repository.Object, StaffOnOffering());

        // Korisnik van osoblja dobija odbijanje pristupa, ne podatak da materijal nije nacrt.
        var result = await handler.HandleAsync(new PublishMaterialCommand(Guid.NewGuid(), material.Id));

        Assert.That(result.Error.Code, Is.EqualTo("materijal.pristup_odbijen"));
    }

    [Test]
    public async Task HandleAsync_AsksStaffCheckerForRequestingUserAndMaterialOffering()
    {
        var material = Draft();
        var repository = RepositoryWith(material);
        var checker = new Mock<IOfferingStaffChecker>();
        checker.Setup(x => x.IsStaffOnOfferingAsync(TeacherId, OfferingId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(true);
        var handler = new PublishMaterialHandler(repository.Object, checker.Object);

        await handler.HandleAsync(new PublishMaterialCommand(TeacherId, material.Id));

        checker.Verify(x => x.IsStaffOnOfferingAsync(
            TeacherId, OfferingId, It.IsAny<CancellationToken>()), Times.Once);
    }

    // --- Granično: greška repozitorijuma se prosleđuje ---

    [Test]
    public async Task HandleAsync_SaveFails_ReturnsRepositoryError()
    {
        var material = Draft();
        var repository = RepositoryWith(material);
        repository
            .Setup(x => x.UpdateAsync(It.IsAny<Material>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(MaterialResult<Unit>.Failure("zahtev.otkazan", "Zahtev je otkazan.", new Unit()));
        var handler = new PublishMaterialHandler(repository.Object, StaffOnOffering());

        var result = await handler.HandleAsync(new PublishMaterialCommand(TeacherId, material.Id));

        AssertFailure(result, "zahtev.otkazan", "Zahtev je otkazan.");
    }
}
