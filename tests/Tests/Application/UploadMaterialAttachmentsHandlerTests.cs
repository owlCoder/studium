using System.Text;
using Application.Materials;
using Domain.Materials;
using Infrastructure.Materials;
using Moq;
using NUnit.Framework;

namespace Tests.Application;

/// <summary>
/// ST-009, US-04 (tačka 3): otpremanje jedne ili više datoteka u materijal.
/// </summary>
[TestFixture]
public sealed class UploadMaterialAttachmentsHandlerTests
{
    private static readonly Guid TeacherId = Guid.NewGuid();
    private static readonly Guid OtherUserId = Guid.NewGuid();

    // Ista pravila kao u src/Api/appsettings.json (ADR-0002).
    private static readonly AttachmentUploadPolicy Policy = AttachmentUploadPolicy.Create(
        new[] { ".pdf", ".docx", ".pptx", ".xlsx", ".txt", ".png", ".jpg", ".jpeg", ".zip" },
        20L * 1024 * 1024).Value;

    private string _root = null!;
    private InMemoryMaterialRepository _materials = null!;
    private InMemoryMaterialAttachmentRepository _attachments = null!;
    private Material _material = null!;

    [SetUp]
    public async Task SetUp()
    {
        _root = Path.Combine(Path.GetTempPath(), "studium-us04-upload-" + Guid.NewGuid().ToString("N"));
        _materials = new InMemoryMaterialRepository();
        _attachments = new InMemoryMaterialAttachmentRepository();
        _material = new Material(Guid.NewGuid(), Guid.NewGuid(), "Predavanje 1", string.Empty);
        await _materials.AddAsync(_material);
    }

    [TearDown]
    public void TearDown()
    {
        if (Directory.Exists(_root))
            Directory.Delete(_root, recursive: true);
    }

    private UploadMaterialAttachmentsHandler CreateHandler(
        IAttachmentFileStorage? storage = null,
        AttachmentUploadPolicy? policy = null)
    {
        storage ??= new LocalDiskAttachmentFileStorage(_root);
        policy ??= Policy;
        var staff = new InMemoryOfferingStaffChecker(new[] { (TeacherId, _material.CourseOfferingId) });
        var attachFile = new AttachFileToMaterialHandler(_materials, _attachments, storage, policy);
        return new UploadMaterialAttachmentsHandler(_materials, _attachments, staff, policy, attachFile);
    }

    private static UploadedFile File(string name, string text, string contentType = "application/pdf")
    {
        var bytes = Encoding.UTF8.GetBytes(text);
        return new UploadedFile(name, contentType, bytes.Length, () => new MemoryStream(bytes));
    }

    private UploadMaterialAttachmentsCommand Command(Guid userId, params UploadedFile[] files) =>
        new(userId, _material.Id, files);

    private string[] StoredFiles() =>
        Directory.Exists(_root) ? Directory.GetFiles(_root) : Array.Empty<string>();

    // Neuspeh celog zahteva sa očekivanim kodom; tada se ne vraća nijedan rezultat po datoteci.
    private static void AssertFailure(
        MaterialResult<IReadOnlyList<AttachmentUploadResult>> result, string expectedCode)
    {
        Assert.That(result.IsFailure, Is.True, $"Očekivan neuspeh sa kodom '{expectedCode}'.");
        Assert.That(result.Error.Code, Is.EqualTo(expectedCode));
        Assert.That(result.Value, Is.Empty);
    }

    // Pozitivno ponašanje

    [Test]
    public async Task HandleAsync_OneFile_IsSavedAndReturnedWithMetadata()
    {
        var handler = CreateHandler();

        var result = await handler.HandleAsync(Command(TeacherId, File("skripta.pdf", "sadrzaj")));

        Assert.That(result.IsSuccess, Is.True, result.Error.Message);
        Assert.That(result.Value, Has.Count.EqualTo(1));
        Assert.Multiple(() =>
        {
            Assert.That(result.Value[0].Saved, Is.True);
            Assert.That(result.Value[0].Attachment.OriginalFileName, Is.EqualTo("skripta.pdf"));
            Assert.That(result.Value[0].Attachment.ContentType, Is.EqualTo("application/pdf"));
            Assert.That(result.Value[0].Attachment.SizeInBytes, Is.EqualTo(Encoding.UTF8.GetByteCount("sadrzaj")));
        });
        var stored = await _attachments.ListByMaterialAsync(_material.Id);
        Assert.That(stored.Select(a => a.Id), Is.EquivalentTo(new[] { result.Value[0].Attachment.Id }));
        Assert.That(StoredFiles(), Has.Length.EqualTo(1));
    }

    [Test]
    public async Task HandleAsync_SeveralFiles_AreAllSavedInSentOrder()
    {
        var handler = CreateHandler();

        var result = await handler.HandleAsync(Command(
            TeacherId,
            File("1-uvod.pdf", "a"),
            File("2-vezbe.docx", "bb", "application/vnd.openxmlformats-officedocument.wordprocessingml.document"),
            File("3-slika.png", "ccc", "image/png")));

        Assert.That(result.IsSuccess, Is.True, result.Error.Message);
        Assert.That(result.Value.Select(a => a.OriginalFileName),
            Is.EqualTo(new[] { "1-uvod.pdf", "2-vezbe.docx", "3-slika.png" }));
        Assert.That(result.Value.Select(a => a.Attachment.SizeInBytes), Is.EqualTo(new long[] { 1, 2, 3 }));
        Assert.That(await _attachments.ListByMaterialAsync(_material.Id), Has.Count.EqualTo(3));
        Assert.That(StoredFiles(), Has.Length.EqualTo(3));
    }

    [Test]
    public async Task HandleAsync_SavedContent_CanBeReadBackFromStorage()
    {
        var storage = new LocalDiskAttachmentFileStorage(_root);
        var handler = CreateHandler(storage);

        var result = await handler.HandleAsync(Command(TeacherId, File("a.txt", "tekst priloga", "text/plain")));

        Assert.That(result.IsSuccess, Is.True, result.Error.Message);
        var stored = (await _attachments.ListByMaterialAsync(_material.Id))
            .Single(a => a.Id == result.Value[0].Attachment.Id);
        await using var stream = (await storage.OpenReadAsync(stored.StorageKey)).Value;
        using var reader = new StreamReader(stream);
        Assert.That(await reader.ReadToEndAsync(), Is.EqualTo("tekst priloga"));
    }

    // Granično ponašanje

    [Test]
    public async Task HandleAsync_FileExactlyAtMaxSize_IsSaved()
    {
        var policy = AttachmentUploadPolicy.Create(new[] { ".pdf" }, 10).Value;
        var handler = CreateHandler(policy: policy);

        var result = await handler.HandleAsync(Command(TeacherId, File("granica.pdf", "0123456789")));

        Assert.That(result.IsSuccess, Is.True, result.Error.Message);
        Assert.That(result.Value, Has.Count.EqualTo(1));
        Assert.That(result.Value[0].Attachment.SizeInBytes, Is.EqualTo(10));
    }

    [Test]
    public async Task HandleAsync_TwoFilesWithSameName_AreBothSaved()
    {
        var handler = CreateHandler();

        var result = await handler.HandleAsync(Command(
            TeacherId, File("isti.pdf", "prva"), File("isti.pdf", "druga")));

        Assert.That(result.IsSuccess, Is.True, result.Error.Message);
        Assert.That(result.Value, Has.Count.EqualTo(2));
        Assert.That(result.Value[0].Attachment.Id, Is.Not.EqualTo(result.Value[1].Attachment.Id));
    }

    // Negativno ponašanje: pristup

    [Test]
    public async Task HandleAsync_UnknownMaterial_ReturnsNotFoundAndSavesNothing()
    {
        var handler = CreateHandler();

        var result = await handler.HandleAsync(
            new UploadMaterialAttachmentsCommand(TeacherId, Guid.NewGuid(), new[] { File("a.pdf", "x") }));

        AssertFailure(result, "materijal.nije_pronadjen");
        Assert.That(StoredFiles(), Is.Empty);
    }

    [Test]
    public async Task HandleAsync_UserNotStaffOfOffering_IsDeniedAndSavesNothing()
    {
        var handler = CreateHandler();

        var result = await handler.HandleAsync(Command(OtherUserId, File("a.pdf", "x")));

        AssertFailure(result, "materijal.pristup_odbijen");
        Assert.That(result.Error.Message,
            Is.EqualTo("Samo nastavno osoblje izvođenja može prilagati datoteke materijalu."));
        Assert.That(await _attachments.ListByMaterialAsync(_material.Id), Is.Empty);
        Assert.That(StoredFiles(), Is.Empty);
    }

    [Test]
    public async Task HandleAsync_StaffOfAnotherOffering_IsDenied()
    {
        var otherMaterial = new Material(Guid.NewGuid(), Guid.NewGuid(), "Tudji materijal", string.Empty);
        await _materials.AddAsync(otherMaterial);
        var handler = CreateHandler();

        var result = await handler.HandleAsync(new UploadMaterialAttachmentsCommand(
            TeacherId, otherMaterial.Id, new[] { File("a.pdf", "x") }));

        AssertFailure(result, "materijal.pristup_odbijen");
        Assert.That(await _attachments.ListByMaterialAsync(otherMaterial.Id), Is.Empty);
    }

    [Test]
    public async Task HandleAsync_EmptyUserId_IsDenied()
    {
        var handler = CreateHandler();

        var result = await handler.HandleAsync(Command(Guid.Empty, File("a.pdf", "x")));

        AssertFailure(result, "materijal.pristup_odbijen");
    }

    [Test]
    public async Task HandleAsync_NotStaffAndNoFiles_ReportsDeniedBeforeValidation()
    {
        var handler = CreateHandler();

        var result = await handler.HandleAsync(Command(OtherUserId));

        AssertFailure(result, "materijal.pristup_odbijen");
    }

    // Negativno ponašanje: datoteke

    [Test]
    public async Task HandleAsync_NoFiles_ReturnsValidationFailure()
    {
        var handler = CreateHandler();

        var result = await handler.HandleAsync(Command(TeacherId));

        AssertFailure(result, "prilog.validacija");
        Assert.That(result.Error.Message, Is.EqualTo("Potrebno je poslati bar jednu datoteku."));
    }

    [Test]
    public async Task HandleAsync_SecondFileHasUnsupportedType_NoFileIsSaved()
    {
        var handler = CreateHandler();

        var result = await handler.HandleAsync(Command(
            TeacherId, File("dobra.pdf", "x"), File("program.exe", "y")));

        AssertFailure(result, "prilog.tip_nije_dozvoljen");
        Assert.That(result.Error.Message,
            Does.StartWith("Datoteka 'program.exe' nije priložena: tip datoteke nije dozvoljen."));
        Assert.That(await _attachments.ListByMaterialAsync(_material.Id), Is.Empty);
        Assert.That(StoredFiles(), Is.Empty);
    }

    [Test]
    public async Task HandleAsync_FileLargerThanMax_NoFileIsSaved()
    {
        var policy = AttachmentUploadPolicy.Create(new[] { ".pdf" }, 10).Value;
        var handler = CreateHandler(policy: policy);

        var result = await handler.HandleAsync(Command(
            TeacherId, File("mala.pdf", "1"), File("velika.pdf", "01234567890")));

        AssertFailure(result, "prilog.prevelik");
        Assert.That(result.Error.Message,
            Is.EqualTo("Datoteka 'velika.pdf' nije priložena: veća je od dozvoljenih 10 B."));
        Assert.That(await _attachments.ListByMaterialAsync(_material.Id), Is.Empty);
        Assert.That(StoredFiles(), Is.Empty);
    }

    [TestCase("")]
    [TestCase("   ")]
    public async Task HandleAsync_FileWithoutName_NoFileIsSaved(string name)
    {
        var handler = CreateHandler();

        var result = await handler.HandleAsync(Command(TeacherId, File("a.pdf", "x"), File(name, "y")));

        AssertFailure(result, "prilog.validacija");
        Assert.That(result.Error.Message, Is.EqualTo("Izvorni naziv priloga je obavezan."));
        Assert.That(await _attachments.ListByMaterialAsync(_material.Id), Is.Empty);
    }

    [Test]
    public async Task HandleAsync_FileWithoutContentType_NoFileIsSaved()
    {
        var handler = CreateHandler();

        var result = await handler.HandleAsync(Command(TeacherId, File("a.pdf", "x", contentType: " ")));

        AssertFailure(result, "prilog.validacija");
        Assert.That(result.Error.Message, Is.EqualTo("Tip priloga 'a.pdf' je obavezan."));
        Assert.That(await _attachments.ListByMaterialAsync(_material.Id), Is.Empty);
    }

    // US-06, tačka 4: od dve datoteke druga ne uspe, prijavljena je samo prva.
    [Test]
    public async Task HandleAsync_StorageFailsOnSecondFile_OnlyFirstIsReportedAsSaved()
    {
        var real = new LocalDiskAttachmentFileStorage(_root);
        var storage = new Mock<IAttachmentFileStorage>();
        var calls = 0;
        storage
            .Setup(s => s.SaveAsync(It.IsAny<Stream>(), It.IsAny<CancellationToken>()))
            .Returns<Stream, CancellationToken>((stream, ct) =>
                ++calls == 1 ? real.SaveAsync(stream, ct) : Task.FromResult(MaterialResult<string>.Failure("prilog.cuvanje_neuspesno", "Disk je pun.", string.Empty)));
        var handler = CreateHandler(storage.Object);

        var result = await handler.HandleAsync(
            Command(TeacherId, File("prva.pdf", "1"), File("druga.pdf", "2")));

        Assert.That(result.IsSuccess, Is.True, result.Error.Message);
        var files = result.Value;
        var stored = await _attachments.ListByMaterialAsync(_material.Id);
        Assert.Multiple(() =>
        {
            Assert.That(files.Select(r => r.OriginalFileName), Is.EqualTo(new[] { "prva.pdf", "druga.pdf" }));
            Assert.That(files.Select(r => r.Saved), Is.EqualTo(new[] { true, false }));
            Assert.That(files[0].Message, Is.EqualTo("Datoteka 'prva.pdf' je sačuvana."));
            Assert.That(files[1].Message,
                Is.EqualTo("Datoteka 'druga.pdf' nije sačuvana: greška pri čuvanju. Pokušajte ponovo."));
            Assert.That(files[1].Attachment.Id, Is.EqualTo(Guid.Empty));
            Assert.That(files[1].Attachment.OriginalFileName, Is.Empty);
            Assert.That(files[1].Attachment.ContentType, Is.Empty);
            Assert.That(files[1].Attachment.SizeInBytes, Is.Zero);
            Assert.That(stored.Select(a => a.OriginalFileName), Is.EqualTo(new[] { "prva.pdf" }));
            Assert.That(stored.Single().Id, Is.EqualTo(files[0].Attachment.Id));
            Assert.That(StoredFiles(), Has.Length.EqualTo(1));
        });
    }
}
