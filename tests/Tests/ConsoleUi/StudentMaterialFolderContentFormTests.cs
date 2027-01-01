using Application.Access;
using Application.Materials;
using ConsoleUi.Materials;
using Domain.Materials;
using Infrastructure.Access;
using Infrastructure.Materials;
using Moq;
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
        CancellationToken cancellationToken = default,
        Func<InMemoryMaterialRepository, InMemoryMaterialFolderRepository, Task>? changeBeforeLastChoice = null,
        IMembershipReader? membershipReader = null)
    {
        var exercises = new MaterialFolder(Guid.NewGuid(), OfferingId, MaterialFolder.RootId, "Vežbe", 0);
        var first = new MaterialFolder(Guid.NewGuid(), OfferingId, exercises.Id, "Vežba 1", 0);
        var exam = new MaterialFolder(Guid.NewGuid(), OfferingId, MaterialFolder.RootId, "Ispit", 1);
        var foreign = new MaterialFolder(Guid.NewGuid(), OtherOfferingId, MaterialFolder.RootId, "Tuđa fascikla", 0);
        var store = new InMemoryMaterialStore();
        var folders = new InMemoryMaterialFolderRepository(store);
        foreach (var folder in new[] { exercises, first, exam, foreign })
            await folders.AddAsync(folder);

        var materials = new InMemoryMaterialRepository(store);
        await materials.AddAsync(Published("Plan rada", MaterialFolder.RootId));
        await materials.AddAsync(new Material(Guid.NewGuid(), OfferingId, "Beleške", ""));
        await materials.AddAsync(Published("Zadaci", first.Id));
        await materials.AddAsync(new Material(Guid.NewGuid(), OfferingId, "Rešenja", "", first.Id));
        var withdrawn = Published("Stari ispit", exam.Id);
        withdrawn.Withdraw();
        await materials.AddAsync(withdrawn);

        var memberships = membershipReader ?? new InMemoryMembershipReader(
        [
            new OfferingMembership(StudentId, OfferingId, MembershipKind.Student, true),
            new OfferingMembership(StudentId, EmptyOfferingId, MembershipKind.Student, true),
            new OfferingMembership(InactiveStudentId, OfferingId, MembershipKind.Student, false),
            new OfferingMembership(OtherOfferingStudentId, OtherOfferingId, MembershipKind.Student, true)
        ]);

        var output = new StringWriter();
        var form = new StudentMaterialFolderContentForm(
            new GetMaterialStructureForStudentHandler(materials, folders, memberships),
            new MaterialFolderBrowser(
                changeBeforeLastChoice is null
                    ? new StringReader(userInput)
                    : InputWithChange(userInput, () => changeBeforeLastChoice(materials, folders)),
                output));

        var result = await form.RunAsync(userId ?? StudentId, offeringId ?? OfferingId, cancellationToken);
        return (result, output.ToString());
    }

    // Izmena drugog korisnika nastupa dok student gleda ekran, pre njegovog poslednjeg izbora; zatim je kraj unosa.
    private static TextReader InputWithChange(string userInput, Func<Task> change)
    {
        var choices = new Queue<string>(userInput.Split('\n', StringSplitOptions.RemoveEmptyEntries));
        var input = new Mock<TextReader>();
        input.Setup(r => r.ReadLine()).Returns(() =>
        {
            if (choices.Count == 1)
                change().GetAwaiter().GetResult();
            return choices.Count > 0 ? choices.Dequeue() : string.Empty;
        });
        return input.Object;
    }

    private static async Task WithdrawAsync(InMemoryMaterialRepository materials, string name)
    {
        var all = await materials.ListByOfferingAsync(OfferingId);
        var material = all.Value.Single(m => m.Name == name);
        material.Withdraw();
        await materials.UpdateAsync(material);
    }

    // Uklanja se samo prazna fascikla (US-10), pa se njeni materijali pre toga premeštaju u koren.
    private static async Task RemoveFolderAsync(
        InMemoryMaterialRepository materials, InMemoryMaterialFolderRepository folders, string name)
    {
        var folder = (await folders.ListByOfferingAsync(OfferingId)).Value.Single(f => f.Name == name);
        foreach (var material in (await materials.ListByOfferingAsync(OfferingId)).Value.Where(m => m.FolderId == folder.Id))
            Assert.That((await materials.MoveAsync(material, MaterialFolder.RootId)).IsSuccess, Is.True);
        Assert.That((await folders.RemoveAsync(folder.Id)).IsSuccess, Is.True);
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

    // Struktura se učitava pre svakog prikaza, pa povučen materijal nestaje i pre izlaska.
    [Test]
    public async Task RunAsync_MaterialWithdrawnWhileBrowsing_IsNotShownOnNextScreen()
    {
        var (result, output) = await RunFormAsync("1\n1\np 1\n1\n",
            changeBeforeLastChoice: (materials, _) => WithdrawAsync(materials, "Zadaci"));

        Assert.Multiple(() =>
        {
            Assert.That(result.IsSuccess, Is.True);
            Assert.That(output, Does.Contain("  - Zadaci"));
            Assert.That(LastScreen(output)[..2], Is.EqualTo(new[]
            {
                "Putanja: 0. Koren izvođenja › 1. Vežbe › 2. Vežba 1",
                MaterialFolderBrowser.EmptyFolderMessage
            }));
        });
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

    // Student ispisan tokom pregleda ne vidi sledeći ekran.
    [Test]
    public async Task RunAsync_AccessLostWhileBrowsing_StopsWithReason()
    {
        var memberships = new Mock<IMembershipReader>();
        memberships.SetupSequence(m => m.IsActiveStudentAsync(StudentId, OfferingId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(true)
            .ReturnsAsync(false);

        var (result, output) = await RunFormAsync("1\n\n", membershipReader: memberships.Object);

        Assert.Multiple(() =>
        {
            Assert.That(result.Error.Code, Is.EqualTo("fascikla.pristup_odbijen"));
            Assert.That(output, Does.Contain("Sadržaj fascikle nije dostupan:"));
            Assert.That(output, Does.Not.Contain("› 1. Vežbe"));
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

    // Uklonjena je fascikla koju student upravo bira („2”) ili ona u kojoj se već nalazi („2”, pa neispravan izbor).
    [TestCase("2\n")]
    [TestCase("2\nabc\n")]
    public async Task RunAsync_FolderRemovedWhileBrowsing_ShowsMessageAndRoot(string userInput)
    {
        var (result, output) = await RunFormAsync(userInput,
            changeBeforeLastChoice: (materials, folders) => RemoveFolderAsync(materials, folders, "Ispit"));

        Assert.Multiple(() =>
        {
            Assert.That(result.IsSuccess, Is.True);
            Assert.That(output, Does.Contain(MaterialFolderBrowser.FolderMissingMessage));
            Assert.That(LastScreen(output)[..3], Is.EqualTo(new[]
            {
                "Putanja: 0. Koren izvođenja",
                "  1. Vežbe",
                "  - Plan rada"
            }));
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
