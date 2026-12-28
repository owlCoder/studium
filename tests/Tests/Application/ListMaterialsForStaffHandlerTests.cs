using Application.Materials;
using Domain.Materials;
using Infrastructure.Materials;
using Moq;
using NUnit.Framework;

namespace Tests.Application;

/// <summary>
/// ST-009, US-08, tačka 3: lista materijala izvođenja sa stanjem objave za nastavnika.
/// Greške se proveravaju kroz <see cref="MaterialResult{TValue}"/> (kod i poruka), bez izuzetaka (ADR-0005).
/// </summary>
[TestFixture]
public sealed class ListMaterialsForStaffHandlerTests
{
    private const string AccessDeniedCode = "materijal.pristup_odbijen";
    private const string AccessDeniedMessage = "Listu materijala sa stanjem objave vidi samo nastavno osoblje izvođenja.";

    private static readonly Guid TeacherId = Guid.NewGuid();
    private static readonly Guid OfferingId = Guid.NewGuid();

    private InMemoryMaterialRepository _materials = null!;

    [SetUp]
    public void SetUp() => _materials = new InMemoryMaterialRepository();

    private ListMaterialsForStaffHandler CreateHandler(IOfferingStaffChecker? checker = null) =>
        new(_materials, checker ?? new InMemoryOfferingStaffChecker([(TeacherId, OfferingId)]));

    private async Task<Material> AddAsync(string name, bool publish = false, Guid? offeringId = null)
    {
        var material = new Material(Guid.NewGuid(), offeringId ?? OfferingId, name, string.Empty);
        if (publish)
            material.Publish();
        await _materials.AddAsync(material);
        return material;
    }

    private static void AssertDenied(MaterialResult<IReadOnlyList<StaffMaterialListItem>> result)
    {
        Assert.Multiple(() =>
        {
            Assert.That(result.IsFailure, Is.True);
            Assert.That(result.Error.Code, Is.EqualTo(AccessDeniedCode));
            Assert.That(result.Error.Message, Is.EqualTo(AccessDeniedMessage));
            Assert.That(result.Value, Is.Empty);
        });
    }

    // --- Pozitivno ponašanje ---

    [Test]
    public async Task HandleAsync_Staff_SeesDraftAndPublishedMaterialsWithState()
    {
        var draft = await AddAsync("Nacrt predavanja");
        var published = await AddAsync("Predavanje 1", publish: true);

        var result = await CreateHandler().HandleAsync(new ListMaterialsForStaffQuery(TeacherId, OfferingId));

        Assert.Multiple(() =>
        {
            Assert.That(result.IsSuccess, Is.True);
            Assert.That(result.Value.Select(m => (m.Id, m.Name, m.PublicationState)), Is.EqualTo(new[]
            {
                (draft.Id, "Nacrt predavanja", MaterialPublicationState.Draft),
                (published.Id, "Predavanje 1", MaterialPublicationState.Published)
            }));
        });
    }

    [Test]
    public async Task HandleAsync_Staff_SeesWithdrawnMaterial()
    {
        var withdrawn = await AddAsync("Stara skripta", publish: true);
        withdrawn.Withdraw();
        await _materials.UpdateAsync(withdrawn);

        var result = await CreateHandler().HandleAsync(new ListMaterialsForStaffQuery(TeacherId, OfferingId));

        Assert.That(result.Value.Select(m => (m.Id, m.Name, m.PublicationState)), Is.EqualTo(new[]
        {
            (withdrawn.Id, "Stara skripta", MaterialPublicationState.Withdrawn)
        }));
    }

    [Test]
    public async Task HandleAsync_OrdersByNameIgnoringCase()
    {
        await AddAsync("vežbe");
        await AddAsync("Animacije");
        await AddAsync("Predavanje");

        var result = await CreateHandler().HandleAsync(new ListMaterialsForStaffQuery(TeacherId, OfferingId));

        Assert.That(result.Value.Select(m => m.Name), Is.EqualTo(new[] { "Animacije", "Predavanje", "vežbe" }));
    }

    [Test]
    public async Task HandleAsync_DoesNotShowMaterialsOfAnotherOffering()
    {
        await AddAsync("Naš materijal");
        await AddAsync("Tuđi materijal", offeringId: Guid.NewGuid());

        var result = await CreateHandler().HandleAsync(new ListMaterialsForStaffQuery(TeacherId, OfferingId));

        Assert.That(result.Value.Select(m => m.Name), Is.EqualTo(new[] { "Naš materijal" }));
    }

    // --- Granično ponašanje ---

    [Test]
    public async Task HandleAsync_OfferingWithoutMaterials_ReturnsEmptyListAsSuccess()
    {
        var result = await CreateHandler().HandleAsync(new ListMaterialsForStaffQuery(TeacherId, OfferingId));

        Assert.Multiple(() =>
        {
            Assert.That(result.IsSuccess, Is.True);
            Assert.That(result.Value, Is.Empty);
        });
    }

    [Test]
    public async Task HandleAsync_AsksStaffCheckerWithRequestingUserAndOffering()
    {
        var checker = new Mock<IOfferingStaffChecker>();
        checker
            .Setup(c => c.IsStaffOnOfferingAsync(TeacherId, OfferingId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(true);

        await CreateHandler(checker.Object).HandleAsync(new ListMaterialsForStaffQuery(TeacherId, OfferingId));

        checker.Verify(
            c => c.IsStaffOnOfferingAsync(TeacherId, OfferingId, It.IsAny<CancellationToken>()),
            Times.Once);
    }

    [Test]
    public async Task HandleAsync_CancelledRequest_ReturnsCancelledWithoutAskingStaffOrReadingMaterials()
    {
        var repository = new Mock<IMaterialRepository>(MockBehavior.Strict);
        var checker = new Mock<IOfferingStaffChecker>(MockBehavior.Strict);
        var handler = new ListMaterialsForStaffHandler(repository.Object, checker.Object);
        using var cancellation = new CancellationTokenSource();
        cancellation.Cancel();

        var result = await handler.HandleAsync(
            new ListMaterialsForStaffQuery(TeacherId, OfferingId),
            cancellation.Token);

        Assert.Multiple(() =>
        {
            Assert.That(result.IsFailure, Is.True);
            Assert.That(result.Error.Code, Is.EqualTo("zahtev.otkazan"));
            Assert.That(result.Error.Message, Is.EqualTo("Zahtev je otkazan."));
            Assert.That(result.Value, Is.Empty);
        });
        repository.VerifyNoOtherCalls();
        checker.VerifyNoOtherCalls();
    }

    // --- Negativno ponašanje ---

    [Test]
    public async Task HandleAsync_UserNotStaff_IsDeniedAndMaterialsAreNotRead()
    {
        var repository = new Mock<IMaterialRepository>(MockBehavior.Strict);
        var handler = new ListMaterialsForStaffHandler(
            repository.Object,
            new InMemoryOfferingStaffChecker([(TeacherId, OfferingId)]));

        var result = await handler.HandleAsync(new ListMaterialsForStaffQuery(Guid.NewGuid(), OfferingId));

        AssertDenied(result);
        repository.VerifyNoOtherCalls();
    }

    [Test]
    public async Task HandleAsync_RepositoryListFails_ReturnsRepositoryErrorWithEmptyList()
    {
        var repository = new Mock<IMaterialRepository>(MockBehavior.Strict);
        repository
            .Setup(r => r.ListByOfferingAsync(OfferingId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(MaterialResult<IReadOnlyList<Material>>.Failure(
                "zahtev.otkazan", "Zahtev je otkazan.", Array.Empty<Material>()));
        var handler = new ListMaterialsForStaffHandler(
            repository.Object,
            new InMemoryOfferingStaffChecker([(TeacherId, OfferingId)]));

        var result = await handler.HandleAsync(new ListMaterialsForStaffQuery(TeacherId, OfferingId));

        Assert.Multiple(() =>
        {
            Assert.That(result.IsFailure, Is.True);
            Assert.That(result.Error.Code, Is.EqualTo("zahtev.otkazan"));
            Assert.That(result.Value, Is.Empty);
        });
    }

    [Test]
    public async Task HandleAsync_StaffOfAnotherOffering_IsDenied()
    {
        await AddAsync("Nacrt predavanja");
        var handler = CreateHandler(new InMemoryOfferingStaffChecker([(TeacherId, Guid.NewGuid())]));

        var result = await handler.HandleAsync(new ListMaterialsForStaffQuery(TeacherId, OfferingId));

        AssertDenied(result);
    }

    [Test]
    public async Task HandleAsync_EmptyUser_IsDeniedWithoutAskingStaffChecker()
    {
        var checker = new Mock<IOfferingStaffChecker>(MockBehavior.Strict);

        var result = await CreateHandler(checker.Object)
            .HandleAsync(new ListMaterialsForStaffQuery(Guid.Empty, OfferingId));

        AssertDenied(result);
        checker.VerifyNoOtherCalls();
    }

    [Test]
    public async Task HandleAsync_EmptyOffering_IsDeniedWithoutAskingStaffChecker()
    {
        var checker = new Mock<IOfferingStaffChecker>(MockBehavior.Strict);

        var result = await CreateHandler(checker.Object)
            .HandleAsync(new ListMaterialsForStaffQuery(TeacherId, Guid.Empty));

        AssertDenied(result);
        checker.VerifyNoOtherCalls();
    }
}
