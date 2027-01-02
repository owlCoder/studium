using Application.Access;
using Application.Materials;
using Domain.Materials;
using Infrastructure.Access;
using Infrastructure.Materials;
using Moq;
using NUnit.Framework;

namespace Tests.Application;

/// <summary>
/// ST-009, US-10, tačka 1: student vidi samo objavljene materijale izvođenja na koje je upisan (ST-006).
/// </summary>
[TestFixture]
public sealed class ListPublishedMaterialsForStudentHandlerTests
{
    private static readonly Guid OfferingId = Guid.NewGuid();
    private static readonly Guid OtherOfferingId = Guid.NewGuid();
    private static readonly Guid StudentId = Guid.NewGuid();
    private static readonly Guid EndedStudentId = Guid.NewGuid();
    private static readonly Guid OtherOfferingStudentId = Guid.NewGuid();
    private static readonly Guid TeacherId = Guid.NewGuid();

    private InMemoryMaterialRepository _materials = null!;

    [SetUp]
    public void SetUp()
    {
        _materials = new InMemoryMaterialRepository();
    }

    private static InMemoryMembershipReader Memberships() =>
        new(
        [
            new OfferingMembership(StudentId, OfferingId, MembershipKind.Student, true),
            new OfferingMembership(EndedStudentId, OfferingId, MembershipKind.Student, false),
            new OfferingMembership(OtherOfferingStudentId, OtherOfferingId, MembershipKind.Student, true),
            new OfferingMembership(TeacherId, OfferingId, MembershipKind.Teacher, true)
        ]);

    private ListPublishedMaterialsForStudentHandler CreateHandler() => new(_materials, Memberships());

    private Task<MaterialResult<IReadOnlyList<StudentMaterialListItem>>> HandleAsync(
        Guid userId,
        Guid? offeringId = null) =>
        CreateHandler().HandleAsync(new ListPublishedMaterialsForStudentQuery(userId, offeringId ?? OfferingId));

    /// <summary>
    /// Lista za korisnika koji ima pravo: rezultat mora biti uspešan.
    /// </summary>
    private async Task<IReadOnlyList<StudentMaterialListItem>> ListAsync(Guid userId, Guid? offeringId = null)
    {
        var result = await HandleAsync(userId, offeringId);
        Assert.That(result.IsSuccess, Is.True, result.Error.Message);
        return result.Value;
    }

    private const string DeniedMessage = "Listu materijala mogu da vide samo studenti upisani na izvođenje predmeta.";

    private static void AssertFailure(
        MaterialResult<IReadOnlyList<StudentMaterialListItem>> result,
        string code,
        string message)
    {
        Assert.Multiple(() =>
        {
            Assert.That(result.IsFailure, Is.True);
            Assert.That(result.Error.Code, Is.EqualTo(code));
            Assert.That(result.Error.Message, Is.EqualTo(message));
            Assert.That(result.Value, Is.Empty);
        });
    }

    private static void AssertDenied(MaterialResult<IReadOnlyList<StudentMaterialListItem>> result) =>
        AssertFailure(result, "materijal.pristup_odbijen", DeniedMessage);

    private async Task<Material> AddAsync(string name, bool publish, Guid? offeringId = null, string description = "")
    {
        var material = new Material(Guid.NewGuid(), offeringId ?? OfferingId, name, description);
        if (publish)
            material.Publish();
        await _materials.AddAsync(material);
        return material;
    }

    // Pozitivno ponašanje

    [Test]
    public async Task HandleAsync_EnrolledStudent_GetsOnlyPublishedMaterials()
    {
        var published = await AddAsync("Predavanje 1", publish: true);
        await AddAsync("Nacrt predavanja 2", publish: false);

        var result = await ListAsync(StudentId);

        Assert.That(result.Select(m => m.Id), Is.EqualTo(new[] { published.Id }));
    }

    [Test]
    public async Task HandleAsync_ReturnsNameAndDescription()
    {
        var published = await AddAsync("Predavanje 1", publish: true, description: "Uvod u predmet");

        var result = await ListAsync(StudentId);

        Assert.That(result, Has.Count.EqualTo(1));
        Assert.Multiple(() =>
        {
            Assert.That(result[0].Id, Is.EqualTo(published.Id));
            Assert.That(result[0].Name, Is.EqualTo("Predavanje 1"));
            Assert.That(result[0].Description, Is.EqualTo("Uvod u predmet"));
        });
    }

    [Test]
    public async Task HandleAsync_DoesNotReturnMaterialsOfAnotherOffering()
    {
        var own = await AddAsync("Predavanje 1", publish: true);
        await AddAsync("Tuđe predavanje", publish: true, offeringId: OtherOfferingId);

        var result = await ListAsync(StudentId);

        Assert.That(result.Select(m => m.Id), Is.EqualTo(new[] { own.Id }));
    }

    [Test]
    public async Task HandleAsync_ListIsOrderedByName()
    {
        await AddAsync("Vežbe 2", publish: true);
        await AddAsync("predavanje 1", publish: true);
        await AddAsync("Ispitna pitanja", publish: true);

        var result = await ListAsync(StudentId);

        Assert.That(
            result.Select(m => m.Name),
            Is.EqualTo(new[] { "Ispitna pitanja", "predavanje 1", "Vežbe 2" }));
    }

    [Test]
    public async Task HandleAsync_DoesNotChangeMaterials()
    {
        var draft = await AddAsync("Nacrt", publish: false);
        var published = await AddAsync("Objavljen", publish: true);

        await ListAsync(StudentId);

        Assert.Multiple(async () =>
        {
            Assert.That((await _materials.GetByIdAsync(draft.Id)).Value.PublicationState, Is.EqualTo(MaterialPublicationState.Draft));
            Assert.That((await _materials.GetByIdAsync(published.Id)).Value.PublicationState, Is.EqualTo(MaterialPublicationState.Published));
        });
    }

    // Negativno ponašanje

    [Test]
    public async Task HandleAsync_StudentOfAnotherOffering_IsDenied()
    {
        await AddAsync("Predavanje 1", publish: true);

        AssertDenied(await HandleAsync(OtherOfferingStudentId));
    }

    [Test]
    public async Task HandleAsync_StudentWithEndedMembership_IsDenied()
    {
        await AddAsync("Predavanje 1", publish: true);

        AssertDenied(await HandleAsync(EndedStudentId));
    }

    [Test]
    public async Task HandleAsync_UserWithoutAnyMembership_IsDenied()
    {
        AssertDenied(await HandleAsync(Guid.NewGuid()));
    }

    [Test]
    public async Task HandleAsync_TeacherWithoutStudentMembership_IsDenied()
    {
        AssertDenied(await HandleAsync(TeacherId));
    }

    [Test]
    public async Task HandleAsync_EmptyUser_IsDenied()
    {
        AssertDenied(await HandleAsync(Guid.Empty));
    }

    [Test]
    public async Task HandleAsync_DeniedUser_MaterialsAreNotRead()
    {
        var materials = new Mock<IMaterialRepository>(MockBehavior.Strict);
        var handler = new ListPublishedMaterialsForStudentHandler(materials.Object, Memberships());

        var result = await handler.HandleAsync(
            new ListPublishedMaterialsForStudentQuery(OtherOfferingStudentId, OfferingId));

        AssertDenied(result);
        materials.VerifyNoOtherCalls();
    }

    [Test]
    public async Task HandleAsync_CanceledRequest_ReturnsCanceledNotAccessDenied()
    {
        await AddAsync("Predavanje 1", publish: true);
        using var cts = new CancellationTokenSource();
        cts.Cancel();

        var result = await CreateHandler().HandleAsync(
            new ListPublishedMaterialsForStudentQuery(StudentId, OfferingId),
            cts.Token);

        AssertFailure(result, "zahtev.otkazan", "Zahtev je otkazan.");
    }

    [Test]
    public async Task HandleAsync_CanceledRequest_IsReportedBeforeMembershipAndMaterialsAreRead()
    {
        var materials = new Mock<IMaterialRepository>(MockBehavior.Strict);
        var memberships = new Mock<IMembershipReader>(MockBehavior.Strict);
        var handler = new ListPublishedMaterialsForStudentHandler(materials.Object, memberships.Object);
        using var cts = new CancellationTokenSource();
        cts.Cancel();

        var result = await handler.HandleAsync(
            new ListPublishedMaterialsForStudentQuery(OtherOfferingStudentId, OfferingId),
            cts.Token);

        AssertFailure(result, "zahtev.otkazan", "Zahtev je otkazan.");
        materials.VerifyNoOtherCalls();
        memberships.VerifyNoOtherCalls();
    }

    // Granično ponašanje

    [Test]
    public async Task HandleAsync_NoMaterials_ReturnsEmptyList()
    {
        Assert.That(await ListAsync(StudentId), Is.Empty);
    }

    [Test]
    public async Task HandleAsync_OnlyDrafts_ReturnsEmptyList()
    {
        await AddAsync("Nacrt 1", publish: false);
        await AddAsync("Nacrt 2", publish: false);

        Assert.That(await ListAsync(StudentId), Is.Empty);
    }

    [Test]
    public async Task HandleAsync_WithdrawnMaterial_IsNotReturned()
    {
        var kept = await AddAsync("Predavanje 1", publish: true);
        var withdrawn = await AddAsync("Predavanje 2", publish: true);
        withdrawn.Withdraw();
        await _materials.UpdateAsync(withdrawn);

        var result = await ListAsync(StudentId);

        Assert.That(result.Select(m => m.Id), Is.EqualTo(new[] { kept.Id }));
    }

    [Test]
    public async Task HandleAsync_OnlyWithdrawnMaterials_ReturnsEmptyList()
    {
        var withdrawn = await AddAsync("Povučeno predavanje", publish: true);
        withdrawn.Withdraw();
        await _materials.UpdateAsync(withdrawn);

        Assert.That(await ListAsync(StudentId), Is.Empty);
    }

    [Test]
    public async Task HandleAsync_EmptyOffering_IsDenied()
    {
        AssertDenied(await HandleAsync(StudentId, Guid.Empty));
    }

    [Test]
    public async Task HandleAsync_RepositoryReturnsForeignEntries_TheyAreIgnored()
    {
        var own = new Material(Guid.NewGuid(), OfferingId, "Svoj", string.Empty);
        own.Publish();
        var foreign = new Material(Guid.NewGuid(), OtherOfferingId, "Tuđ", string.Empty);
        foreign.Publish();

        var repository = new Mock<IMaterialRepository>();
        repository
            .Setup(r => r.ListByOfferingAsync(OfferingId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(MaterialResult<IReadOnlyList<Material>>.Success(new[] { own, foreign }));
        var handler = new ListPublishedMaterialsForStudentHandler(repository.Object, Memberships());

        var result = await handler.HandleAsync(new ListPublishedMaterialsForStudentQuery(StudentId, OfferingId));

        Assert.That(result.IsSuccess, Is.True);
        Assert.That(result.Value.Select(m => m.Id), Is.EqualTo(new[] { own.Id }));
    }
}
