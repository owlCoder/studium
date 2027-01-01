using Application.Materials;
using ConsoleUi.Materials;
using Domain.Materials;
using Infrastructure.Materials;
using NUnit.Framework;

namespace Tests.ConsoleUi;

/// <summary>
/// ST-010, preimenovanje foldera: konzolna forma za unos novog naziva fascikle.
/// </summary>
[TestFixture]
public sealed class RenameMaterialFolderFormTests
{
    private const string Prompt = "Novi naziv (Enter = odustani): ";
    private const string NameTakenMessage = "Fascikla sa tim nazivom već postoji na ovom nivou.";

    private static readonly Guid TeacherId = Guid.NewGuid();
    private static readonly Guid OfferingId = Guid.NewGuid();

    private InMemoryMaterialFolderRepository _repository = null!;
    private MaterialFolder _folder = null!;

    [SetUp]
    public async Task SetUp()
    {
        _repository = new InMemoryMaterialFolderRepository();
        _folder = new MaterialFolder(Guid.NewGuid(), OfferingId, MaterialFolder.RootId, "Vežbe", 1);
        await _repository.AddAsync(new MaterialFolder(Guid.NewGuid(), OfferingId, MaterialFolder.RootId, "Predavanja", 0));
        await _repository.AddAsync(_folder);
    }

    private async Task<(MaterialResult<MaterialFolder> Result, string Output)> RunFormAsync(
        string userInput,
        Guid? userId = null,
        CancellationToken cancellationToken = default)
    {
        var output = new StringWriter();
        var form = new RenameMaterialFolderForm(
            new RenameMaterialFolderHandler(
                _repository,
                new InMemoryOfferingStaffChecker([(TeacherId, OfferingId)])),
            new StringReader(userInput),
            output);

        var result = await form.RunAsync(userId ?? TeacherId, _folder.Id, cancellationToken);
        return (result, output.ToString());
    }

    private async Task<string> SavedNameAsync() => (await _repository.GetByIdAsync(_folder.Id)).Value.Name;

    private static int PromptCount(string output) => output.Split(Prompt).Length - 1;

    [Test]
    public async Task RunAsync_RenamesTrimmedNameAndShowsConfirmation()
    {
        var (result, output) = await RunFormAsync("  Laboratorija \n");

        Assert.That(result.IsSuccess, Is.True);
        Assert.That(await SavedNameAsync(), Is.EqualTo("Laboratorija"));
        Assert.Multiple(() =>
        {
            Assert.That(output, Does.Contain("Fascikla je preimenovana."));
            Assert.That(output, Does.Contain("Naziv: Laboratorija"));
            Assert.That(PromptCount(output), Is.EqualTo(1));
        });
    }

    [Test]
    public async Task RunAsync_AcceptsSingleCharacterName()
    {
        var (result, _) = await RunFormAsync("A\n");

        Assert.That(result.IsSuccess, Is.True);
        Assert.That(await SavedNameAsync(), Is.EqualTo("A"));
    }

    // Drugi red ulaza bi bio pročitan kao naziv da forma pogrešno ponovi pitanje.
    [TestCase("\n")]
    [TestCase("   \n")]
    public async Task RunAsync_BlankName_CancelsWithoutAskingAgain(string blankName)
    {
        var (result, output) = await RunFormAsync($"{blankName}Laboratorija\n");

        Assert.That(await SavedNameAsync(), Is.EqualTo("Vežbe"));
        Assert.Multiple(() =>
        {
            Assert.That(result.Error.Code, Is.EqualTo("unos.prekinut"));
            Assert.That(output, Does.Contain("Preimenovanje je prekinuto. Fascikla nije preimenovana."));
            Assert.That(PromptCount(output), Is.EqualTo(1));
        });
    }

    [Test]
    public async Task RunAsync_BlankNameAfterTakenName_Cancels()
    {
        var (result, output) = await RunFormAsync("Predavanja\n\nLaboratorija\n");

        Assert.That(result.Error.Code, Is.EqualTo("unos.prekinut"));
        Assert.That(PromptCount(output), Is.EqualTo(2));
        Assert.That(await SavedNameAsync(), Is.EqualTo("Vežbe"));
    }

    [Test]
    public async Task RunAsync_AsksAgainForTakenNameThenRenames()
    {
        var (result, output) = await RunFormAsync("predavanja\nLaboratorija\n");

        Assert.That(result.IsSuccess, Is.True);
        Assert.That(await SavedNameAsync(), Is.EqualTo("Laboratorija"));
        Assert.Multiple(() =>
        {
            Assert.That(output, Does.Contain(NameTakenMessage));
            Assert.That(PromptCount(output), Is.EqualTo(2));
        });
    }

    [Test]
    public async Task RunAsync_ChangesNothingWhenInputEndsAfterTakenName()
    {
        var (result, output) = await RunFormAsync("Predavanja\n");

        Assert.That(result.Error.Code, Is.EqualTo("unos.prekinut"));
        Assert.That(output, Does.Contain(NameTakenMessage));
        Assert.That(await SavedNameAsync(), Is.EqualTo("Vežbe"));
    }

    [Test]
    public async Task RunAsync_ChangesNothingWhenInputEndsWithoutName()
    {
        var (result, output) = await RunFormAsync(string.Empty);

        Assert.That(result.Error.Code, Is.EqualTo("unos.prekinut"));
        Assert.That(output, Does.Contain("Preimenovanje je prekinuto. Fascikla nije preimenovana."));
        Assert.That(await SavedNameAsync(), Is.EqualTo("Vežbe"));
    }

    // Drugi red ulaza bi bio pročitan da forma pogrešno ponovi pitanje.
    [Test]
    public async Task RunAsync_ShowsDenialForUserWhoIsNotStaffWithoutAskingAgain()
    {
        var (result, output) = await RunFormAsync("Laboratorija\nIspiti\n", userId: Guid.NewGuid());

        Assert.That(await SavedNameAsync(), Is.EqualTo("Vežbe"));
        Assert.Multiple(() =>
        {
            Assert.That(result.Error.Code, Is.EqualTo("fascikla.pristup_odbijen"));
            Assert.That(output, Does.Contain(
                "Fascikla nije preimenovana: Samo nastavno osoblje izvođenja može preimenovati fasciklu."));
            Assert.That(output, Does.Not.Contain("preimenovana."));
            Assert.That(PromptCount(output), Is.EqualTo(1));
        });
    }

    [Test]
    public async Task RunAsync_CancelledRequestChangesNothingWithoutAskingAgain()
    {
        var (result, output) = await RunFormAsync(
            "Laboratorija\nIspiti\n", cancellationToken: new CancellationToken(canceled: true));

        Assert.That(result.Error.Code, Is.EqualTo("zahtev.otkazan"));
        Assert.That(PromptCount(output), Is.EqualTo(1));
        Assert.That(await SavedNameAsync(), Is.EqualTo("Vežbe"));
    }
}
