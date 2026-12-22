using Application.Materials;
using ConsoleUi.Materials;
using Domain.Materials;
using Infrastructure.Materials;
using Moq;
using NUnit.Framework;

namespace Tests.ConsoleUi;

/// <summary>
/// ST-010, US-04: konzolni prikaz stabla sa otvaranjem i zatvaranjem fascikli.
/// </summary>
[TestFixture]
public sealed class StaffMaterialStructureFormTests
{
    private static readonly Guid TeacherId = Guid.NewGuid();
    private static readonly Guid OfferingId = Guid.NewGuid();
    private static readonly Guid EmptyOfferingId = Guid.NewGuid();

    // Struktura: Vežbe (materijal „Uputstvo”) → Vežba 1 (prazna), prazna fascikla „Ispit”; u korenu „Plan rada” (nacrt) i „Zadaci” (povučen).
    private static async Task<(bool Success, string Output)> RunFormAsync(
        string userInput, Guid? userId = null, Guid? offeringId = null)
    {
        var plan = new Material(Guid.NewGuid(), OfferingId, "Plan rada", "");
        var tasks = new Material(Guid.NewGuid(), OfferingId, "Zadaci", "");
        tasks.Withdraw();
        var materials = new InMemoryMaterialRepository();
        await materials.AddAsync(plan);
        await materials.AddAsync(tasks);

        var exercises = new MaterialFolder(Guid.NewGuid(), OfferingId, null, "Vežbe", 0);
        var first = new MaterialFolder(Guid.NewGuid(), OfferingId, exercises.Id, "Vežba 1", 0);
        var exam = new MaterialFolder(Guid.NewGuid(), OfferingId, null, "Ispit", 1);
        var folders = new InMemoryMaterialFolderRepository();
        await folders.AddAsync(exercises);
        await folders.AddAsync(first);
        await folders.AddAsync(exam);
        await materials.AddAsync(new Material(Guid.NewGuid(), OfferingId, "Uputstvo", "", exercises.Id));

        var output = new StringWriter();
        var form = new StaffMaterialStructureForm(
            new GetMaterialStructureForStaffHandler(
                materials,
                folders,
                new InMemoryOfferingStaffChecker([(TeacherId, OfferingId), (TeacherId, EmptyOfferingId)])),
            new StringReader(userInput),
            output);

        var result = await form.RunAsync(userId ?? TeacherId, offeringId ?? OfferingId);
        return (result.IsSuccess, output.ToString());
    }

    [Test]
    public async Task RunAsync_FoldersAreClosedAtStart()
    {
        var (success, output) = await RunFormAsync("\n");

        Assert.Multiple(() =>
        {
            Assert.That(success, Is.True);
            Assert.That(output, Does.Contain("  1. [+] Vežbe"));
            Assert.That(output, Does.Contain("  - Plan rada — Nacrt"));
            Assert.That(output, Does.Not.Contain("Vežba 1"));
            Assert.That(output, Does.Contain("  - Zadaci — Povučen"));
        });
    }

    [Test]
    public async Task RunAsync_OpeningFolders_ShowsSubfolder()
    {
        var (_, output) = await RunFormAsync("1\n2\n\n");

        Assert.Multiple(() =>
        {
            Assert.That(output, Does.Contain("  1. [-] Vežbe"));
            Assert.That(output, Does.Contain("      2. [-] Vežba 1"));
            Assert.That(output, Does.Contain("          (prazna fascikla)"));
        });
    }

    // US-05: materijal u fascikli se vidi tek kada se fascikla otvori, uvučen ispod nje.
    [Test]
    public async Task RunAsync_MaterialInFolder_IsShownOnlyWhenFolderIsOpen()
    {
        var (_, output) = await RunFormAsync("1\n\n");

        var secondScreen = output.LastIndexOf("Struktura materijala:", StringComparison.Ordinal);
        Assert.Multiple(() =>
        {
            Assert.That(output[..secondScreen], Does.Not.Contain("Uputstvo"));
            Assert.That(output[secondScreen..], Does.Contain("      - Uputstvo — Nacrt"));
        });
    }

    [Test]
    public async Task RunAsync_SameNumberTwice_ClosesFolder()
    {
        var (_, output) = await RunFormAsync("1\n1\n\n");

        var lastScreen = output[output.LastIndexOf("Struktura materijala:", StringComparison.Ordinal)..];
        Assert.Multiple(() =>
        {
            Assert.That(output, Does.Contain("Vežba 1"));
            Assert.That(lastScreen, Does.Contain("1. [+] Vežbe"));
            Assert.That(lastScreen, Does.Not.Contain("Vežba 1"));
        });
    }

    // Otvaranjem fascikle „Vežbe” broj 2 dobija „Vežba 1”, a „Ispit” prelazi sa 2 na 3.
    [Test]
    public async Task RunAsync_NumbersShiftAfterOpening_OpensFolderWithNewNumber()
    {
        var (_, output) = await RunFormAsync("1\n3\n\n");

        var lastScreen = output[output.LastIndexOf("Struktura materijala:", StringComparison.Ordinal)..];
        Assert.Multiple(() =>
        {
            Assert.That(output, Does.Contain("  2. [+] Ispit"));
            Assert.That(lastScreen, Does.Contain("      2. [+] Vežba 1"));
            Assert.That(lastScreen, Does.Contain("  3. [-] Ispit"));
        });
    }

    [Test]
    public async Task RunAsync_OpenEmptyFolder_ShowsThatItIsEmpty()
    {
        var (_, output) = await RunFormAsync("2\n\n");

        Assert.That(output, Does.Contain("(prazna fascikla)"));
    }

    [TestCase("0")]
    [TestCase("3")]
    [TestCase("abc")]
    public async Task RunAsync_InvalidNumber_AsksAgain(string choice)
    {
        var (success, output) = await RunFormAsync($"{choice}\n\n");

        Assert.Multiple(() =>
        {
            Assert.That(success, Is.True);
            Assert.That(output, Does.Contain("Neispravan izbor."));
            Assert.That(output, Does.Not.Contain("[-]"));
        });
    }

    [Test]
    public async Task RunAsync_EmptyStructure_ShowsEmptyStateAndNotError()
    {
        var (success, output) = await RunFormAsync("", offeringId: EmptyOfferingId);

        Assert.Multiple(() =>
        {
            Assert.That(success, Is.True);
            Assert.That(output, Does.Contain(StaffMaterialStructureForm.EmptyStateMessage));
            Assert.That(output, Does.Not.Contain("nije dostupna"));
        });
    }

    // Greška pri učitavanju ne sme da izgleda kao prazna struktura (US-04, tačka 4).
    [Test]
    public async Task RunAsync_ReadingFoldersFails_ShowsErrorAndNotEmptyState()
    {
        var folders = new Mock<IMaterialFolderRepository>();
        folders
            .Setup(r => r.ListByOfferingAsync(OfferingId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(MaterialResult<IReadOnlyList<MaterialFolder>>.Failure(
                "skladiste.greska", "Fascikle trenutno ne mogu da se učitaju.", []));

        var (result, output) = await RunFormAsync(new InMemoryMaterialRepository(), folders.Object, "1\n\n");

        Assert.Multiple(() =>
        {
            Assert.That(result.Error.Code, Is.EqualTo("skladiste.greska"));
            Assert.That(output.Trim(), Is.EqualTo(
                "Struktura materijala nije dostupna: Fascikle trenutno ne mogu da se učitaju."));
        });
    }

    [Test]
    public async Task RunAsync_FolderWithUnknownParent_ShowsErrorAndNotEmptyState()
    {
        var folders = new InMemoryMaterialFolderRepository();
        await folders.AddAsync(new MaterialFolder(Guid.NewGuid(), OfferingId, Guid.NewGuid(), "Vežba 1", 0));

        var (result, output) = await RunFormAsync(new InMemoryMaterialRepository(), folders, "1\n\n");

        Assert.Multiple(() =>
        {
            Assert.That(result.Error.Code, Is.EqualTo("struktura.neispravna"));
            Assert.That(output.Trim(), Is.EqualTo(
                "Struktura materijala nije dostupna: Struktura fascikli je neispravna."));
        });
    }

    [Test]
    public async Task RunAsync_OnlyMaterials_ShowsEveryStateWithoutAskingForFolder()
    {
        var materials = new InMemoryMaterialRepository();
        var draft = new Material(Guid.NewGuid(), OfferingId, "Plan rada", "");
        var published = new Material(Guid.NewGuid(), OfferingId, "Predavanje 1", "");
        var withdrawn = new Material(Guid.NewGuid(), OfferingId, "Zadaci", "");
        published.Publish();
        withdrawn.Withdraw();
        foreach (var material in new[] { draft, published, withdrawn })
            await materials.AddAsync(material);

        var (_, output) = await RunFormAsync(materials, new InMemoryMaterialFolderRepository(), "");

        Assert.Multiple(() =>
        {
            Assert.That(output, Does.Contain("  - Plan rada — Nacrt"));
            Assert.That(output, Does.Contain("  - Predavanje 1 — Objavljen"));
            Assert.That(output, Does.Contain("  - Zadaci — Povučen"));
            Assert.That(output, Does.Not.Contain("Redni broj"));
        });
    }

    [Test]
    public async Task RunAsync_EndOfInput_EndsWithSuccess()
    {
        var (success, output) = await RunFormAsync("");

        Assert.Multiple(() =>
        {
            Assert.That(success, Is.True);
            Assert.That(output, Does.Contain("Redni broj"));
        });
    }

    private static async Task<(MaterialResult<MaterialFolderNode> Result, string Output)> RunFormAsync(
        IMaterialRepository materials, IMaterialFolderRepository folders, string userInput)
    {
        var output = new StringWriter();
        var form = new StaffMaterialStructureForm(
            new GetMaterialStructureForStaffHandler(
                materials,
                folders,
                new InMemoryOfferingStaffChecker([(TeacherId, OfferingId)])),
            new StringReader(userInput),
            output);

        return (await form.RunAsync(TeacherId, OfferingId), output.ToString());
    }

    [Test]
    public async Task RunAsync_UserNotStaff_ShowsOnlyReason()
    {
        var (success, output) = await RunFormAsync("1\n\n", userId: Guid.NewGuid());

        Assert.Multiple(() =>
        {
            Assert.That(success, Is.False);
            Assert.That(output.Trim(), Is.EqualTo(
                "Struktura materijala nije dostupna: Strukturu materijala vidi samo nastavno osoblje izvođenja."));
        });
    }
}
