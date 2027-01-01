using Application.Materials;
using ConsoleUi.Materials;
using Domain.Materials;
using Infrastructure.Materials;
using Moq;
using NUnit.Framework;

namespace Tests.ConsoleUi;

/// <summary>
/// ST-009: konzolna forma za unos naziva i opisa novog materijala.
/// ST-010, US-05: izbor fascikle u istoj formi.
/// </summary>
[TestFixture]
public sealed class CreateMaterialFormTests
{
    private static readonly Guid TeacherId = Guid.NewGuid();
    private static readonly Guid OfferingId = Guid.NewGuid();

    private InMemoryMaterialRepository _repository = null!;
    private IMaterialFolderRepository _folders = null!;

    [SetUp]
    public void SetUp()
    {
        var store = new InMemoryMaterialStore();
        _repository = new InMemoryMaterialRepository(store);
        _folders = new InMemoryMaterialFolderRepository(store);
    }

    private async Task<(MaterialResult<Guid> Result, string Output)> RunFormAsync(string userInput, Guid? userId = null)
    {
        var output = new StringWriter();
        var staff = new InMemoryOfferingStaffChecker([(TeacherId, OfferingId)]);
        var form = new CreateMaterialForm(
            new GetMaterialStructureForStaffHandler(_repository, _folders, staff),
            new CreateMaterialHandler(_repository, _folders, staff),
            new StringReader(userInput),
            output);

        var result = await form.RunAsync(userId ?? TeacherId, OfferingId);
        return (result, output.ToString());
    }

    [Test]
    public async Task RunAsync_SavesNameAndDescriptionAsDraft()
    {
        var (result, output) = await RunFormAsync(" Predavanje 1 \n Uvod u predmet \n");

        Assert.That(result.IsSuccess, Is.True);
        var saved = (await _repository.GetByIdAsync(result.Value)).Value;
        Assert.Multiple(() =>
        {
            Assert.That(saved.Name, Is.EqualTo("Predavanje 1"));
            Assert.That(saved.Description, Is.EqualTo("Uvod u predmet"));
            Assert.That(saved.CourseOfferingId, Is.EqualTo(OfferingId));
            Assert.That(saved.PublicationState, Is.EqualTo(MaterialPublicationState.Draft));
            Assert.That(output, Does.Contain("Materijal je sačuvan kao nacrt."));
            Assert.That(output, Does.Contain("Naziv: Predavanje 1"));
        });
    }

    [Test]
    public async Task RunAsync_AllowsEmptyDescription()
    {
        var (result, output) = await RunFormAsync("Predavanje 1\n\n");

        var saved = (await _repository.GetByIdAsync(result.Value)).Value;
        Assert.Multiple(() =>
        {
            Assert.That(saved.Description, Is.Empty);
            Assert.That(output, Does.Contain("Opis: (bez opisa)"));
        });
    }

    [Test]
    public async Task RunAsync_AllowsDescriptionInputToEnd()
    {
        var (result, _) = await RunFormAsync("Predavanje 1\n");

        Assert.That(result.IsSuccess, Is.True);
        Assert.That((await _repository.GetByIdAsync(result.Value)).Value.Description, Is.Empty);
    }

    [TestCase("\n")]
    [TestCase("   \n")]
    public async Task RunAsync_AsksAgainForBlankNameThenSaves(string blankName)
    {
        var (result, output) = await RunFormAsync($"{blankName}Predavanje 1\nOpis\n");

        Assert.That(result.IsSuccess, Is.True);
        Assert.Multiple(() =>
        {
            Assert.That(output, Does.Contain("Naziv materijala je obavezan."));
            Assert.That(CountOccurrences(output, "Naziv (obavezno): "), Is.EqualTo(2));
        });
    }

    [Test]
    public async Task RunAsync_SavesNothingWhenInputEndsWithoutName()
    {
        var (result, output) = await RunFormAsync("   \n");

        Assert.Multiple(() =>
        {
            Assert.That(result.Error.Code, Is.EqualTo("unos.prekinut"));
            Assert.That(output, Does.Contain("Materijal nije kreiran."));
        });
    }

    [Test]
    public async Task RunAsync_SavesNothingWhenInputIsEmpty()
    {
        var (result, output) = await RunFormAsync("");

        Assert.Multiple(() =>
        {
            Assert.That(result.Error.Code, Is.EqualTo("unos.prekinut"));
            Assert.That(output, Does.Contain("Unos je prekinut."));
        });
    }

    [Test]
    public async Task RunAsync_ShowsDenialForUserWhoIsNotStaff()
    {
        var (result, output) = await RunFormAsync("Predavanje 1\nOpis\n", userId: Guid.NewGuid());

        Assert.Multiple(() =>
        {
            Assert.That(result.Error.Code, Is.EqualTo("materijal.pristup_odbijen"));
            Assert.That(output, Does.Contain("Materijal nije kreiran:"));
            Assert.That(output, Does.Not.Contain("sačuvan"));
        });
    }

    [Test]
    public async Task RunAsync_AcceptsSingleCharacterName()
    {
        var (result, _) = await RunFormAsync("A\n\n");

        Assert.That((await _repository.GetByIdAsync(result.Value)).Value.Name, Is.EqualTo("A"));
    }

    // --- Izbor fascikle (ST-010, US-05) ---

    private const string FolderPrompt = "Redni broj fascikle (Enter = koren izvođenja): ";

    // Lista: 0. Koren izvođenja, 1. Vežbe, 2. Vežba 1 (u Vežbama).
    private async Task<(MaterialFolder Exercises, MaterialFolder First)> AddFoldersAsync()
    {
        var exercises = new MaterialFolder(Guid.NewGuid(), OfferingId, MaterialFolder.RootId, "Vežbe", 0);
        var first = new MaterialFolder(Guid.NewGuid(), OfferingId, exercises.Id, "Vežba 1", 0);
        await _folders.AddAsync(exercises);
        await _folders.AddAsync(first);
        return (exercises, first);
    }

    private async Task<Guid> SavedFolderAsync(MaterialResult<Guid> result) =>
        (await _repository.GetByIdAsync(result.Value)).Value.FolderId;

    [Test]
    public async Task RunAsync_NoFolders_SavesInRootWithoutAskingForFolder()
    {
        var (result, output) = await RunFormAsync("Zadaci\n\n");

        Assert.That(result.IsSuccess, Is.True);
        Assert.That(await SavedFolderAsync(result), Is.EqualTo(MaterialFolder.RootId));
        Assert.That(output, Does.Not.Contain(FolderPrompt));
        Assert.That(output, Does.Contain("  Fascikla: Koren izvođenja"));
    }

    [Test]
    public async Task RunAsync_ListsRootAndFoldersOfThisOfferingOnly()
    {
        await AddFoldersAsync();
        await _folders.AddAsync(new MaterialFolder(Guid.NewGuid(), Guid.NewGuid(), MaterialFolder.RootId, "Tuđa fascikla", 0));

        var (_, output) = await RunFormAsync("Zadaci\n\n\n");

        Assert.Multiple(() =>
        {
            Assert.That(output, Does.Contain("  0. Koren izvođenja"));
            Assert.That(output, Does.Contain("  1. Vežbe"));
            Assert.That(output, Does.Contain("  2.     Vežba 1"));
            Assert.That(output, Does.Not.Contain("Tuđa fascikla"));
        });
    }

    [TestCase("1", "Vežbe")]
    [TestCase(" 2 ", "Vežba 1")]
    public async Task RunAsync_ChosenFolder_SavesMaterialInIt(string choice, string expectedFolder)
    {
        var (exercises, first) = await AddFoldersAsync();

        var (result, output) = await RunFormAsync($"Zadaci\n\n{choice}\n");

        Assert.That(result.IsSuccess, Is.True);
        Assert.That(await SavedFolderAsync(result), Is.EqualTo(expectedFolder == "Vežbe" ? exercises.Id : first.Id));
        Assert.That(output, Does.Contain($"  Fascikla: {expectedFolder}"));
    }

    [TestCase("\n")]
    [TestCase("0\n")]
    [TestCase("")]
    public async Task RunAsync_EmptyChoiceZeroOrEndOfInput_SavesInRoot(string choice)
    {
        await AddFoldersAsync();

        var (result, _) = await RunFormAsync($"Zadaci\n\n{choice}");

        Assert.That(result.IsSuccess, Is.True);
        Assert.That(await SavedFolderAsync(result), Is.EqualTo(MaterialFolder.RootId));
    }

    [TestCase("-1")]
    [TestCase("3")]
    [TestCase("abc")]
    public async Task RunAsync_InvalidChoice_AsksAgainThenSaves(string invalid)
    {
        var (exercises, _) = await AddFoldersAsync();

        var (result, output) = await RunFormAsync($"Zadaci\n\n{invalid}\n1\n");

        Assert.That(await SavedFolderAsync(result), Is.EqualTo(exercises.Id));
        Assert.That(output, Does.Contain("Neispravan izbor."));
        Assert.That(CountOccurrences(output, FolderPrompt), Is.EqualTo(2));
    }

    // Korisnik bez prava ne sme da vidi nazive fascikli.
    [Test]
    public async Task RunAsync_UserNotStaff_DoesNotSeeFolders()
    {
        await AddFoldersAsync();

        var (result, output) = await RunFormAsync("Zadaci\n\n1\n", userId: Guid.NewGuid());

        Assert.That(result.Error.Code, Is.EqualTo("materijal.pristup_odbijen"));
        Assert.That(output, Does.Contain(
            "Materijal nije kreiran: Samo nastavno osoblje izvođenja može kreirati materijal."));
        Assert.That(output, Does.Not.Contain("Vežbe"));
        Assert.That(output, Does.Not.Contain(FolderPrompt));
        Assert.That((await _repository.ListByOfferingAsync(OfferingId)).Value, Is.Empty);
    }

    [Test]
    public async Task RunAsync_StructureCannotBeRead_SavesNothing()
    {
        // Skladište odbija nepostojeću nadređenu fasciklu, pa neispravne podatke daje mock.
        var folders = new Mock<IMaterialFolderRepository>();
        folders
            .Setup(r => r.ListByOfferingAsync(OfferingId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(MaterialResult<IReadOnlyList<MaterialFolder>>.Success(
                [new MaterialFolder(Guid.NewGuid(), OfferingId, Guid.NewGuid(), "Bez nadređene", 0)]));
        _folders = folders.Object;

        var (result, output) = await RunFormAsync("Zadaci\n\n\n");

        Assert.That(result.Error.Code, Is.EqualTo("struktura.neispravna"));
        Assert.That(output, Does.Contain("Materijal nije kreiran: Struktura fascikli je neispravna."));
        Assert.That((await _repository.ListByOfferingAsync(OfferingId)).Value, Is.Empty);
    }

    // Constructor_RejectsMissingDependencies je obrisan zajedno sa ThrowIfNull čuvarima (ADR-0005).
    // Provere ispisa su ostale iste: korisnik vidi iste poruke kao ranije.

    private static int CountOccurrences(string text, string value)
    {
        var count = 0;
        var index = 0;
        while ((index = text.IndexOf(value, index, StringComparison.Ordinal)) >= 0)
        {
            count++;
            index += value.Length;
        }
        return count;
    }
}
