using Application.Materials;
using ConsoleUi.Materials;
using Domain.Materials;
using Infrastructure.Materials;
using Moq;
using NUnit.Framework;

namespace Tests.ConsoleUi;

/// <summary>
/// ST-009, US-04 (tačka 4): konzolna forma za izbor i slanje datoteka sa prikazom liste priloga.
/// </summary>
[TestFixture]
public sealed class UploadAttachmentsFormTests
{
    private static readonly Guid TeacherId = Guid.NewGuid();
    private static readonly Guid OtherUserId = Guid.NewGuid();

    private static readonly AttachmentUploadPolicy Policy = AttachmentUploadPolicy.Create(
        new[] { ".pdf", ".docx", ".pptx", ".xlsx", ".txt", ".png", ".jpg", ".jpeg", ".zip" },
        20L * 1024 * 1024).Value;

    private string _sourceDir = null!;
    private string _storageDir = null!;
    private InMemoryMaterialRepository _materials = null!;
    private InMemoryMaterialAttachmentRepository _attachments = null!;
    private Material _material = null!;

    [SetUp]
    public async Task SetUp()
    {
        var root = Path.Combine(Path.GetTempPath(), "studium-us04-form-" + Guid.NewGuid().ToString("N"));
        _sourceDir = Path.Combine(root, "izvor");
        _storageDir = Path.Combine(root, "skladiste");
        Directory.CreateDirectory(_sourceDir);

        _materials = new InMemoryMaterialRepository();
        _attachments = new InMemoryMaterialAttachmentRepository();
        _material = new Material(Guid.NewGuid(), Guid.NewGuid(), "Predavanje 1", string.Empty);
        await _materials.AddAsync(_material);
    }

    [TearDown]
    public void TearDown()
    {
        var root = Path.GetDirectoryName(_sourceDir)!;
        if (Directory.Exists(root))
            Directory.Delete(root, recursive: true);
    }

    private string CreateSourceFile(string name, string content)
    {
        var path = Path.Combine(_sourceDir, name);
        File.WriteAllText(path, content);
        return path;
    }

    private async Task<(MaterialResult<IReadOnlyList<AttachmentUploadResult>> Results, string Output)> RunFormAsync(
        string userInput,
        Guid? userId = null,
        Guid? materialId = null,
        IAttachmentFileStorage? storage = null,
        AttachmentUploadPolicy? policy = null,
        IOfferingStaffChecker? readStaff = null,
        string? deletedBeforeSending = null)
    {
        storage ??= new LocalDiskAttachmentFileStorage(_storageDir);
        policy ??= Policy;
        var staff = new InMemoryOfferingStaffChecker([(TeacherId, _material.CourseOfferingId)]);
        var handler = new UploadMaterialAttachmentsHandler(
            _materials,
            _attachments,
            staff,
            policy,
            new AttachFileToMaterialHandler(_materials, _attachments, storage, policy));
        var getMaterial = new GetMaterialForStaffHandler(
            _materials, new InMemoryMaterialExternalLinkRepository(), _attachments, readStaff ?? staff);
        var output = new StringWriter();
        var form = new UploadAttachmentsForm(
            handler, getMaterial, policy, new DeletingAtEndOfSelectionReader(userInput, deletedBeforeSending), output);

        var results = await form.RunAsync(userId ?? TeacherId, materialId ?? _material.Id);
        return (results, output.ToString());
    }

    private static void AssertNothingSent(
        MaterialResult<IReadOnlyList<AttachmentUploadResult>> results,
        string code)
    {
        Assert.That(results.IsFailure, Is.True);
        Assert.That(results.Error.Code, Is.EqualTo(code));
        Assert.That(results.Value, Is.Empty);
    }

    // Pozitivno ponašanje

    [Test]
    public async Task RunAsync_OneFile_IsSavedAndShownInAttachmentList()
    {
        var path = CreateSourceFile("skripta.pdf", "sadrzaj");

        var (results, output) = await RunFormAsync($"{path}\n\n");

        Assert.That(results.Value, Has.Count.EqualTo(1));
        Assert.That(results.Value[0].Saved, Is.True);
        var stored = await _attachments.ListByMaterialAsync(_material.Id);
        Assert.Multiple(() =>
        {
            Assert.That(stored.Single().OriginalFileName, Is.EqualTo("skripta.pdf"));
            Assert.That(stored.Single().ContentType, Is.EqualTo("application/pdf"));
            Assert.That(stored.Single().SizeInBytes, Is.EqualTo(7));
            Assert.That(output, Does.Contain("[sačuvano] Datoteka 'skripta.pdf' je sačuvana."));
            Assert.That(output, Does.Contain("Prilozi materijala (1):"));
            Assert.That(output, Does.Contain("- skripta.pdf (application/pdf, 7 B)"));
        });
    }

    [Test]
    public async Task RunAsync_SeveralFiles_AreAllSavedAndListedAlphabetically()
    {
        var b = CreateSourceFile("b-vezbe.docx", "bb");
        var a = CreateSourceFile("a-uvod.txt", "a");

        var (results, output) = await RunFormAsync($"{b}\n{a}\n\n");

        Assert.That(results.Value.Select(r => r.OriginalFileName), Is.EqualTo(new[] { "b-vezbe.docx", "a-uvod.txt" }));
        Assert.That(results.Value.All(r => r.Saved), Is.True);
        Assert.That(output, Does.Contain("Prilozi materijala (2):"));
        Assert.That(output.IndexOf("- a-uvod.txt", StringComparison.Ordinal),
            Is.LessThan(output.IndexOf("- b-vezbe.docx", StringComparison.Ordinal)));
    }

    // Poslovni scenario ST-009 + ST-010 (docs/st-009-st-010/poslovni-scenario.md), korak 4:
    // nastavnik prilaže dve datoteke (PDF i ZIP).
    [Test]
    public async Task RunAsync_BusinessScenarioStep4_PdfAndZipAreSavedAndListed()
    {
        var pdf = CreateSourceFile("vezbe-1.pdf", "pdf sadrzaj");
        var zip = CreateSourceFile("vezbe-1-primeri.zip", "zip sadrzaj");

        var (results, output) = await RunFormAsync($"{pdf}\n{zip}\n\n");

        Assert.That(results.Value.Select(r => r.Saved), Is.EqualTo(new[] { true, true }));
        Assert.Multiple(() =>
        {
            Assert.That(output, Does.Contain("Prilozi materijala (2):"));
            Assert.That(output, Does.Contain("- vezbe-1.pdf (application/pdf, 11 B)"));
            Assert.That(output, Does.Contain("- vezbe-1-primeri.zip (application/zip, 11 B)"));
        });
    }

    [Test]
    public async Task RunAsync_ListIncludesAttachmentsSavedEarlier()
    {
        await RunFormAsync($"{CreateSourceFile("prvi.pdf", "1")}\n\n");

        var (_, output) = await RunFormAsync($"{CreateSourceFile("drugi.pdf", "2")}\n\n");

        Assert.That(output, Does.Contain("Prilozi materijala (2):"));
        Assert.That(output, Does.Contain("- prvi.pdf"));
        Assert.That(output, Does.Contain("- drugi.pdf"));
    }

    [Test]
    public async Task RunAsync_PathInQuotes_IsAccepted()
    {
        var path = CreateSourceFile("sa razmakom.pdf", "x");

        var (results, _) = await RunFormAsync($"\"{path}\"\n\n");

        Assert.That(results.Value.Single().Saved, Is.True);
        Assert.That(results.Value.Single().OriginalFileName, Is.EqualTo("sa razmakom.pdf"));
    }

    [Test]
    public async Task RunAsync_MissingPath_IsReportedAndOtherFilesAreSent()
    {
        var path = CreateSourceFile("postoji.pdf", "x");
        var missing = Path.Combine(_sourceDir, "ne-postoji.pdf");

        var (results, output) = await RunFormAsync($"{missing}\n{path}\n\n");

        Assert.That(output, Does.Contain($"Datoteka '{missing}' ne postoji."));
        Assert.That(results.Value.Select(r => r.OriginalFileName), Is.EqualTo(new[] { "postoji.pdf" }));
    }

    // Granično ponašanje

    [Test]
    public async Task RunAsync_SizesAreShownInReadableUnits()
    {
        var kb = CreateSourceFile("kb.txt", new string('a', 2048));

        var (_, output) = await RunFormAsync($"{kb}\n\n");

        Assert.That(output, Does.Contain("- kb.txt (text/plain, 2 KB)"));
    }

    [Test]
    public async Task RunAsync_UppercaseExtension_IsMappedToContentType()
    {
        var path = CreateSourceFile("SLIKA.PNG", "x");

        await RunFormAsync($"{path}\n\n");

        Assert.That((await _attachments.ListByMaterialAsync(_material.Id)).Single().ContentType,
            Is.EqualTo("image/png"));
    }

    [Test]
    public async Task RunAsync_EmptyFirstLine_SendsNothing()
    {
        var (results, output) = await RunFormAsync("\n");

        AssertNothingSent(results, "prilog.validacija");
        Assert.That(output, Does.Contain("Nije izabrana nijedna datoteka. Ništa nije poslato."));
        Assert.That(await _attachments.ListByMaterialAsync(_material.Id), Is.Empty);
    }

    [Test]
    public async Task RunAsync_InputEndsBeforeEmptyLine_SendsNothing()
    {
        var path = CreateSourceFile("a.pdf", "x");

        var (results, output) = await RunFormAsync($"{path}\n");

        AssertNothingSent(results, "unos.prekinut");
        Assert.That(output, Does.Contain("Unos je prekinut. Nijedna datoteka nije poslata."));
        Assert.That(await _attachments.ListByMaterialAsync(_material.Id), Is.Empty);
    }

    // Negativno ponašanje

    // US-05 (provera na klijentu, dogovoreno sa US-04): nedozvoljena datoteka se odbija
    // već pri unosu, kao nepostojeća putanja, a ostale izabrane datoteke se šalju.
    [Test]
    public async Task RunAsync_UnsupportedType_IsRejectedAtInputAndOtherFilesAreSent()
    {
        var pdf = CreateSourceFile("dobra.pdf", "x");
        var exe = CreateSourceFile("program.exe", "y");

        var (results, output) = await RunFormAsync($"{pdf}\n{exe}\n\n");

        var stored = await _attachments.ListByMaterialAsync(_material.Id);
        Assert.Multiple(() =>
        {
            Assert.That(results.Value.Select(r => r.OriginalFileName), Is.EqualTo(new[] { "dobra.pdf" }));
            Assert.That(output, Does.Contain(
                "Datoteka 'program.exe' nije priložena: tip datoteke nije dozvoljen. " +
                "Dozvoljeni tipovi: .docx, .jpeg, .jpg, .pdf, .png, .pptx, .txt, .xlsx, .zip."));
            Assert.That(output, Does.Not.Contain("- program.exe"));
            Assert.That(stored.Single().OriginalFileName, Is.EqualTo("dobra.pdf"));
        });
    }

    [Test]
    public async Task RunAsync_RulesAreShownBeforeFirstFileIsRequested()
    {
        var (_, output) = await RunFormAsync("\n");

        var rules = output.IndexOf(
            "Dozvoljeni tipovi: .docx, .jpeg, .jpg, .pdf, .png, .pptx, .txt, .xlsx, .zip", StringComparison.Ordinal);
        var maxSize = output.IndexOf("Najveća veličina jedne datoteke: 20 MB", StringComparison.Ordinal);
        var firstPrompt = output.IndexOf("Datoteka 1:", StringComparison.Ordinal);

        Assert.Multiple(() =>
        {
            Assert.That(rules, Is.GreaterThanOrEqualTo(0));
            Assert.That(maxSize, Is.GreaterThan(rules));
            Assert.That(firstPrompt, Is.GreaterThan(maxSize));
        });
    }

    [Test]
    public async Task RunAsync_TooLargeFile_IsRejectedAtInputAndNothingIsSent()
    {
        var small = AttachmentUploadPolicy.Create(new[] { ".pdf" }, 1024).Value;
        var tooLarge = CreateSourceFile("velika.pdf", new string('a', 1025));
        var storage = new Mock<IAttachmentFileStorage>(MockBehavior.Strict);

        var (results, output) = await RunFormAsync($"{tooLarge}\n\n", storage: storage.Object, policy: small);

        Assert.Multiple(() =>
        {
            AssertNothingSent(results, "prilog.validacija");
            Assert.That(output, Does.Contain("Datoteka 'velika.pdf' nije priložena: veća je od dozvoljenih 1 KB."));
            Assert.That(output, Does.Contain("Nije izabrana nijedna datoteka. Ništa nije poslato."));
        });
        storage.VerifyNoOtherCalls();
    }

    [Test]
    public async Task RunAsync_FileExactlyAtLimit_IsSent()
    {
        var small = AttachmentUploadPolicy.Create(new[] { ".pdf" }, 1024).Value;
        var atLimit = CreateSourceFile("tacno.pdf", new string('a', 1024));

        var (results, _) = await RunFormAsync($"{atLimit}\n\n", policy: small);

        Assert.That(results.Value.Single().Saved, Is.True);
    }

    [Test]
    public async Task RunAsync_OnlyRejectedFiles_NothingIsSent()
    {
        var exe = CreateSourceFile("program.exe", "y");
        var storage = new Mock<IAttachmentFileStorage>(MockBehavior.Strict);

        var (results, output) = await RunFormAsync($"{exe}\n\n", storage: storage.Object);

        var stored = await _attachments.ListByMaterialAsync(_material.Id);
        Assert.Multiple(() =>
        {
            AssertNothingSent(results, "prilog.validacija");
            Assert.That(output, Does.Contain("Nije izabrana nijedna datoteka. Ništa nije poslato."));
            Assert.That(stored, Is.Empty);
        });
        storage.VerifyNoOtherCalls();
    }

    [Test]
    public async Task RunAsync_UserNotStaff_NothingIsSavedAndListIsNotShown()
    {
        await RunFormAsync($"{CreateSourceFile("postojeci.pdf", "x")}\n\n");
        var path = CreateSourceFile("a.pdf", "x");

        var (results, output) = await RunFormAsync($"{path}\n\n", userId: OtherUserId);

        AssertNothingSent(results, "materijal.pristup_odbijen");
        Assert.That(output, Does.Contain("Datoteke nisu poslate: Samo nastavno osoblje"));
        Assert.That(output, Does.Not.Contain("postojeci.pdf"));
        Assert.That(await _attachments.ListByMaterialAsync(_material.Id), Has.Count.EqualTo(1));
    }

    [Test]
    public async Task RunAsync_AttachmentListUnavailable_UploadIsStillReportedAsSaved()
    {
        var path = CreateSourceFile("a.pdf", "x");

        // Pravo je izgubljeno između slanja i čitanja liste.
        var (results, output) = await RunFormAsync($"{path}\n\n", readStaff: new InMemoryOfferingStaffChecker());

        Assert.Multiple(() =>
        {
            Assert.That(results.Value.Single().Saved, Is.True);
            Assert.That(output, Does.Contain(
                "Lista priloga nije prikazana: Podatke materijala vidi samo nastavno osoblje izvođenja."));
            Assert.That(output, Does.Not.Contain("Prilozi materijala ("));
        });
    }

    [Test]
    public async Task RunAsync_UnknownMaterial_ReportsAndSavesNothing()
    {
        var path = CreateSourceFile("a.pdf", "x");

        var (results, output) = await RunFormAsync($"{path}\n\n", materialId: Guid.NewGuid());

        AssertNothingSent(results, "materijal.nije_pronadjen");
        Assert.That(output, Does.Contain("Datoteke nisu poslate: materijal ne postoji."));
    }

    [Test]
    public async Task RunAsync_StorageFailsOnSecondFile_ShowsPerFileResultAndOnlyFirstInList()
    {
        var real = new LocalDiskAttachmentFileStorage(_storageDir);
        var storage = new Mock<IAttachmentFileStorage>();
        var calls = 0;
        storage
            .Setup(s => s.SaveAsync(It.IsAny<Stream>(), It.IsAny<CancellationToken>()))
            .Returns<Stream, CancellationToken>((stream, ct) =>
                ++calls == 1 ? real.SaveAsync(stream, ct) : Task.FromResult(MaterialResult<string>.Failure("prilog.cuvanje_neuspesno", "Disk je pun.", string.Empty)));
        var first = CreateSourceFile("prva.pdf", "1");
        var second = CreateSourceFile("druga.pdf", "2");

        var (results, output) = await RunFormAsync($"{first}\n{second}\n\n", storage: storage.Object);

        Assert.That(results.Value.Select(r => r.Saved), Is.EqualTo(new[] { true, false }));
        Assert.Multiple(() =>
        {
            Assert.That(output, Does.Contain("[sačuvano] Datoteka 'prva.pdf' je sačuvana."));
            Assert.That(output, Does.Contain("[nije sačuvano] Datoteka 'druga.pdf' nije sačuvana"));
            Assert.That(output, Does.Contain("Prilozi materijala (1):"));
            Assert.That(output, Does.Not.Contain("- druga.pdf"));
        });
    }

    // Datoteka koja nestane između izbora i slanja ne obara formu: izostavlja se uz poruku,
    // a ostale izabrane datoteke se šalju.
    [Test]
    public async Task RunAsync_FileDisappearsBeforeSending_IsReportedAndOtherFilesAreSent()
    {
        var gone = CreateSourceFile("nestala.pdf", "x");
        var kept = CreateSourceFile("ostala.pdf", "y");

        var (results, output) = await RunFormAsync($"{gone}\n{kept}\n\n", deletedBeforeSending: gone);

        var stored = await _attachments.ListByMaterialAsync(_material.Id);
        Assert.Multiple(() =>
        {
            Assert.That(results.IsSuccess, Is.True, results.Error.Message);
            Assert.That(results.Value.Select(r => r.OriginalFileName), Is.EqualTo(new[] { "ostala.pdf" }));
            Assert.That(output, Does.Contain($"Datoteka '{gone}' ne postoji."));
            Assert.That(stored.Select(a => a.OriginalFileName), Is.EqualTo(new[] { "ostala.pdf" }));
        });
    }

    [Test]
    public async Task RunAsync_OnlySelectedFileDisappearsBeforeSending_NothingIsSent()
    {
        var gone = CreateSourceFile("nestala.pdf", "x");
        var storage = new Mock<IAttachmentFileStorage>(MockBehavior.Strict);

        var (results, output) = await RunFormAsync(
            $"{gone}\n\n", storage: storage.Object, deletedBeforeSending: gone);

        AssertNothingSent(results, "prilog.validacija");
        Assert.Multiple(() =>
        {
            Assert.That(output, Does.Contain($"Datoteka '{gone}' ne postoji."));
            Assert.That(output, Does.Contain("Nije izabrana nijedna datoteka. Ništa nije poslato."));
        });
        storage.VerifyNoOtherCalls();
    }

    /// <summary>
    /// Ulaz forme koji, kada korisnik pritisne Enter na praznom redu (kraj izbora), obriše
    /// zadatu datoteku, kao da je nestala posle izbora, a pre slanja.
    /// </summary>
    private sealed class DeletingAtEndOfSelectionReader : StringReader
    {
        private readonly string? _deletedPath;

        public DeletingAtEndOfSelectionReader(string input, string? deletedPath)
            : base(input) => _deletedPath = deletedPath;

        public override string? ReadLine()
        {
            var line = base.ReadLine();
            if (line is { Length: 0 } && _deletedPath is not null)
                File.Delete(_deletedPath);
            return line;
        }
    }
}
