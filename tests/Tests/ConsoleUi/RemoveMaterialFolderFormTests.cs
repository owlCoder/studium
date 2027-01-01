using Application.Materials;
using ConsoleUi.Materials;
using Domain.Materials;
using Infrastructure.Materials;
using NUnit.Framework;

namespace Tests.ConsoleUi;

/// <summary>
/// ST-010, US-10: potvrda pre uklanjanja fascikle u konzoli.
/// </summary>
[TestFixture]
public sealed class RemoveMaterialFolderFormTests
{
    private const string Question = "Ukloniti fasciklu „Vežbe”? (d/N): ";
    private const string CancelledMessage = "Uklanjanje je otkazano. Fascikla nije uklonjena.";

    private static readonly Guid TeacherId = Guid.NewGuid();
    private static readonly Guid OfferingId = Guid.NewGuid();

    private InMemoryMaterialRepository _materials = null!;
    private InMemoryMaterialFolderRepository _folders = null!;
    private MaterialFolder _folder = null!;

    [SetUp]
    public async Task SetUp()
    {
        var store = new InMemoryMaterialStore();
        _materials = new InMemoryMaterialRepository(store);
        _folders = new InMemoryMaterialFolderRepository(store);
        _folder = new MaterialFolder(Guid.NewGuid(), OfferingId, MaterialFolder.RootId, "Vežbe", 0);
        await _folders.AddAsync(_folder);
    }

    // Fascikla kako je forma dobija iz prikaza; podrazumevano prazna.
    private MaterialFolderNode ShownFolder(
        IReadOnlyList<MaterialFolderNode>? folders = null,
        IReadOnlyList<StaffMaterialListItem>? materials = null) =>
        new(_folder.Id, _folder.Name, folders ?? [], materials ?? []);

    private async Task<(MaterialResult<Unit> Result, string Output)> RunFormAsync(
        string userInput,
        MaterialFolderNode? shown = null,
        Guid? userId = null,
        CancellationToken cancellationToken = default)
    {
        var output = new StringWriter();
        var form = new RemoveMaterialFolderForm(
            new RemoveMaterialFolderHandler(
                _folders,
                new InMemoryOfferingStaffChecker([(TeacherId, OfferingId)])),
            new StringReader(userInput),
            output);

        var result = await form.RunAsync(userId ?? TeacherId, shown ?? ShownFolder(), cancellationToken);
        return (result, output.ToString());
    }

    private async Task<bool> FolderExistsAsync() => (await _folders.GetByIdAsync(_folder.Id)).IsSuccess;

    // Pozitivno ponašanje

    [TestCase("d")]
    [TestCase("D")]
    [TestCase("da")]
    [TestCase(" Da ")]
    public async Task RunAsync_Confirmed_RemovesFolder(string answer)
    {
        var (result, output) = await RunFormAsync($"{answer}\n");

        Assert.That(await FolderExistsAsync(), Is.False);
        Assert.Multiple(() =>
        {
            Assert.That(result.IsSuccess, Is.True);
            Assert.That(output, Does.Contain(Question));
            Assert.That(output, Does.Contain("Fascikla „Vežbe” je uklonjena."));
        });
    }

    // Negativno ponašanje: potvrda nije data

    [TestCase("\n")]
    [TestCase("n\n")]
    [TestCase("ne\n")]
    [TestCase("x\n")]
    [TestCase("dd\n")]
    [TestCase("")]
    public async Task RunAsync_NotConfirmed_KeepsFolder(string userInput)
    {
        var (result, output) = await RunFormAsync(userInput);

        Assert.That(await FolderExistsAsync(), Is.True);
        Assert.Multiple(() =>
        {
            Assert.That(result.Error.Code, Is.EqualTo("unos.prekinut"));
            Assert.That(output, Does.Contain(Question));
            Assert.That(output, Does.Contain(CancelledMessage));
        });
    }

    // Negativno ponašanje: fascikla ima sadržaj, pa se potvrda i ne traži

    [Test]
    public async Task RunAsync_FolderWithSubfolder_IsRejectedWithoutAsking()
    {
        var shown = ShownFolder(folders: [new MaterialFolderNode(Guid.NewGuid(), "Vežba 1", [], [])]);

        await AssertRejectedWithoutAskingAsync(shown);
    }

    [TestCase(MaterialPublicationState.Draft)]
    [TestCase(MaterialPublicationState.Published)]
    [TestCase(MaterialPublicationState.Withdrawn)]
    public async Task RunAsync_FolderWithMaterial_IsRejectedWithoutAsking(MaterialPublicationState state)
    {
        var shown = ShownFolder(materials: [new StaffMaterialListItem(Guid.NewGuid(), "Uputstvo", state)]);

        await AssertRejectedWithoutAskingAsync(shown);
    }

    private async Task AssertRejectedWithoutAskingAsync(MaterialFolderNode shown)
    {
        var (result, output) = await RunFormAsync("d\n", shown);

        Assert.That(await FolderExistsAsync(), Is.True);
        Assert.Multiple(() =>
        {
            Assert.That(result.Error.Code, Is.EqualTo(MaterialFolderErrors.NotEmptyCode));
            Assert.That(output, Does.Contain($"Fascikla nije uklonjena: {MaterialFolderErrors.NotEmptyMessage}"));
            Assert.That(output, Does.Not.Contain("(d/N)"));
        });
    }

    // Granično ponašanje: stanje se promenilo posle učitavanja prikaza, pa odlučuje handler

    [Test]
    public async Task RunAsync_MaterialAddedAfterFolderWasShown_IsRejectedAfterConfirmation()
    {
        await _materials.AddAsync(new Material(Guid.NewGuid(), OfferingId, "Uputstvo", "", _folder.Id));

        var (result, output) = await RunFormAsync("d\n");

        Assert.That(await FolderExistsAsync(), Is.True);
        Assert.Multiple(() =>
        {
            Assert.That(result.Error.Code, Is.EqualTo(MaterialFolderErrors.NotEmptyCode));
            Assert.That(output, Does.Contain($"Fascikla nije uklonjena: {MaterialFolderErrors.NotEmptyMessage}"));
            Assert.That(output, Does.Not.Contain("je uklonjena."));
        });
    }

    [Test]
    public async Task RunAsync_SubfolderAddedAfterFolderWasShown_IsRejectedAfterConfirmation()
    {
        await _folders.AddAsync(new MaterialFolder(Guid.NewGuid(), OfferingId, _folder.Id, "Vežba 1", 0));

        var (result, _) = await RunFormAsync("d\n");

        Assert.That(await FolderExistsAsync(), Is.True);
        Assert.That(result.Error.Code, Is.EqualTo(MaterialFolderErrors.NotEmptyCode));
    }

    [Test]
    public async Task RunAsync_FolderAlreadyRemoved_ReportsThatItDoesNotExist()
    {
        await _folders.RemoveAsync(_folder.Id);

        var (result, output) = await RunFormAsync("d\n");

        Assert.Multiple(() =>
        {
            Assert.That(result.Error.Code, Is.EqualTo("fascikla.nije_pronadjena"));
            Assert.That(output, Does.Contain("Fascikla nije uklonjena: Fascikla ne postoji."));
        });
    }

    // Potvrda ne zamenjuje proveru prava (ST-005).
    [Test]
    public async Task RunAsync_UserNotStaffConfirms_IsDeniedAndFolderStays()
    {
        var (result, output) = await RunFormAsync("d\n", userId: Guid.NewGuid());

        Assert.That(await FolderExistsAsync(), Is.True);
        Assert.Multiple(() =>
        {
            Assert.That(result.Error.Code, Is.EqualTo("fascikla.pristup_odbijen"));
            Assert.That(output, Does.Contain(
                "Fascikla nije uklonjena: Samo nastavno osoblje izvođenja može ukloniti fasciklu."));
        });
    }

    [Test]
    public async Task RunAsync_CancelledRequest_KeepsFolder()
    {
        var (result, output) = await RunFormAsync("d\n", cancellationToken: new CancellationToken(canceled: true));

        Assert.That(await FolderExistsAsync(), Is.True);
        Assert.Multiple(() =>
        {
            Assert.That(result.Error.Code, Is.EqualTo("zahtev.otkazan"));
            Assert.That(output, Does.Contain("Fascikla nije uklonjena: Zahtev je otkazan."));
        });
    }
}
