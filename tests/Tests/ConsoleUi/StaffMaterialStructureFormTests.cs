using Application.Materials;
using ConsoleUi.Materials;
using Domain.Materials;
using Infrastructure.Materials;
using Moq;
using NUnit.Framework;

namespace Tests.ConsoleUi;

/// <summary>
/// ST-010, US-04: konzolni prikaz stabla sa otvaranjem i zatvaranjem fascikli
/// US-02: nova podfascikla iz prikaza i US-10: uklanjanje fascikle iz prikaza.
/// US-03: preimenovanje fascikle, US-06: premeštanje i US-09: pomeranje materijala iz prikaza.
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
        var store = new InMemoryMaterialStore();
        var materials = new InMemoryMaterialRepository(store);
        await materials.AddAsync(plan);
        await materials.AddAsync(tasks);

        var exercises = new MaterialFolder(Guid.NewGuid(), OfferingId, MaterialFolder.RootId, "Vežbe", 0);
        var first = new MaterialFolder(Guid.NewGuid(), OfferingId, exercises.Id, "Vežba 1", 0);
        var exam = new MaterialFolder(Guid.NewGuid(), OfferingId, MaterialFolder.RootId, "Ispit", 1);
        var folders = new InMemoryMaterialFolderRepository(store);
        await folders.AddAsync(exercises);
        await folders.AddAsync(first);
        await folders.AddAsync(exam);
        await materials.AddAsync(new Material(Guid.NewGuid(), OfferingId, "Uputstvo", "", exercises.Id));

        var output = new StringWriter();
        var form = CreateForm(materials, folders, userInput, output);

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
            Assert.That(output, Does.Contain("  3. Plan rada — Nacrt"));
            Assert.That(output, Does.Not.Contain("Vežba 1"));
            Assert.That(output, Does.Contain("  4. Zadaci — Povučen"));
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
            Assert.That(output[secondScreen..], Does.Contain("      3. Uputstvo — Nacrt"));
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

    // Otvaranjem fascikle „Vežbe” broj 2 dobija „Vežba 1”, broj 3 „Uputstvo”, a „Ispit” prelazi sa 2 na 4.
    [Test]
    public async Task RunAsync_NumbersShiftAfterOpening_OpensFolderWithNewNumber()
    {
        var (_, output) = await RunFormAsync("1\n4\n\n");

        var lastScreen = output[output.LastIndexOf("Struktura materijala:", StringComparison.Ordinal)..];
        Assert.Multiple(() =>
        {
            Assert.That(output, Does.Contain("  2. [+] Ispit"));
            Assert.That(lastScreen, Does.Contain("      2. [+] Vežba 1"));
            Assert.That(lastScreen, Does.Contain("  4. [-] Ispit"));
        });
    }

    [Test]
    public async Task RunAsync_OpenEmptyFolder_ShowsThatItIsEmpty()
    {
        var (_, output) = await RunFormAsync("2\n\n");

        Assert.That(output, Does.Contain("(prazna fascikla)"));
    }

    [TestCase("0")]
    [TestCase("5")]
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
        // Skladište odbija nepostojeću nadređenu fasciklu, pa neispravne podatke daje mock.
        var folders = new Mock<IMaterialFolderRepository>();
        folders
            .Setup(r => r.ListByOfferingAsync(OfferingId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(MaterialResult<IReadOnlyList<MaterialFolder>>.Success(
                [new MaterialFolder(Guid.NewGuid(), OfferingId, Guid.NewGuid(), "Vežba 1", 0)]));

        var (result, output) = await RunFormAsync(new InMemoryMaterialRepository(), folders.Object, "1\n\n");

        Assert.Multiple(() =>
        {
            Assert.That(result.Error.Code, Is.EqualTo("struktura.neispravna"));
            Assert.That(output.Trim(), Is.EqualTo(
                "Struktura materijala nije dostupna: Struktura fascikli je neispravna."));
        });
    }

    [Test]
    public async Task RunAsync_OnlyMaterials_ShowsEveryStateAndAsksForChoice()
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
            Assert.That(output, Does.Contain("  1. Plan rada — Nacrt"));
            Assert.That(output, Does.Contain("  2. Predavanje 1 — Objavljen"));
            Assert.That(output, Does.Contain("  3. Zadaci — Povučen"));
            Assert.That(output, Does.Contain("Redni broj"));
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
        var form = CreateForm(materials, folders, userInput, output);

        return (await form.RunAsync(TeacherId, OfferingId), output.ToString());
    }

    // Sve forme čitaju isti ulaz, kao u konzoli.
    private static StaffMaterialStructureForm CreateForm(
        IMaterialRepository materials, IMaterialFolderRepository folders, string userInput, TextWriter output)
    {
        var staffChecker = new InMemoryOfferingStaffChecker([(TeacherId, OfferingId), (TeacherId, EmptyOfferingId)]);
        var input = new StringReader(userInput);

        var structureHandler = new GetMaterialStructureForStaffHandler(materials, folders, staffChecker);

        return new StaffMaterialStructureForm(
            structureHandler,
            new StaffMaterialStructureActions(
                new CreateMaterialFolderForm(new CreateMaterialFolderHandler(folders, staffChecker), input, output),
                new RenameMaterialFolderForm(new RenameMaterialFolderHandler(folders, staffChecker), input, output),
                new RemoveMaterialFolderForm(new RemoveMaterialFolderHandler(folders, staffChecker), input, output),
                new ReorderMaterialFolderForm(new ReorderMaterialFolderHandler(folders, staffChecker), output),
                new MoveMaterialFolderForm(new MoveMaterialFolderHandler(folders, staffChecker), input, output),
                new ReorderMaterialForm(new ReorderMaterialHandler(materials, staffChecker), output),
                new MoveMaterialForm(
                    structureHandler, new MoveMaterialToFolderHandler(materials, staffChecker), input, output)),
            input,
            output);
    }

    private static string LastScreen(string output) =>
        output[output.LastIndexOf("Struktura materijala:", StringComparison.Ordinal)..];

    // US-02: fascikle „Vežbe” (1) i „Ispit” (2) u korenu, bez podfascikli.
    private static async Task<(InMemoryMaterialFolderRepository Folders, MaterialFolder Exercises)> CreateFoldersAsync()
    {
        var exercises = new MaterialFolder(Guid.NewGuid(), OfferingId, MaterialFolder.RootId, "Vežbe", 0);
        var folders = new InMemoryMaterialFolderRepository();
        await folders.AddAsync(exercises);
        await folders.AddAsync(new MaterialFolder(Guid.NewGuid(), OfferingId, MaterialFolder.RootId, "Ispit", 1));
        return (folders, exercises);
    }

    private static async Task<string[]> SubfolderNamesAsync(IMaterialFolderRepository folders, Guid parentId) =>
        (await folders.ListByParentAsync(OfferingId, parentId)).Value
            .OrderBy(f => f.SortOrder)
            .Select(f => f.Name)
            .ToArray();

    [TestCase("n 1")]
    [TestCase(" N1 ")]
    public async Task RunAsync_NewSubfolder_IsSavedAndShownInOpenedParent(string choice)
    {
        var (folders, exercises) = await CreateFoldersAsync();

        var (result, output) = await RunFormAsync(
            new InMemoryMaterialRepository(), folders, $"{choice}\nVežba 1\n\n");

        Assert.That(await SubfolderNamesAsync(folders, exercises.Id), Is.EqualTo(new[] { "Vežba 1" }));
        Assert.Multiple(() =>
        {
            Assert.That(output, Does.Contain("Nova podfascikla (u fascikli „Vežbe”)"));
            Assert.That(LastScreen(output), Does.Contain("  1. [-] Vežbe"));
            Assert.That(LastScreen(output), Does.Contain("      2. [+] Vežba 1"));
            Assert.That(LastScreen(output), Does.Contain("  3. [+] Ispit"));
            Assert.That(result.Value.Folders[0].Folders, Has.Count.EqualTo(1));
        });
    }

    // Posle ponovnog učitavanja nova podfascikla ima svoj broj, pa i u njoj može da se pravi sledeća.
    [Test]
    public async Task RunAsync_NewSubfolderInNewSubfolder_IsSavedOneLevelDeeper()
    {
        var (folders, exercises) = await CreateFoldersAsync();

        var (_, output) = await RunFormAsync(
            new InMemoryMaterialRepository(), folders, "n 1\nVežba 1\nn 2\nRešenja\n\n");

        var first = (await folders.ListByParentAsync(OfferingId, exercises.Id)).Value.Single();
        Assert.That(await SubfolderNamesAsync(folders, first.Id), Is.EqualTo(new[] { "Rešenja" }));
        Assert.That(LastScreen(output), Does.Contain("          3. [+] Rešenja"));
    }

    [Test]
    public async Task RunAsync_NewSubfolder_KeepsOtherFoldersOpen()
    {
        var (folders, _) = await CreateFoldersAsync();

        var (_, output) = await RunFormAsync(
            new InMemoryMaterialRepository(), folders, "2\nn 1\nVežba 1\n\n");

        Assert.That(LastScreen(output), Does.Contain("  3. [-] Ispit"));
    }

    [TestCase("n")]
    [TestCase("n 0")]
    [TestCase("n 3")]
    [TestCase("n abc")]
    public async Task RunAsync_NewSubfolderWithInvalidNumber_AsksAgainAndSavesNothing(string choice)
    {
        var (folders, _) = await CreateFoldersAsync();

        var (result, output) = await RunFormAsync(new InMemoryMaterialRepository(), folders, $"{choice}\n\n");

        Assert.That((await folders.ListByOfferingAsync(OfferingId)).Value, Has.Count.EqualTo(2));
        Assert.Multiple(() =>
        {
            Assert.That(result.IsSuccess, Is.True);
            Assert.That(output, Does.Contain("Neispravan izbor."));
            Assert.That(output, Does.Not.Contain("Nova podfascikla (u fascikli"));
        });
    }

    [Test]
    public async Task RunAsync_InputEndsBeforeSubfolderName_SavesNothingAndEndsWithSuccess()
    {
        var (folders, exercises) = await CreateFoldersAsync();

        var (result, output) = await RunFormAsync(new InMemoryMaterialRepository(), folders, "n 1\n");

        Assert.That(await SubfolderNamesAsync(folders, exercises.Id), Is.Empty);
        Assert.Multiple(() =>
        {
            Assert.That(result.IsSuccess, Is.True);
            Assert.That(output, Does.Contain("Unos je prekinut. Fascikla nije kreirana."));
            Assert.That(LastScreen(output), Does.Contain("  1. [+] Vežbe"));
        });
    }

    // Ako ponovno učitavanje ne uspe, vraća se ta greška, a ne ranije učitana struktura.
    [Test]
    public async Task RunAsync_ReloadAfterNewSubfolderFails_ReturnsError()
    {
        var exercises = new MaterialFolder(Guid.NewGuid(), OfferingId, MaterialFolder.RootId, "Vežbe", 0);
        var folders = new Mock<IMaterialFolderRepository>();
        folders
            .SetupSequence(r => r.ListByOfferingAsync(OfferingId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(MaterialResult<IReadOnlyList<MaterialFolder>>.Success([exercises]))
            .ReturnsAsync(MaterialResult<IReadOnlyList<MaterialFolder>>.Failure(
                "skladiste.greska", "Fascikle trenutno ne mogu da se učitaju.", []));

        var (result, output) = await RunFormAsync(new InMemoryMaterialRepository(), folders.Object, "n 1\n");

        Assert.Multiple(() =>
        {
            Assert.That(result.Error.Code, Is.EqualTo("skladiste.greska"));
            Assert.That(output, Does.Contain(
                "Struktura materijala nije dostupna: Fascikle trenutno ne mogu da se učitaju."));
        });
    }

    private static async Task<string[]> FolderNamesAsync(IMaterialFolderRepository folders) =>
        (await folders.ListByOfferingAsync(OfferingId)).Value.Select(f => f.Name).ToArray();

    // US-10: posle potvrde fascikla nestaje iz skladišta i iz ponovo učitanog prikaza.
    [TestCase("u 1")]
    [TestCase(" U1 ")]
    public async Task RunAsync_RemoveConfirmed_RemovesFolderAndRefreshesView(string choice)
    {
        var (folders, _) = await CreateFoldersAsync();

        var (result, output) = await RunFormAsync(
            new InMemoryMaterialRepository(), folders, $"{choice}\nd\n\n");

        Assert.That(await FolderNamesAsync(folders), Is.EqualTo(new[] { "Ispit" }));
        Assert.Multiple(() =>
        {
            Assert.That(result.IsSuccess, Is.True);
            Assert.That(output, Does.Contain("Fascikla „Vežbe” je uklonjena."));
            Assert.That(LastScreen(output), Does.Contain("  1. [+] Ispit"));
            Assert.That(LastScreen(output), Does.Not.Contain("Vežbe"));
        });
    }

    [Test]
    public async Task RunAsync_RemoveNotConfirmed_KeepsFolderAndShowsViewAgain()
    {
        var (folders, _) = await CreateFoldersAsync();

        var (result, output) = await RunFormAsync(new InMemoryMaterialRepository(), folders, "u 1\n\n\n");

        Assert.That(await FolderNamesAsync(folders), Is.EquivalentTo(new[] { "Vežbe", "Ispit" }));
        Assert.Multiple(() =>
        {
            Assert.That(result.IsSuccess, Is.True);
            Assert.That(output, Does.Contain("Uklanjanje je otkazano."));
            Assert.That(LastScreen(output), Does.Contain("  1. [+] Vežbe"));
        });
    }

    [TestCase("u")]
    [TestCase("u 0")]
    [TestCase("u 3")]
    [TestCase("u abc")]
    public async Task RunAsync_RemoveWithInvalidNumber_AsksAgainAndRemovesNothing(string choice)
    {
        var (folders, _) = await CreateFoldersAsync();

        var (_, output) = await RunFormAsync(new InMemoryMaterialRepository(), folders, $"{choice}\n\n");

        Assert.That(await FolderNamesAsync(folders), Has.Length.EqualTo(2));
        Assert.Multiple(() =>
        {
            Assert.That(output, Does.Contain("Neispravan izbor."));
            Assert.That(output, Does.Not.Contain("(d/N)"));
        });
    }

    // Nadređena fascikla može da se ukloni tek kada se ukloni podfascikla.
    [Test]
    public async Task RunAsync_RemoveSubfolderThenParent_ParentIsRejectedUntilEmpty()
    {
        var (folders, exercises) = await CreateFoldersAsync();
        await folders.AddAsync(new MaterialFolder(Guid.NewGuid(), OfferingId, exercises.Id, "Vežba 1", 0));

        var (_, output) = await RunFormAsync(
            new InMemoryMaterialRepository(), folders, "u 1\n1\nu 2\nd\nu 1\nd\n\n");

        Assert.That(await FolderNamesAsync(folders), Is.EqualTo(new[] { "Ispit" }));
        Assert.Multiple(() =>
        {
            Assert.That(output, Does.Contain($"Fascikla nije uklonjena: {MaterialFolderErrors.NotEmptyMessage}"));
            Assert.That(output, Does.Contain("Fascikla „Vežba 1” je uklonjena."));
            Assert.That(output, Does.Contain("Fascikla „Vežbe” je uklonjena."));
        });
    }

    [Test]
    public async Task RunAsync_RemoveLastFolder_ShowsEmptyState()
    {
        var folders = new InMemoryMaterialFolderRepository();
        await folders.AddAsync(new MaterialFolder(Guid.NewGuid(), OfferingId, MaterialFolder.RootId, "Vežbe", 0));

        var (result, output) = await RunFormAsync(new InMemoryMaterialRepository(), folders, "u 1\nd\n");

        Assert.Multiple(() =>
        {
            Assert.That(result.IsSuccess, Is.True);
            Assert.That(result.Value.IsEmpty, Is.True);
            Assert.That(LastScreen(output), Does.Contain(StaffMaterialStructureForm.EmptyStateMessage));
        });
    }

    [Test]
    public async Task RunAsync_RemoveFolder_KeepsOtherFoldersOpen()
    {
        var (folders, _) = await CreateFoldersAsync();

        var (_, output) = await RunFormAsync(new InMemoryMaterialRepository(), folders, "2\nu 1\nd\n\n");

        Assert.That(LastScreen(output), Does.Contain("  1. [-] Ispit"));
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

    // US-09: „Vežbe” (1) i „Ispit” (2) menjaju mesta; prikaz se ponovo učitava.
    [TestCase("g 2", "Fascikla „Ispit” je pomerena gore.")]
    [TestCase(" D1 ", "Fascikla „Vežbe” je pomerena dole.")]
    public async Task RunAsync_Reorder_ChangesOrderAndRefreshesView(string choice, string message)
    {
        var (folders, _) = await CreateFoldersAsync();

        var (result, output) = await RunFormAsync(new InMemoryMaterialRepository(), folders, $"{choice}\n\n");

        Assert.Multiple(() =>
        {
            Assert.That(result.IsSuccess, Is.True);
            Assert.That(output, Does.Contain(message));
            Assert.That(LastScreen(output), Does.Contain("  1. [+] Ispit"));
            Assert.That(LastScreen(output), Does.Contain("  2. [+] Vežbe"));
        });
    }

    [TestCase("g 1", "Redosled nije promenjen: Fascikla je već prva na svom nivou.")]
    [TestCase("d 2", "Redosled nije promenjen: Fascikla je već poslednja na svom nivou.")]
    [TestCase("g 3", "Neispravan izbor.")]
    [TestCase("d", "Neispravan izbor.")]
    public async Task RunAsync_ReorderNotPossible_ShowsReasonAndKeepsOrder(string choice, string message)
    {
        var (folders, _) = await CreateFoldersAsync();

        var (_, output) = await RunFormAsync(new InMemoryMaterialRepository(), folders, $"{choice}\n\n");

        Assert.Multiple(() =>
        {
            Assert.That(output, Does.Contain(message));
            Assert.That(LastScreen(output), Does.Contain("  1. [+] Vežbe"));
            Assert.That(LastScreen(output), Does.Contain("  2. [+] Ispit"));
        });
    }

    // US-08. Odredišta: 0. koren, 1. Vežbe, 2. Vežba 1 (u Vežbama), 3. Ispit.
    private static async Task<(InMemoryMaterialFolderRepository Folders, MaterialFolder Exercises, MaterialFolder Exercise1)>
        CreateNestedFoldersAsync()
    {
        var (folders, exercises) = await CreateFoldersAsync();
        var exercise1 = new MaterialFolder(Guid.NewGuid(), OfferingId, exercises.Id, "Vežba 1", 0);
        await folders.AddAsync(exercise1);
        return (folders, exercises, exercise1);
    }

    [TestCase("p 1")]
    [TestCase(" P1 ")]
    public async Task RunAsync_MoveFolder_IsShownWithContentInOpenedDestination(string choice)
    {
        var (folders, exercises, exercise1) = await CreateNestedFoldersAsync();

        // „Vežbe” se prvo otvore, pa premeste u „Ispit” (odredište 3).
        var (result, output) = await RunFormAsync(
            new InMemoryMaterialRepository(), folders, $"1\n{choice}\n3\n\n");

        Assert.Multiple(() =>
        {
            Assert.That(output, Does.Contain("  0. Koren izvođenja"));
            Assert.That(output, Does.Contain("Fascikla „Vežbe” je premeštena u: Ispit."));
            Assert.That(LastScreen(output), Does.Contain("  1. [-] Ispit"));
            Assert.That(LastScreen(output), Does.Contain("      2. [-] Vežbe"));
            Assert.That(LastScreen(output), Does.Contain("          3. [+] Vežba 1"));
            Assert.That(result.Value.Folders.Single().Folders.Single().Id, Is.EqualTo(exercises.Id));
            Assert.That(result.Value.Folders.Single().Folders.Single().Folders.Single().Id, Is.EqualTo(exercise1.Id));
        });
    }

    [Test]
    public async Task RunAsync_MoveSubfolderToRoot_PutsItLast()
    {
        var (folders, _, _) = await CreateNestedFoldersAsync();

        var (_, output) = await RunFormAsync(new InMemoryMaterialRepository(), folders, "1\np 2\n0\n\n");

        Assert.That(output, Does.Contain("Fascikla „Vežba 1” je premeštena u: Koren izvođenja."));
        Assert.That(
            await SubfolderNamesAsync(folders, MaterialFolder.RootId),
            Is.EqualTo(new[] { "Vežbe", "Ispit", "Vežba 1" }));
    }

    // Poslovni scenario, korak 8: „Vežbe” u samu sebe (1) i u „Vežba 1” (2); pa odustajanje i pogrešan broj.
    [TestCase("p 1\n1", "Fascikla nije premeštena: Fascikla ne može da se premesti u samu sebe ni u svoju podfasciklu.")]
    [TestCase("p 1\n2", "Fascikla nije premeštena: Fascikla ne može da se premesti u samu sebe ni u svoju podfasciklu.")]
    [TestCase("p 1\n", "Premeštanje je prekinuto. Fascikla nije premeštena.")]
    [TestCase("p 1\n4\n-1\nabc\n", "Neispravan izbor.")]
    [TestCase("p 9", "Neispravan izbor.")]
    public async Task RunAsync_FolderNotMoved_ShowsReasonAndKeepsStructure(string input, string message)
    {
        var (folders, exercises, _) = await CreateNestedFoldersAsync();

        var (result, output) = await RunFormAsync(new InMemoryMaterialRepository(), folders, $"{input}\n\n");

        Assert.That(result.IsSuccess, Is.True);
        Assert.That(output, Does.Contain(message));
        Assert.That(
            await SubfolderNamesAsync(folders, MaterialFolder.RootId),
            Is.EqualTo(new[] { "Vežbe", "Ispit" }));
        Assert.That(await SubfolderNamesAsync(folders, exercises.Id), Is.EqualTo(new[] { "Vežba 1" }));
    }

    [Test]
    public async Task RunAsync_MoveFolderAndInputEnds_ChangesNothing()
    {
        var (folders, _, _) = await CreateNestedFoldersAsync();

        var (result, output) = await RunFormAsync(new InMemoryMaterialRepository(), folders, "p 1\n");

        Assert.That(result.IsSuccess, Is.True);
        Assert.That(output, Does.Contain("Premeštanje je prekinuto."));
        Assert.That(
            await SubfolderNamesAsync(folders, MaterialFolder.RootId),
            Is.EqualTo(new[] { "Vežbe", "Ispit" }));
    }

    // US-03: posle preimenovanja prikaz ima novi naziv, a fascikla zadržava mesto i ostaje otvorena.
    [TestCase("i 1")]
    [TestCase(" I1 ")]
    public async Task RunAsync_RenameFolder_ShowsNewNameOnSamePlace(string choice)
    {
        var (folders, exercises) = await CreateFoldersAsync();

        var (result, output) = await RunFormAsync(
            new InMemoryMaterialRepository(), folders, $"1\n{choice}\nLaboratorija\n\n");

        Assert.That((await folders.GetByIdAsync(exercises.Id)).Value.Name, Is.EqualTo("Laboratorija"));
        Assert.Multiple(() =>
        {
            Assert.That(result.IsSuccess, Is.True);
            Assert.That(LastScreen(output), Does.Contain("  1. [-] Laboratorija"));
            Assert.That(LastScreen(output), Does.Not.Contain("Vežbe"));
        });
    }

    // Pogrešno uneto „i”: Enter vraća u prikaz, gde izbor može da se nastavi.
    [Test]
    public async Task RunAsync_RenameFolderCancelled_KeepsNameAndShowsViewAgain()
    {
        var (folders, _) = await CreateFoldersAsync();

        var (result, output) = await RunFormAsync(new InMemoryMaterialRepository(), folders, "i 1\n\n2\n\n");

        Assert.Multiple(() =>
        {
            Assert.That(result.IsSuccess, Is.True);
            Assert.That(output, Does.Contain("Preimenovanje je prekinuto. Fascikla nije preimenovana."));
            Assert.That(LastScreen(output), Does.Contain("  1. [+] Vežbe"));
            Assert.That(LastScreen(output), Does.Contain("  2. [-] Ispit"));
        });
    }

    [Test]
    public async Task RunAsync_RenameFolderToTakenNameAndInputEnds_ChangesNothing()
    {
        var (folders, _) = await CreateFoldersAsync();

        var (result, output) = await RunFormAsync(new InMemoryMaterialRepository(), folders, "i 1\nIspit\n");

        Assert.That(await FolderNamesAsync(folders), Is.EquivalentTo(new[] { "Vežbe", "Ispit" }));
        Assert.Multiple(() =>
        {
            Assert.That(result.IsSuccess, Is.True);
            Assert.That(output, Does.Contain("Fascikla sa tim nazivom već postoji na ovom nivou."));
            Assert.That(output, Does.Contain("Preimenovanje je prekinuto. Fascikla nije preimenovana."));
        });
    }

    // Fascikla „Vežbe” (1), pa u korenu materijali „Plan rada” (2) i „Zadaci” (3).
    private static async Task<(InMemoryMaterialRepository Materials, InMemoryMaterialFolderRepository Folders, MaterialFolder Exercises)>
        CreateMaterialsAsync()
    {
        var store = new InMemoryMaterialStore();
        var materials = new InMemoryMaterialRepository(store);
        var folders = new InMemoryMaterialFolderRepository(store);
        var exercises = new MaterialFolder(Guid.NewGuid(), OfferingId, MaterialFolder.RootId, "Vežbe", 0);
        await folders.AddAsync(exercises);
        await materials.AddAsync(new Material(Guid.NewGuid(), OfferingId, "Plan rada", ""));
        await materials.AddAsync(new Material(Guid.NewGuid(), OfferingId, "Zadaci", ""));
        await materials.AddAsync(new Material(Guid.NewGuid(), OfferingId, "Uputstvo", "", exercises.Id));
        return (materials, folders, exercises);
    }

    // US-09: materijali menjaju mesta među sobom; fascikla ostaje ispred njih.
    [TestCase("g 3", "Materijal „Zadaci” je pomeren gore.")]
    [TestCase(" D2 ", "Materijal „Plan rada” je pomeren dole.")]
    public async Task RunAsync_ReorderMaterial_ChangesOrderAndRefreshesView(string choice, string message)
    {
        var (materials, folders, _) = await CreateMaterialsAsync();

        var (result, output) = await RunFormAsync(materials, folders, $"{choice}\n\n");

        Assert.Multiple(() =>
        {
            Assert.That(result.IsSuccess, Is.True);
            Assert.That(output, Does.Contain(message));
            Assert.That(LastScreen(output), Does.Contain("  1. [+] Vežbe"));
            Assert.That(LastScreen(output), Does.Contain("  2. Zadaci — Nacrt"));
            Assert.That(LastScreen(output), Does.Contain("  3. Plan rada — Nacrt"));
        });
    }

    [TestCase("g 2", "Redosled nije promenjen: Materijal je već prvi na svom nivou.")]
    [TestCase("d 3", "Redosled nije promenjen: Materijal je već poslednji na svom nivou.")]
    [TestCase("g 4", "Neispravan izbor.")]
    public async Task RunAsync_ReorderMaterialNotPossible_ShowsReasonAndKeepsOrder(string choice, string message)
    {
        var (materials, folders, _) = await CreateMaterialsAsync();

        var (_, output) = await RunFormAsync(materials, folders, $"{choice}\n\n");

        Assert.Multiple(() =>
        {
            Assert.That(output, Does.Contain(message));
            Assert.That(LastScreen(output), Does.Contain("  2. Plan rada — Nacrt"));
            Assert.That(LastScreen(output), Does.Contain("  3. Zadaci — Nacrt"));
        });
    }

    // US-06: odredište se otvara, a materijal je u njemu poslednji (US-09).
    [Test]
    public async Task RunAsync_MoveMaterial_IsShownLastInOpenedDestination()
    {
        var (materials, folders, exercises) = await CreateMaterialsAsync();

        var (result, output) = await RunFormAsync(materials, folders, "p 2\n1\n\n");

        Assert.Multiple(() =>
        {
            Assert.That(output, Does.Contain("Materijal je premešten u: Vežbe."));
            Assert.That(LastScreen(output), Does.Contain("  1. [-] Vežbe"));
            Assert.That(LastScreen(output), Does.Contain("      2. Uputstvo — Nacrt"));
            Assert.That(LastScreen(output), Does.Contain("      3. Plan rada — Nacrt"));
            Assert.That(LastScreen(output), Does.Contain("  4. Zadaci — Nacrt"));
            Assert.That(result.Value.Folders.Single().Id, Is.EqualTo(exercises.Id));
        });
    }

    [Test]
    public async Task RunAsync_MoveMaterialCancelled_KeepsStructure()
    {
        var (materials, folders, _) = await CreateMaterialsAsync();

        var (result, output) = await RunFormAsync(materials, folders, "p 2\n\n\n");

        Assert.Multiple(() =>
        {
            Assert.That(output, Does.Contain("Premeštanje je prekinuto. Materijal nije premešten."));
            Assert.That(LastScreen(output), Does.Contain("  1. [+] Vežbe"));
            Assert.That(result.Value.Materials.Select(m => m.Name), Is.EqualTo(new[] { "Plan rada", "Zadaci" }));
        });
    }

    // Radnje samo za fascikle: nad materijalom se ispisuje razlog, a ništa se ne pita i ne menja.
    [TestCase("n 2")]
    [TestCase("i 2")]
    [TestCase("u 2")]
    [TestCase("2")]
    public async Task RunAsync_FolderOnlyActionOnMaterial_ShowsReasonAndChangesNothing(string choice)
    {
        var (materials, folders, _) = await CreateMaterialsAsync();

        var (result, output) = await RunFormAsync(materials, folders, $"{choice}\n\n");

        Assert.Multiple(() =>
        {
            Assert.That(result.IsSuccess, Is.True);
            Assert.That(output, Does.Contain(StaffMaterialStructureForm.FolderOnlyMessage));
            Assert.That(output, Does.Not.Contain("Neispravan izbor."));
            Assert.That(result.Value.Folders.Select(f => f.Name), Is.EqualTo(new[] { "Vežbe" }));
            Assert.That(result.Value.Folders.Single().Folders, Is.Empty);
            Assert.That(result.Value.Materials.Select(m => m.Name), Is.EqualTo(new[] { "Plan rada", "Zadaci" }));
        });
    }
}
