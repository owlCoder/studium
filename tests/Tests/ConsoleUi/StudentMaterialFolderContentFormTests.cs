using Application.Materials;
using ConsoleUi.Materials;
using Domain.Materials;
using Infrastructure.Access;
using Infrastructure.Materials;
using NUnit.Framework;

namespace Tests.ConsoleUi;

/// <summary>
/// ST-010, US-12, tačka 3: putanja studenta prikazuje samo njemu dostupne nivoe.
/// </summary>
[TestFixture]
public sealed class StudentMaterialFolderContentFormTests
{
    private static readonly Guid StudentId = Guid.NewGuid();
    private static readonly Guid InactiveStudentId = Guid.NewGuid();
    private static readonly Guid OtherOfferingStudentId = Guid.NewGuid();
    private static readonly Guid OfferingId = Guid.NewGuid();
    private static readonly Guid OtherOfferingId = Guid.NewGuid();
    private static readonly Guid EmptyOfferingId = Guid.NewGuid();

    // Struktura: Vežbe → Vežba 1 (objavljen „Zadaci”, nacrt „Rešenja”), „Ispit” (samo povučen „Stari ispit”);
    // u korenu objavljen „Plan rada” i nacrt „Beleške”. Drugo izvođenje ima fasciklu „Tuđa fascikla”.
    private static async Task<(MaterialResult<MaterialFolderNode> Result, string Output)> RunFormAsync(
        string userInput,
        Guid? userId = null,
        Guid? offeringId = null,
        CancellationToken cancellationToken = default)
    {
        var exercises = new MaterialFolder(Guid.NewGuid(), OfferingId, MaterialFolder.RootId, "Vežbe", 0);
        var first = new MaterialFolder(Guid.NewGuid(), OfferingId, exercises.Id, "Vežba 1", 0);
        var exam = new MaterialFolder(Guid.NewGuid(), OfferingId, MaterialFolder.RootId, "Ispit", 1);
        var foreign = new MaterialFolder(Guid.NewGuid(), OtherOfferingId, MaterialFolder.RootId, "Tuđa fascikla", 0);
        var folders = new InMemoryMaterialFolderRepository();
        foreach (var folder in new[] { exercises, first, exam, foreign })
            await folders.AddAsync(folder);

        var materials = new InMemoryMaterialRepository();
        await materials.AddAsync(Published("Plan rada", MaterialFolder.RootId));
        await materials.AddAsync(new Material(Guid.NewGuid(), OfferingId, "Beleške", ""));
        await materials.AddAsync(Published("Zadaci", first.Id));
        await materials.AddAsync(new Material(Guid.NewGuid(), OfferingId, "Rešenja", "", first.Id));
        var withdrawn = Published("Stari ispit", exam.Id);
        withdrawn.Withdraw();
        await materials.AddAsync(withdrawn);

        var memberships = new InMemoryMembershipReader(
        [
            new OfferingMembership(StudentId, OfferingId, MembershipKind.Student, true),
            new OfferingMembership(StudentId, EmptyOfferingId, MembershipKind.Student, true),
            new OfferingMembership(InactiveStudentId, OfferingId, MembershipKind.Student, false),
            new OfferingMembership(OtherOfferingStudentId, OtherOfferingId, MembershipKind.Student, true)
        ]);

        var output = new StringWriter();
        var form = new StudentMaterialFolderContentForm(
            new GetMaterialStructureForStudentHandler(materials, folders, memberships),
            new MaterialFolderBrowser(new StringReader(userInput), output),
            output);

        var result = await form.RunAsync(userId ?? StudentId, offeringId ?? OfferingId, cancellationToken);
        return (result, output.ToString());
    }

    private static Material Published(string name, Guid folderId)
    {
        var material = new Material(Guid.NewGuid(), OfferingId, name, "", folderId);
        material.Publish();
        return material;
    }

    private static string[] LastScreen(string output) =>
        output[output.LastIndexOf("Putanja:", StringComparison.Ordinal)..]
            .Split(Environment.NewLine, StringSplitOptions.RemoveEmptyEntries);

    // Pozitivno ponašanje

    [Test]
    public async Task RunAsync_StartsInRoot_WithoutHiddenMaterialsAndPublicationState()
    {
        var (result, output) = await RunFormAsync("\n");

        Assert.Multiple(() =>
        {
            Assert.That(result.IsSuccess, Is.True);
            Assert.That(LastScreen(output)[..4], Is.EqualTo(new[]
            {
                "Putanja: 0. Koren izvođenja",
                "  1. Vežbe",
                "  2. Ispit",
                "  - Plan rada"
            }));
            Assert.That(output, Does.Not.Contain("Beleške"));
        });
    }

    [Test]
    public async Task RunAsync_OpeningNestedFolder_ShowsWholePathAndOnlyPublishedMaterials()
    {
        var (result, output) = await RunFormAsync("1\n1\n");

        Assert.Multiple(() =>
        {
            Assert.That(result.Value.Name, Is.EqualTo("Vežba 1"));
            Assert.That(LastScreen(output)[..2], Is.EqualTo(new[]
            {
                "Putanja: 0. Koren izvođenja › 1. Vežbe › 2. Vežba 1",
                "  - Zadaci"
            }));
            Assert.That(output, Does.Not.Contain("Rešenja"));
        });
    }

    [TestCase("p 1", "Putanja: 0. Koren izvođenja › 1. Vežbe")]
    [TestCase("p 0", "Putanja: 0. Koren izvođenja")]
    public async Task RunAsync_ChoosingPathPart_OpensThatFolder(string choice, string expectedPath)
    {
        var (result, output) = await RunFormAsync($"1\n1\n{choice}\n\n");

        Assert.That(result.IsSuccess, Is.True);
        Assert.That(LastScreen(output)[0], Is.EqualTo(expectedPath));
    }

    // Negativno ponašanje

    private static IEnumerable<Guid> UsersWithoutAccess() =>
        [InactiveStudentId, OtherOfferingStudentId, Guid.NewGuid()];

    // Bez prava se ne otkriva nijedan nivo putanje.
    [TestCaseSource(nameof(UsersWithoutAccess))]
    public async Task RunAsync_UserIsNotActiveStudent_ShowsOnlyReason(Guid userId)
    {
        var (result, output) = await RunFormAsync("1\n", userId);

        Assert.Multiple(() =>
        {
            Assert.That(result.Error.Code, Is.EqualTo("fascikla.pristup_odbijen"));
            Assert.That(output.Trim(), Is.EqualTo(
                "Sadržaj fascikle nije dostupan: Strukturu materijala vide samo studenti upisani na izvođenje predmeta."));
        });
    }

    [Test]
    public async Task RunAsync_FolderOfOtherOffering_IsNotShownAndCannotBeOpened()
    {
        var (_, output) = await RunFormAsync("3\n\n");

        Assert.Multiple(() =>
        {
            Assert.That(output, Does.Contain("Neispravan izbor."));
            Assert.That(output, Does.Not.Contain("Tuđa fascikla"));
        });
    }

    [Test]
    public async Task RunAsync_CancelledRequest_ReturnsCancelledWithoutPath()
    {
        var (result, output) = await RunFormAsync("1\n", cancellationToken: new CancellationToken(canceled: true));

        Assert.Multiple(() =>
        {
            Assert.That(result.Error.Code, Is.EqualTo("zahtev.otkazan"));
            Assert.That(output, Does.Not.Contain("Putanja:"));
        });
    }

    // Granični slučajevi

    // Fascikla samo sa skrivenim materijalima izgleda kao prazna, isto kao u stablu za studenta.
    [Test]
    public async Task RunAsync_FolderWithOnlyHiddenMaterials_LooksEmpty()
    {
        var (_, output) = await RunFormAsync("2\n");

        Assert.Multiple(() =>
        {
            Assert.That(LastScreen(output)[..2], Is.EqualTo(new[]
            {
                "Putanja: 0. Koren izvođenja › 1. Ispit",
                MaterialFolderBrowser.EmptyFolderMessage
            }));
            Assert.That(output, Does.Not.Contain("Stari ispit"));
        });
    }

    [Test]
    public async Task RunAsync_EmptyOffering_ShowsRootPathAndEmptyContent()
    {
        var (result, output) = await RunFormAsync("", offeringId: EmptyOfferingId);

        Assert.That(result.IsSuccess, Is.True);
        Assert.That(LastScreen(output), Is.EqualTo(new[]
        {
            "Putanja: 0. Koren izvođenja",
            MaterialFolderBrowser.EmptyFolderMessage
        }));
    }
}
