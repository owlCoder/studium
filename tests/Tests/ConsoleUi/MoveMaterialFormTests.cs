using Application.Materials;
using ConsoleUi.Materials;
using Domain.Materials;
using Infrastructure.Materials;
using Moq;
using NUnit.Framework;

namespace Tests.ConsoleUi;

/// <summary>
/// ST-010, US-06: konzolna akcija „Premesti u…” sa izborom odredišta (koren ili fascikla).
/// </summary>
[TestFixture]
public sealed class MoveMaterialFormTests
{
    private const string Prompt = "Redni broj odredišta (Enter = odustani): ";

    private static readonly Guid TeacherId = Guid.NewGuid();
    private static readonly Guid OfferingId = Guid.NewGuid();

    private InMemoryMaterialRepository _materials = null!;
    private InMemoryMaterialFolderRepository _folders = null!;
    private MaterialFolder _lectures = null!;
    private MaterialFolder _exercises = null!;
    private MaterialFolder _exercise1 = null!;
    private Material _material = null!;

    // Struktura: 0. koren, 1. Predavanja, 2. Vežbe, 3. Vežba 1 (u Vežbama); materijal je u Predavanjima.
    [SetUp]
    public async Task SetUp()
    {
        var store = new InMemoryMaterialStore();
        _materials = new InMemoryMaterialRepository(store);
        _folders = new InMemoryMaterialFolderRepository(store);
        _lectures = new MaterialFolder(Guid.NewGuid(), OfferingId, MaterialFolder.RootId, "Predavanja", 0);
        _exercises = new MaterialFolder(Guid.NewGuid(), OfferingId, MaterialFolder.RootId, "Vežbe", 1);
        _exercise1 = new MaterialFolder(Guid.NewGuid(), OfferingId, _exercises.Id, "Vežba 1", 0);
        await _folders.AddAsync(_lectures);
        await _folders.AddAsync(_exercises);
        await _folders.AddAsync(_exercise1);
        _material = new Material(Guid.NewGuid(), OfferingId, "Skripta", string.Empty, _lectures.Id);
        await _materials.AddAsync(_material);
    }

    private async Task<(MaterialResult<Unit> Result, string Output)> RunFormAsync(string userInput, Guid? userId = null)
    {
        var staff = new InMemoryOfferingStaffChecker([(TeacherId, OfferingId)]);
        var output = new StringWriter();
        var form = new MoveMaterialForm(
            new GetMaterialStructureForStaffHandler(_materials, _folders, staff),
            new MoveMaterialToFolderHandler(_materials, staff),
            new StringReader(userInput),
            output);

        var result = await form.RunAsync(userId ?? TeacherId, OfferingId, _material.Id);
        return (result, output.ToString());
    }

    private async Task<Guid> SavedFolderAsync() => (await _materials.GetByIdAsync(_material.Id)).Value.FolderId;

    private static int PromptCount(string output) => output.Split(Prompt).Length - 1;

    [Test]
    public async Task RunAsync_ListsRootFirstAndSubfoldersIndented()
    {
        var (_, output) = await RunFormAsync("\n");

        Assert.Multiple(() =>
        {
            Assert.That(output, Does.Contain("  0. Koren izvođenja"));
            Assert.That(output, Does.Contain("  1. Predavanja"));
            Assert.That(output, Does.Contain("  2. Vežbe"));
            Assert.That(output, Does.Contain("  3.     Vežba 1"));
        });
    }

    [Test]
    public async Task RunAsync_MovesMaterialToAnotherFolder()
    {
        var (result, output) = await RunFormAsync("2\n");

        Assert.That(result.IsSuccess, Is.True);
        Assert.That(await SavedFolderAsync(), Is.EqualTo(_exercises.Id));
        Assert.That(output, Does.Contain("Materijal je premešten u: Vežbe."));
    }

    [Test]
    public async Task RunAsync_MovesMaterialIntoSubfolder()
    {
        var (result, _) = await RunFormAsync("3\n");

        Assert.That(result.IsSuccess, Is.True);
        Assert.That(await SavedFolderAsync(), Is.EqualTo(_exercise1.Id));
    }

    [Test]
    public async Task RunAsync_ZeroMovesMaterialToRoot()
    {
        var (result, output) = await RunFormAsync(" 0 \n");

        Assert.That(result.IsSuccess, Is.True);
        Assert.That(await SavedFolderAsync(), Is.EqualTo(MaterialFolder.RootId));
        Assert.That(output, Does.Contain("Materijal je premešten u: Koren izvođenja."));
    }

    [TestCase("abc")]
    [TestCase("-1")]
    [TestCase("4")]
    public async Task RunAsync_InvalidChoice_AsksAgain(string invalid)
    {
        var (result, output) = await RunFormAsync($"{invalid}\n2\n");

        Assert.That(result.IsSuccess, Is.True);
        Assert.That(output, Does.Contain("Neispravan izbor."));
        Assert.That(PromptCount(output), Is.EqualTo(2));
        Assert.That(await SavedFolderAsync(), Is.EqualTo(_exercises.Id));
    }

    [TestCase("\n")]
    [TestCase("")]
    public async Task RunAsync_EmptyLineOrEndOfInput_CancelsWithoutChange(string userInput)
    {
        var (result, output) = await RunFormAsync(userInput);

        Assert.That(result.Error.Code, Is.EqualTo("unos.prekinut"));
        Assert.That(output, Does.Contain("Materijal nije premešten."));
        Assert.That(await SavedFolderAsync(), Is.EqualTo(_lectures.Id));
    }

    // Korisnik bez prava ne vidi ni fascikle: forma ispisuje razlog i ne pita za odredište.
    [Test]
    public async Task RunAsync_UserNotStaff_ShowsReasonAndChangesNothing()
    {
        var (result, output) = await RunFormAsync("2\n", userId: Guid.NewGuid());

        Assert.That(result.Error.Code, Is.EqualTo("fascikla.pristup_odbijen"));
        Assert.That(output, Does.Contain("Materijal nije premešten:"));
        Assert.That(PromptCount(output), Is.EqualTo(0));
        Assert.That(await SavedFolderAsync(), Is.EqualTo(_lectures.Id));
    }

    // Fascikla obrisana posle prikaza liste: razlog iz handlera se ispisuje, materijal ostaje gde je bio.
    [Test]
    public async Task RunAsync_HandlerFailure_ShowsReason()
    {
        var output = new StringWriter();
        var staff = new InMemoryOfferingStaffChecker([(TeacherId, OfferingId)]);
        var removingStaff = new Mock<IOfferingStaffChecker>();
        removingStaff
            .Setup(s => s.IsStaffOnOfferingAsync(TeacherId, OfferingId, It.IsAny<CancellationToken>()))
            .Returns(async () =>
            {
                Assert.That((await _folders.RemoveAsync(_exercise1.Id)).IsSuccess, Is.True);
                return true;
            });
        var form = new MoveMaterialForm(
            new GetMaterialStructureForStaffHandler(_materials, _folders, staff),
            new MoveMaterialToFolderHandler(_materials, removingStaff.Object),
            new StringReader("3\n"),
            output);

        var result = await form.RunAsync(TeacherId, OfferingId, _material.Id);

        Assert.That(result.Error.Code, Is.EqualTo("fascikla.nije_pronadjena"));
        Assert.That(output.ToString(), Does.Contain("Materijal nije premešten: Odredišna fascikla ne postoji."));
        Assert.That(await SavedFolderAsync(), Is.EqualTo(_lectures.Id));
    }
}
