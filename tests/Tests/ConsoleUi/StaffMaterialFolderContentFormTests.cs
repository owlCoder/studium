using Application.Materials;
using ConsoleUi.Materials;
using Domain.Materials;
using Infrastructure.Materials;
using NUnit.Framework;

namespace Tests.ConsoleUi;

/// <summary>
/// ST-010, US-12: sadržaj fascikle sa putanjom iznad njega.
/// </summary>
[TestFixture]
public sealed class StaffMaterialFolderContentFormTests
{
    private static readonly Guid TeacherId = Guid.NewGuid();
    private static readonly Guid OfferingId = Guid.NewGuid();
    private static readonly Guid EmptyOfferingId = Guid.NewGuid();

    // Struktura: Vežbe → Vežba 1 (materijal „Zadaci”), prazna fascikla „Ispit”; u korenu „Plan rada”.
    private static async Task<(MaterialResult<MaterialFolderNode> Result, string Output)> RunFormAsync(
        string userInput,
        Guid? userId = null,
        Guid? offeringId = null,
        CancellationToken cancellationToken = default)
    {
        var exercises = new MaterialFolder(Guid.NewGuid(), OfferingId, MaterialFolder.RootId, "Vežbe", 0);
        var first = new MaterialFolder(Guid.NewGuid(), OfferingId, exercises.Id, "Vežba 1", 0);
        var exam = new MaterialFolder(Guid.NewGuid(), OfferingId, MaterialFolder.RootId, "Ispit", 1);
        var store = new InMemoryMaterialStore();
        var folders = new InMemoryMaterialFolderRepository(store);
        foreach (var folder in new[] { exercises, first, exam })
            await folders.AddAsync(folder);

        var materials = new InMemoryMaterialRepository(store);
        await materials.AddAsync(new Material(Guid.NewGuid(), OfferingId, "Plan rada", ""));
        await materials.AddAsync(new Material(Guid.NewGuid(), OfferingId, "Zadaci", "", first.Id));

        var output = new StringWriter();
        var form = new StaffMaterialFolderContentForm(
            new GetMaterialStructureForStaffHandler(
                materials,
                folders,
                new InMemoryOfferingStaffChecker([(TeacherId, OfferingId), (TeacherId, EmptyOfferingId)])),
            new MaterialFolderBrowser(new StringReader(userInput), output));

        var result = await form.RunAsync(userId ?? TeacherId, offeringId ?? OfferingId, cancellationToken);
        return (result, output.ToString());
    }

    private static string[] LastScreen(string output) =>
        output[output.LastIndexOf("Putanja:", StringComparison.Ordinal)..]
            .Split(Environment.NewLine, StringSplitOptions.RemoveEmptyEntries);

    [TestCase("\n")]
    [TestCase("")]
    public async Task RunAsync_StartsInRootWithPathAboveContent(string userInput)
    {
        var (result, output) = await RunFormAsync(userInput);

        Assert.That(result.IsSuccess, Is.True);
        Assert.That(LastScreen(output)[..4], Is.EqualTo(new[]
        {
            "Putanja: 0. Koren izvođenja",
            "  1. Vežbe",
            "  2. Ispit",
            "  - Plan rada — Nacrt"
        }));
    }

    [Test]
    public async Task RunAsync_OpeningNestedFolder_ShowsWholePathAndOnlyItsContent()
    {
        var (result, output) = await RunFormAsync("1\n1\n");

        Assert.That(result.Value.Name, Is.EqualTo("Vežba 1"));
        Assert.That(LastScreen(output)[..2], Is.EqualTo(new[]
        {
            "Putanja: 0. Koren izvođenja › 1. Vežbe › 2. Vežba 1",
            "  - Zadaci — Nacrt"
        }));
    }

    [Test]
    public async Task RunAsync_OpeningEmptyFolder_ShowsPathAndThatItIsEmpty()
    {
        var (_, output) = await RunFormAsync("2\n");

        Assert.That(LastScreen(output)[..2], Is.EqualTo(new[]
        {
            "Putanja: 0. Koren izvođenja › 1. Ispit",
            MaterialFolderBrowser.EmptyFolderMessage
        }));
    }

    [TestCase("0")]
    [TestCase("3")]
    [TestCase("abc")]
    public async Task RunAsync_InvalidNumber_StaysInSameFolder(string choice)
    {
        var (result, output) = await RunFormAsync($"{choice}\n\n");

        Assert.Multiple(() =>
        {
            Assert.That(result.IsSuccess, Is.True);
            Assert.That(output, Does.Contain("Neispravan izbor."));
            Assert.That(LastScreen(output)[0], Is.EqualTo("Putanja: 0. Koren izvođenja"));
        });
    }

    // Tačka 2: izbor dela putanje vodi u tu fasciklu, i iz fascikle bez podfascikli.
    [TestCase("p 1", "Vežbe", "Putanja: 0. Koren izvođenja › 1. Vežbe", "  1. Vežba 1")]
    [TestCase("P1", "Vežbe", "Putanja: 0. Koren izvođenja › 1. Vežbe", "  1. Vežba 1")]
    [TestCase("p 0", "", "Putanja: 0. Koren izvođenja", "  1. Vežbe")]
    public async Task RunAsync_ChoosingPathPart_OpensThatFolder(
        string choice, string expectedFolder, string expectedPath, string expectedFirstItem)
    {
        var (result, output) = await RunFormAsync($"1\n1\n{choice}\n\n");

        Assert.Multiple(() =>
        {
            Assert.That(result.IsSuccess, Is.True);
            Assert.That(result.Value.Name, Is.EqualTo(expectedFolder));
            Assert.That(LastScreen(output)[..2], Is.EqualTo(new[] { expectedPath, expectedFirstItem }));
        });
    }

    [Test]
    public async Task RunAsync_AfterReturningToRoot_OtherFolderCanBeOpened()
    {
        var (result, output) = await RunFormAsync("1\n1\np 0\n2\n");

        Assert.That(result.Value.Name, Is.EqualTo("Ispit"));
        Assert.That(LastScreen(output)[0], Is.EqualTo("Putanja: 0. Koren izvođenja › 1. Ispit"));
    }

    [TestCase("p 3")]
    [TestCase("p -1")]
    [TestCase("p")]
    [TestCase("p abc")]
    [TestCase("1")]
    public async Task RunAsync_InvalidPathPart_StaysInSameFolder(string choice)
    {
        var (result, output) = await RunFormAsync($"1\n1\n{choice}\n\n");

        Assert.Multiple(() =>
        {
            Assert.That(result.Value.Name, Is.EqualTo("Vežba 1"));
            Assert.That(output, Does.Contain("Neispravan izbor."));
            Assert.That(LastScreen(output)[0],
                Is.EqualTo("Putanja: 0. Koren izvođenja › 1. Vežbe › 2. Vežba 1"));
        });
    }

    [Test]
    public async Task RunAsync_InRoot_DoesNotOfferReturn()
    {
        var (_, output) = await RunFormAsync("\n");

        Assert.That(output, Does.Not.Contain("Povratak:"));
    }

    // Prazno izvođenje nije greška.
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

    [Test]
    public async Task RunAsync_UserNotStaff_ShowsOnlyReason()
    {
        var (result, output) = await RunFormAsync("1\n", userId: Guid.NewGuid());

        Assert.Multiple(() =>
        {
            Assert.That(result.Error.Code, Is.EqualTo("fascikla.pristup_odbijen"));
            Assert.That(output.Trim(), Is.EqualTo(
                "Sadržaj fascikle nije dostupan: Strukturu materijala vidi samo nastavno osoblje izvođenja."));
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
}
