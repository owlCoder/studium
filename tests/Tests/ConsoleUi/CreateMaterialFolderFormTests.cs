using Application.Materials;
using ConsoleUi.Materials;
using Domain.Materials;
using Infrastructure.Materials;
using NUnit.Framework;

namespace Tests.ConsoleUi;

/// <summary>
/// ST-010, US-01 i US-02: konzolna forma za unos naziva nove fascikle ili podfascikle.
/// </summary>
[TestFixture]
public sealed class CreateMaterialFolderFormTests
{
    private const string Prompt = "Naziv (obavezno): ";
    private const string NameTakenMessage = "Fascikla sa tim nazivom već postoji na ovom nivou.";

    private static readonly Guid TeacherId = Guid.NewGuid();
    private static readonly Guid OfferingId = Guid.NewGuid();

    private InMemoryMaterialFolderRepository _repository = null!;

    [SetUp]
    public void SetUp() => _repository = new InMemoryMaterialFolderRepository();

    private async Task<(MaterialResult<MaterialFolder> Result, string Output)> RunFormAsync(
        string userInput,
        Guid? userId = null,
        CancellationToken cancellationToken = default)
    {
        var output = new StringWriter();
        var result = await CreateForm(userInput, output)
            .RunAsync(userId ?? TeacherId, OfferingId, cancellationToken);
        return (result, output.ToString());
    }

    private async Task<(MaterialResult<MaterialFolder> Result, string Output)> RunFormInFolderAsync(
        string userInput, MaterialFolderNode parent)
    {
        var output = new StringWriter();
        var result = await CreateForm(userInput, output).RunInFolderAsync(TeacherId, OfferingId, parent);
        return (result, output.ToString());
    }

    private CreateMaterialFolderForm CreateForm(string userInput, TextWriter output) =>
        new(
            new CreateMaterialFolderHandler(
                _repository,
                new InMemoryOfferingStaffChecker([(TeacherId, OfferingId)])),
            new StringReader(userInput),
            output);

    private async Task<string[]> SavedNamesAsync() =>
        (await _repository.ListByParentAsync(OfferingId, MaterialFolder.RootId)).Value
            .OrderBy(f => f.SortOrder)
            .Select(f => f.Name)
            .ToArray();

    private Task AddExistingAsync(string name) =>
        _repository.AddAsync(new MaterialFolder(Guid.NewGuid(), OfferingId, MaterialFolder.RootId, name, 0));

    private static int PromptCount(string output) => output.Split(Prompt).Length - 1;

    [Test]
    public async Task RunAsync_SavesTrimmedNameAndShowsConfirmation()
    {
        var (result, output) = await RunFormAsync("  Vežbe \n");

        Assert.That(result.IsSuccess, Is.True);
        Assert.That(await SavedNamesAsync(), Is.EqualTo(new[] { "Vežbe" }));
        Assert.Multiple(() =>
        {
            Assert.That(result.Value.ParentFolderId, Is.EqualTo(MaterialFolder.RootId));
            Assert.That(output, Does.Contain("Fascikla je sačuvana."));
            Assert.That(output, Does.Contain("Naziv: Vežbe"));
            Assert.That(output, Does.Contain("Mesto: 1"));
            Assert.That(PromptCount(output), Is.EqualTo(1));
        });
    }

    [Test]
    public async Task RunAsync_AcceptsSingleCharacterName()
    {
        var (result, _) = await RunFormAsync("A\n");

        Assert.That(result.IsSuccess, Is.True);
        Assert.That(result.Value.Name, Is.EqualTo("A"));
    }

    [TestCase("\n")]
    [TestCase("   \n")]
    public async Task RunAsync_AsksAgainForBlankNameThenSaves(string blankName)
    {
        var (result, output) = await RunFormAsync($"{blankName}Vežbe\n");

        Assert.Multiple(() =>
        {
            Assert.That(result.IsSuccess, Is.True);
            Assert.That(output, Does.Contain("Naziv fascikle je obavezan."));
            Assert.That(PromptCount(output), Is.EqualTo(2));
        });
    }

    [Test]
    public async Task RunAsync_AsksAgainForTakenNameThenSavesAtTheEnd()
    {
        await AddExistingAsync("Predavanja");

        var (result, output) = await RunFormAsync("predavanja\nVežbe\n");

        Assert.That(result.IsSuccess, Is.True);
        Assert.That(await SavedNamesAsync(), Is.EqualTo(new[] { "Predavanja", "Vežbe" }));
        Assert.Multiple(() =>
        {
            Assert.That(output, Does.Contain(NameTakenMessage));
            Assert.That(output, Does.Contain("Mesto: 2"));
            Assert.That(PromptCount(output), Is.EqualTo(2));
        });
    }

    [Test]
    public async Task RunAsync_SavesNothingWhenInputEndsAfterTakenName()
    {
        await AddExistingAsync("Predavanja");

        var (result, output) = await RunFormAsync("Predavanja\n");

        Assert.That(result.Error.Code, Is.EqualTo("unos.prekinut"));
        Assert.That(output, Does.Contain(NameTakenMessage));
        Assert.That(await SavedNamesAsync(), Is.EqualTo(new[] { "Predavanja" }));
    }

    [TestCase("")]
    [TestCase("   \n")]
    public async Task RunAsync_SavesNothingWhenInputEndsWithoutName(string userInput)
    {
        var (result, output) = await RunFormAsync(userInput);

        Assert.That(result.Error.Code, Is.EqualTo("unos.prekinut"));
        Assert.That(output, Does.Contain("Unos je prekinut. Fascikla nije kreirana."));
        Assert.That(await SavedNamesAsync(), Is.Empty);
    }

    [Test]
    public async Task RunInFolderAsync_TakenNameInFolder_AsksAgainThenSavesAtTheEndOfThatFolder()
    {
        var parent = new MaterialFolder(Guid.NewGuid(), OfferingId, MaterialFolder.RootId, "Vežbe", 0);
        await _repository.AddAsync(parent);
        await _repository.AddAsync(new MaterialFolder(Guid.NewGuid(), OfferingId, parent.Id, "Vežba 1", 0));

        var (result, output) = await RunFormInFolderAsync(
            "vežba 1\nVežba 2\n", new MaterialFolderNode(parent.Id, parent.Name, [], []));

        Assert.That(result.IsSuccess, Is.True);
        Assert.That(await SavedNamesAsync(), Is.EqualTo(new[] { "Vežbe" }));
        Assert.Multiple(() =>
        {
            Assert.That(result.Value.ParentFolderId, Is.EqualTo(parent.Id));
            Assert.That(output, Does.Contain("Nova podfascikla (u fascikli „Vežbe”)"));
            Assert.That(output, Does.Not.Contain("u korenu izvođenja"));
            Assert.That(output, Does.Contain(NameTakenMessage));
            Assert.That(output, Does.Contain("Mesto: 2"));
        });
    }

    [Test]
    public async Task RunInFolderAsync_ParentNoLongerExists_ShowsReasonWithoutAskingAgain()
    {
        var (result, output) = await RunFormInFolderAsync(
            "Vežba 1\nVežba 2\n", new MaterialFolderNode(Guid.NewGuid(), "Vežbe", [], []));

        Assert.That((await _repository.ListByOfferingAsync(OfferingId)).Value, Is.Empty);
        Assert.Multiple(() =>
        {
            Assert.That(result.Error.Code, Is.EqualTo("fascikla.nije_pronadjena"));
            Assert.That(output, Does.Contain("Fascikla nije kreirana: Nadređena fascikla ne postoji."));
            Assert.That(PromptCount(output), Is.EqualTo(1));
        });
    }

    // Drugi red ulaza bi bio pročitan da forma pogrešno ponovi pitanje.
    [Test]
    public async Task RunAsync_ShowsDenialForUserWhoIsNotStaffWithoutAskingAgain()
    {
        var (result, output) = await RunFormAsync("Vežbe\nIspiti\n", userId: Guid.NewGuid());

        Assert.That(await SavedNamesAsync(), Is.Empty);
        Assert.Multiple(() =>
        {
            Assert.That(result.Error.Code, Is.EqualTo("fascikla.pristup_odbijen"));
            Assert.That(output, Does.Contain(
                "Fascikla nije kreirana: Samo nastavno osoblje izvođenja može kreirati fasciklu."));
            Assert.That(output, Does.Not.Contain("sačuvana"));
            Assert.That(PromptCount(output), Is.EqualTo(1));
        });
    }

    [Test]
    public async Task RunAsync_CancelledRequestSavesNothingWithoutAskingAgain()
    {
        var (result, output) = await RunFormAsync(
            "Vežbe\nIspiti\n", cancellationToken: new CancellationToken(canceled: true));

        Assert.That(result.Error.Code, Is.EqualTo("zahtev.otkazan"));
        Assert.That(PromptCount(output), Is.EqualTo(1));
        Assert.That(await SavedNamesAsync(), Is.Empty);
    }
}
