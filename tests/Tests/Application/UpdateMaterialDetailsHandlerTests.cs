using Application.Materials;
using Domain.Materials;
using Infrastructure.Materials;
using Moq;
using NUnit.Framework;

namespace Tests.Application;

/// <summary>
/// ST-009, US-02: izmena naziva i opisa materijala i vreme poslednje izmene,
/// uz proveru da je korisnik nastavno osoblje izvođenja materijala (ST-005).
/// Greške se vraćaju kao MaterialResult (ADR-0005), ne kao izuzeci.
/// </summary>
[TestFixture]
public sealed class UpdateMaterialDetailsHandlerTests
{
    private static readonly DateTimeOffset Now = new(2026, 11, 10, 10, 0, 0, TimeSpan.Zero);
    private static readonly Guid TeacherId = Guid.NewGuid();
    private static readonly Guid OtherUserId = Guid.NewGuid();

    // Podrazumevano: TeacherId je nastavno osoblje na svakom izvođenju, drugi korisnici nisu.
    private static UpdateMaterialDetailsHandler CreateHandler(
        IMaterialRepository repository,
        TimeProvider? clock = null,
        IOfferingStaffChecker? staffChecker = null)
    {
        if (staffChecker is null)
        {
            var mock = new Mock<IOfferingStaffChecker>();
            mock.Setup(c => c.IsStaffOnOfferingAsync(TeacherId, It.IsAny<Guid>(), It.IsAny<CancellationToken>()))
                .ReturnsAsync(true);
            staffChecker = mock.Object;
        }

        return new(repository, staffChecker, clock ?? new FixedTimeProvider(Now));
    }

    private static async Task<(InMemoryMaterialRepository Repository, Material Material)> RepositoryWithAsync(
        string name = "Staro",
        string description = "Stari opis")
    {
        var repository = new InMemoryMaterialRepository();
        var material = new Material(Guid.NewGuid(), Guid.NewGuid(), name, description);
        await repository.AddAsync(material);
        return (repository, material);
    }

    private static void AssertUnchanged(Material stored)
    {
        Assert.Multiple(() =>
        {
            Assert.That(stored.Name, Is.EqualTo("Staro"));
            Assert.That(stored.Description, Is.EqualTo("Stari opis"));
            Assert.That(stored.LastModifiedAt, Is.Null);
        });
    }

    // --- Pozitivno ponašanje ---

    [Test]
    public async Task HandleAsync_UpdatesExistingMaterial()
    {
        var (repository, material) = await RepositoryWithAsync();
        var handler = CreateHandler(repository);

        var result = await handler.HandleAsync(
            new UpdateMaterialDetailsCommand(TeacherId, material.Id, " Novo ", "Novi opis"));
        var stored = (await repository.GetByIdAsync(material.Id)).Value;

        Assert.Multiple(() =>
        {
            Assert.That(result.IsSuccess, Is.True);
            Assert.That(stored.Name, Is.EqualTo("Novo"));
            Assert.That(stored.Description, Is.EqualTo("Novi opis"));
        });
    }

    [Test]
    public async Task HandleAsync_StoresLastModifiedTimeFromClock()
    {
        var (repository, material) = await RepositoryWithAsync();
        var handler = CreateHandler(repository);

        await handler.HandleAsync(new UpdateMaterialDetailsCommand(TeacherId, material.Id, "Novo", string.Empty));
        var stored = (await repository.GetByIdAsync(material.Id)).Value;

        Assert.That(stored.LastModifiedAt, Is.EqualTo(Now));
    }

    [Test]
    public async Task HandleAsync_ChangesOnlyRequestedMaterial()
    {
        var repository = new InMemoryMaterialRepository();
        var target = new Material(Guid.NewGuid(), Guid.NewGuid(), "Ciljni", string.Empty);
        var other = new Material(Guid.NewGuid(), Guid.NewGuid(), "Drugi", string.Empty);
        await repository.AddAsync(target);
        await repository.AddAsync(other);
        var handler = CreateHandler(repository);

        await handler.HandleAsync(new UpdateMaterialDetailsCommand(TeacherId, target.Id, "Izmenjen", string.Empty));
        var storedOther = (await repository.GetByIdAsync(other.Id)).Value;

        Assert.Multiple(() =>
        {
            Assert.That(storedOther.Name, Is.EqualTo("Drugi"));
            Assert.That(storedOther.LastModifiedAt, Is.Null);
        });
    }

    // --- Negativno: materijal ne postoji ---

    [Test]
    public async Task HandleAsync_UnknownMaterial_ReturnsNotFound()
    {
        var handler = CreateHandler(new InMemoryMaterialRepository());

        var result = await handler.HandleAsync(
            new UpdateMaterialDetailsCommand(TeacherId, Guid.NewGuid(), "Novo", string.Empty));

        Assert.Multiple(() =>
        {
            Assert.That(result.IsFailure, Is.True);
            Assert.That(result.Error.Code, Is.EqualTo("materijal.nije_pronadjen"));
            Assert.That(result.Error.Message, Is.EqualTo("Materijal nije pronađen."));
        });
    }

    // --- Negativno: validacija (preseljena iz Material.UpdateDetails) ---

    [TestCase("")]
    [TestCase("   ")]
    public async Task HandleAsync_BlankName_ReturnsValidationErrorAndKeepsPreviousValues(string name)
    {
        var (repository, material) = await RepositoryWithAsync();
        var handler = CreateHandler(repository);

        var result = await handler.HandleAsync(
            new UpdateMaterialDetailsCommand(TeacherId, material.Id, name, "Novi opis"));

        Assert.Multiple(() =>
        {
            Assert.That(result.IsFailure, Is.True);
            Assert.That(result.Error.Code, Is.EqualTo("materijal.validacija"));
            Assert.That(result.Error.Message, Is.EqualTo("Naziv materijala je obavezan."));
        });
        AssertUnchanged((await repository.GetByIdAsync(material.Id)).Value);
    }

    [Test]
    public async Task HandleAsync_MissingTime_ReturnsValidationErrorAndKeepsPreviousValues()
    {
        var (repository, material) = await RepositoryWithAsync();
        var handler = CreateHandler(repository, clock: new FixedTimeProvider(default));

        var result = await handler.HandleAsync(
            new UpdateMaterialDetailsCommand(TeacherId, material.Id, "Novo", "Novi opis"));

        Assert.Multiple(() =>
        {
            Assert.That(result.IsFailure, Is.True);
            Assert.That(result.Error.Code, Is.EqualTo("materijal.validacija"));
            Assert.That(result.Error.Message, Is.EqualTo("Vreme izmene mora biti zadato."));
        });
        AssertUnchanged((await repository.GetByIdAsync(material.Id)).Value);
    }

    // --- Negativno: provera nastavnog osoblja izvođenja (ST-005) ---

    [Test]
    public async Task HandleAsync_StaffOfMaterialOffering_CanUpdate()
    {
        var (repository, material) = await RepositoryWithAsync();
        var handler = CreateHandler(
            repository,
            staffChecker: new InMemoryOfferingStaffChecker([(TeacherId, material.CourseOfferingId)]));

        var result = await handler.HandleAsync(
            new UpdateMaterialDetailsCommand(TeacherId, material.Id, "Novo", string.Empty));
        var stored = (await repository.GetByIdAsync(material.Id)).Value;

        Assert.Multiple(() =>
        {
            Assert.That(result.IsSuccess, Is.True);
            Assert.That(stored.Name, Is.EqualTo("Novo"));
        });
    }

    [Test]
    public async Task HandleAsync_UserNotStaff_IsDeniedAndMaterialIsUnchanged()
    {
        var (repository, material) = await RepositoryWithAsync();
        var handler = CreateHandler(repository);

        var result = await handler.HandleAsync(
            new UpdateMaterialDetailsCommand(OtherUserId, material.Id, "Novo", "Novi opis"));

        Assert.Multiple(() =>
        {
            Assert.That(result.IsFailure, Is.True);
            Assert.That(result.Error.Code, Is.EqualTo("materijal.pristup_odbijen"));
            Assert.That(result.Error.Message, Is.EqualTo("Samo nastavno osoblje izvođenja može menjati materijal."));
        });
        AssertUnchanged((await repository.GetByIdAsync(material.Id)).Value);
    }

    [Test]
    public async Task HandleAsync_StaffOfAnotherOffering_IsDenied()
    {
        var (repository, material) = await RepositoryWithAsync();
        var handler = CreateHandler(
            repository,
            staffChecker: new InMemoryOfferingStaffChecker([(TeacherId, Guid.NewGuid())]));

        var result = await handler.HandleAsync(
            new UpdateMaterialDetailsCommand(TeacherId, material.Id, "Novo", string.Empty));

        Assert.That(result.Error.Code, Is.EqualTo("materijal.pristup_odbijen"));
        AssertUnchanged((await repository.GetByIdAsync(material.Id)).Value);
    }

    [Test]
    public async Task HandleAsync_EmptyUserId_IsDeniedWithoutAskingStaffChecker()
    {
        var (repository, material) = await RepositoryWithAsync();
        var checker = new Mock<IOfferingStaffChecker>(MockBehavior.Strict);

        var result = await CreateHandler(repository, staffChecker: checker.Object).HandleAsync(
            new UpdateMaterialDetailsCommand(Guid.Empty, material.Id, "Novo", string.Empty));

        Assert.That(result.Error.Code, Is.EqualTo("materijal.pristup_odbijen"));
        checker.VerifyNoOtherCalls();
    }

    [Test]
    public async Task HandleAsync_UserNotStaffWithInvalidName_IsDeniedNotValidationError()
    {
        // Korisnik bez prava dobija odbijanje pristupa, a ne poruku o podacima.
        var (repository, material) = await RepositoryWithAsync();

        var result = await CreateHandler(repository).HandleAsync(
            new UpdateMaterialDetailsCommand(OtherUserId, material.Id, "", string.Empty));

        Assert.That(result.Error.Code, Is.EqualTo("materijal.pristup_odbijen"));
    }

    // --- Granično: greška repozitorijuma se prosleđuje ---

    [Test]
    public async Task HandleAsync_CancelledRequest_ReturnsCancelled()
    {
        var (repository, material) = await RepositoryWithAsync();
        var handler = CreateHandler(repository);

        var result = await handler.HandleAsync(
            new UpdateMaterialDetailsCommand(TeacherId, material.Id, "Novo", string.Empty),
            new CancellationToken(canceled: true));

        Assert.Multiple(() =>
        {
            Assert.That(result.IsFailure, Is.True);
            Assert.That(result.Error.Code, Is.EqualTo("zahtev.otkazan"));
        });
    }

    // Stvarna provera osoblja vraća false za otkazan zahtev, pa handler mora pre nje da prijavi otkazivanje.
    [Test]
    public async Task HandleAsync_CancelledRequestWithRealStaffChecker_ReturnsCancelledAndSavesNothing()
    {
        var (repository, material) = await RepositoryWithAsync();
        var handler = CreateHandler(
            repository, staffChecker: new InMemoryOfferingStaffChecker([(TeacherId, material.CourseOfferingId)]));

        var result = await handler.HandleAsync(
            new UpdateMaterialDetailsCommand(TeacherId, material.Id, "Novo", string.Empty),
            new CancellationToken(canceled: true));

        Assert.That(result.Error.Code, Is.EqualTo("zahtev.otkazan"));
        AssertUnchanged((await repository.GetByIdAsync(material.Id)).Value);
    }

    private sealed class FixedTimeProvider(DateTimeOffset now) : TimeProvider
    {
        public override DateTimeOffset GetUtcNow() => now;
    }
}
