using Application.Materials;
using ConsoleUi.Materials;
using Domain.Materials;
using Infrastructure.Materials;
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

    // Struktura: Vežbe → Vežba 1 (prazna), prazna fascikla „Ispit”; u korenu „Plan rada” (nacrt) i „Zadaci” (povučen).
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
