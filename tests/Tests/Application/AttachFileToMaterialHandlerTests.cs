using System.Text;
using Application.Materials;
using Domain.Materials;
using Infrastructure.Materials;
using Moq;
using NUnit.Framework;

namespace Tests.Application;

/// <summary>
/// ST-009, US-06 (tačke 1 i 2): prilog se vezuje za materijal tek kada je datoteka uspešno
/// sačuvana, a neuspeli prenos ne ostavlja ni zapis bez datoteke ni datoteku bez zapisa.
/// US-05: provera tipa i veličine na serveru. Greške se vraćaju kroz MaterialResult.
/// </summary>
[TestFixture]
public sealed class AttachFileToMaterialHandlerTests
{
    private string _root = null!;
    private InMemoryMaterialRepository _materials = null!;
    private InMemoryMaterialAttachmentRepository _attachments = null!;
    private Material _material = null!;

    [SetUp]
    public async Task SetUp()
    {
        _root = Path.Combine(Path.GetTempPath(), "studium-us06-" + Guid.NewGuid().ToString("N"));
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

    // Dogovorena pravila tima za US-05 (iste vrednosti kao u src/Api/appsettings.json).
    private static readonly AttachmentUploadPolicy Policy = AttachmentUploadPolicy.Create(
        new[] { ".pdf", ".docx", ".pptx", ".xlsx", ".txt", ".png", ".jpg", ".jpeg", ".zip" },
        20L * 1024 * 1024).Value;

    private AttachFileToMaterialHandler CreateHandler(
        IAttachmentFileStorage storage, AttachmentUploadPolicy? policy = null) =>
        new(_materials, _attachments, storage, policy ?? Policy);

    private AttachFileToMaterialCommand Command(string fileName = "skripta.pdf", string contentType = "application/pdf",
        Stream? content = null) =>
        new(_material.Id, fileName, contentType, content ?? Content("sadrzaj"));

    private static MemoryStream Content(string text) => new(Encoding.UTF8.GetBytes(text));

    private static Mock<IAttachmentFileStorage> StorageThatSaves()
    {
        var storage = new Mock<IAttachmentFileStorage>();
        storage
            .Setup(s => s.SaveAsync(It.IsAny<Stream>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(MaterialResult<string>.Success(Guid.NewGuid().ToString("N")));
        storage
            .Setup(s => s.DeleteAsync(It.IsAny<string>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(MaterialResult<bool>.Success(true));
        return storage;
    }

    private static Mock<IMaterialAttachmentRepository> RecordWriteFails(string code, string message)
    {
        var attachments = new Mock<IMaterialAttachmentRepository>();
        attachments
            .Setup(a => a.AddAsync(It.IsAny<MaterialAttachment>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(MaterialResult<Unit>.Failure(code, message, new Unit()));
        return attachments;
    }

    // Pozitivno ponašanje

    [Test]
    public async Task HandleAsync_SavedFile_IsBoundToMaterialWithStorageKeyAndMetadata()
    {
        var storage = new LocalDiskAttachmentFileStorage(_root);
        var handler = CreateHandler(storage);

        var result = await handler.HandleAsync(Command(fileName: " skripta.pdf "));

        var stored = await _attachments.ListByMaterialAsync(_material.Id);
        Assert.That(result.IsSuccess, Is.True);
        Assert.That(stored, Has.Count.EqualTo(1));
        var attachment = stored[0];
        var opened = await storage.OpenReadAsync(attachment.StorageKey);
        Assert.That(opened.IsSuccess, Is.True);
        await using var saved = opened.Value;
        using var reader = new StreamReader(saved);
        Assert.Multiple(() =>
        {
            Assert.That(attachment.Id, Is.EqualTo(result.Value));
            Assert.That(attachment.MaterialId, Is.EqualTo(_material.Id));
            Assert.That(attachment.OriginalFileName, Is.EqualTo("skripta.pdf"));
            Assert.That(attachment.ContentType, Is.EqualTo("application/pdf"));
            Assert.That(attachment.SizeInBytes, Is.EqualTo(7));
            Assert.That(reader.ReadToEnd(), Is.EqualTo("sadrzaj"));
        });
    }

    [Test]
    public async Task HandleAsync_Success_DoesNotDeleteSavedFile()
    {
        var storage = StorageThatSaves();
        var handler = CreateHandler(storage.Object);

        var result = await handler.HandleAsync(Command());

        Assert.That(result.IsSuccess, Is.True);
        storage.Verify(s => s.DeleteAsync(It.IsAny<string>(), It.IsAny<CancellationToken>()), Times.Never);
    }

    [Test]
    public async Task HandleAsync_AllowedTypeWithUpperCaseExtension_IsSaved()
    {
        var handler = CreateHandler(new LocalDiskAttachmentFileStorage(_root));

        var result = await handler.HandleAsync(Command(fileName: "SKRIPTA.PDF"));

        Assert.Multiple(() =>
        {
            Assert.That(result.IsSuccess, Is.True);
            Assert.That(result.Value, Is.Not.EqualTo(Guid.Empty));
        });
    }

    // Negativno ponašanje: skladište (US-06, tačka 1)

    [Test]
    public async Task HandleAsync_StorageFails_NoAttachmentIsBoundAndStorageErrorIsReturned()
    {
        var storage = new Mock<IAttachmentFileStorage>();
        storage
            .Setup(s => s.SaveAsync(It.IsAny<Stream>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(MaterialResult<string>.Failure(
                "prilog.cuvanje_neuspesno", "Sadržaj priloga nije sačuvan.", string.Empty));
        var handler = CreateHandler(storage.Object);

        var result = await handler.HandleAsync(Command());

        var stored = await _attachments.ListByMaterialAsync(_material.Id);
        Assert.Multiple(() =>
        {
            Assert.That(result.IsFailure, Is.True);
            Assert.That(result.Error.Code, Is.EqualTo("prilog.cuvanje_neuspesno"));
            Assert.That(result.Value, Is.EqualTo(Guid.Empty));
            Assert.That(stored, Is.Empty);
        });
        storage.Verify(s => s.DeleteAsync(It.IsAny<string>(), It.IsAny<CancellationToken>()), Times.Never);
    }

    [Test]
    public async Task HandleAsync_ContentFailsWhileReading_NoAttachmentAndNoFileLeft()
    {
        var handler = CreateHandler(new LocalDiskAttachmentFileStorage(_root));

        var result = await handler.HandleAsync(Command(content: new FailingStream()));

        var stored = await _attachments.ListByMaterialAsync(_material.Id);
        Assert.Multiple(() =>
        {
            Assert.That(result.IsFailure, Is.True);
            Assert.That(result.Error.Code, Is.EqualTo("prilog.cuvanje_neuspesno"));
            Assert.That(stored, Is.Empty);
            Assert.That(Directory.GetFiles(_root), Is.Empty);
        });
    }

    [Test]
    public async Task HandleAsync_UnknownMaterial_ReturnsNotFoundAndDoesNotSaveFile()
    {
        var storage = new Mock<IAttachmentFileStorage>(MockBehavior.Strict);
        var handler = CreateHandler(storage.Object);
        var unknownMaterialId = Guid.NewGuid();

        var result = await handler.HandleAsync(new AttachFileToMaterialCommand(
            unknownMaterialId, "skripta.pdf", "application/pdf", Content("sadrzaj")));

        var stored = await _attachments.ListByMaterialAsync(unknownMaterialId);
        Assert.Multiple(() =>
        {
            Assert.That(result.IsFailure, Is.True);
            Assert.That(result.Error.Code, Is.EqualTo("materijal.nije_pronadjen"));
            Assert.That(result.Error.Message, Is.EqualTo("Materijal ne postoji."));
            Assert.That(stored, Is.Empty);
        });
        storage.VerifyNoOtherCalls();
    }

    // Negativno ponašanje: validacija pre čuvanja

    [TestCase("")]
    [TestCase("   ")]
    public async Task HandleAsync_BlankFileName_FailsBeforeSavingFile(string fileName)
    {
        var storage = new Mock<IAttachmentFileStorage>(MockBehavior.Strict);
        var handler = CreateHandler(storage.Object);

        var result = await handler.HandleAsync(Command(fileName: fileName));

        var stored = await _attachments.ListByMaterialAsync(_material.Id);
        Assert.Multiple(() =>
        {
            Assert.That(result.IsFailure, Is.True);
            Assert.That(result.Error.Code, Is.EqualTo("prilog.validacija"));
            Assert.That(result.Error.Message, Is.EqualTo("Izvorni naziv priloga je obavezan."));
            Assert.That(stored, Is.Empty);
        });
        storage.VerifyNoOtherCalls();
    }

    [Test]
    public async Task HandleAsync_BlankContentType_FailsBeforeSavingFile()
    {
        var storage = new Mock<IAttachmentFileStorage>(MockBehavior.Strict);
        var handler = CreateHandler(storage.Object);

        var result = await handler.HandleAsync(Command(contentType: " "));

        Assert.Multiple(() =>
        {
            Assert.That(result.IsFailure, Is.True);
            Assert.That(result.Error.Code, Is.EqualTo("prilog.validacija"));
            Assert.That(result.Error.Message, Is.EqualTo("Tip priloga je obavezan."));
        });
        storage.VerifyNoOtherCalls();
    }

    // US-06, tačka 2: neuspeli prenos ne ostavlja zapis bez datoteke ni datoteku bez zapisa.

    [Test]
    public async Task HandleAsync_RecordWriteFails_SavedFileIsDeletedAndErrorReported()
    {
        var storage = new LocalDiskAttachmentFileStorage(_root);
        var attachments = RecordWriteFails("prilog.duplikat", "Prilog sa identifikatorom 'x' već postoji.");
        var handler = new AttachFileToMaterialHandler(_materials, attachments.Object, storage, Policy);

        var result = await handler.HandleAsync(Command());

        Assert.Multiple(() =>
        {
            Assert.That(result.IsFailure, Is.True);
            Assert.That(result.Error.Code, Is.EqualTo("prilog.duplikat"));
            Assert.That(result.Error.Message, Does.Contain("već postoji"));
            Assert.That(Directory.GetFiles(_root), Is.Empty);
        });
    }

    [Test]
    public async Task HandleAsync_CancelledAfterFileIsSaved_FileIsDeletedAndNoRecordLeft()
    {
        using var cts = new CancellationTokenSource();
        var storage = new CancelAfterSaveStorage(new LocalDiskAttachmentFileStorage(_root), cts);
        var handler = CreateHandler(storage);

        var result = await handler.HandleAsync(Command(), cts.Token);

        var stored = await _attachments.ListByMaterialAsync(_material.Id);
        Assert.Multiple(() =>
        {
            Assert.That(storage.Saved, Is.True, "Datoteka je morala biti sačuvana pre otkazivanja.");
            Assert.That(result.IsFailure, Is.True);
            Assert.That(result.Error.Code, Is.EqualTo("zahtev.otkazan"));
            Assert.That(stored, Is.Empty);
            Assert.That(Directory.GetFiles(_root), Is.Empty);
        });
    }

    [Test]
    public async Task HandleAsync_RecordWriteAndCleanupFail_OriginalErrorIsReported()
    {
        var storage = StorageThatSaves();
        storage
            .Setup(s => s.DeleteAsync(It.IsAny<string>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(MaterialResult<bool>.Failure("prilog.cuvanje_neuspesno", "Sadržaj priloga nije obrisan.", false));
        var attachments = RecordWriteFails("prilog.duplikat", "Upis zapisa nije uspeo.");
        var handler = new AttachFileToMaterialHandler(_materials, attachments.Object, storage.Object, Policy);

        var result = await handler.HandleAsync(Command());

        Assert.Multiple(() =>
        {
            Assert.That(result.Error.Code, Is.EqualTo("prilog.duplikat"));
            Assert.That(result.Error.Message, Is.EqualTo("Upis zapisa nije uspeo."));
        });
        storage.Verify(s => s.DeleteAsync(It.IsAny<string>(), CancellationToken.None), Times.Once);
    }

    // Granično ponašanje: otkazivanje i veličina

    [Test]
    public async Task HandleAsync_CancelledBeforeStart_ReturnsCancelledAndSavesNothing()
    {
        var storage = new Mock<IAttachmentFileStorage>(MockBehavior.Strict);
        var handler = CreateHandler(storage.Object);

        var result = await handler.HandleAsync(Command(), new CancellationToken(canceled: true));

        Assert.Multiple(() =>
        {
            Assert.That(result.IsFailure, Is.True);
            Assert.That(result.Error.Code, Is.EqualTo("zahtev.otkazan"));
        });
        storage.VerifyNoOtherCalls();
    }

    [Test]
    public async Task HandleAsync_NonSeekableContent_SizeIsMeasuredFromSavedBytes()
    {
        var handler = CreateHandler(new LocalDiskAttachmentFileStorage(_root));

        var result = await handler.HandleAsync(Command(
            fileName: "slika.png", contentType: "image/png", content: new NonSeekableStream(new byte[100_000])));

        var stored = await _attachments.ListByMaterialAsync(_material.Id);
        Assert.Multiple(() =>
        {
            Assert.That(result.IsSuccess, Is.True);
            Assert.That(stored.Single().SizeInBytes, Is.EqualTo(100_000));
        });
    }

    [Test]
    public async Task HandleAsync_NonSeekableContentExactlyAtLimit_IsSaved()
    {
        var handler = CreateHandler(new LocalDiskAttachmentFileStorage(_root), SmallLimitPolicy(maxBytes: 1000));

        var result = await handler.HandleAsync(Command(content: new NonSeekableStream(new byte[1000])));

        var stored = await _attachments.ListByMaterialAsync(_material.Id);
        Assert.Multiple(() =>
        {
            Assert.That(result.IsSuccess, Is.True);
            Assert.That(stored.Single().SizeInBytes, Is.EqualTo(1000));
        });
    }

    // US-05, tačka 2: provera tipa i veličine na serveru.

    [TestCase("program.exe")]
    [TestCase("skripta.pdf.exe")]
    [TestCase("bez-ekstenzije")]
    public async Task HandleAsync_NotAllowedType_RejectedBeforeSavingFile(string fileName)
    {
        var storage = new Mock<IAttachmentFileStorage>(MockBehavior.Strict);
        var handler = CreateHandler(storage.Object);

        var result = await handler.HandleAsync(Command(fileName: fileName, contentType: "application/octet-stream"));

        var stored = await _attachments.ListByMaterialAsync(_material.Id);
        Assert.Multiple(() =>
        {
            Assert.That(result.IsFailure, Is.True);
            Assert.That(result.Error.Code, Is.EqualTo("prilog.tip_nije_dozvoljen"));
            Assert.That(result.Error.Message, Does.StartWith($"Datoteka '{fileName}' nije priložena"));
            Assert.That(stored, Is.Empty);
        });
        storage.VerifyNoOtherCalls();
    }

    [Test]
    public async Task HandleAsync_TooLargeSeekableContent_RejectedBeforeSavingFile()
    {
        var storage = new Mock<IAttachmentFileStorage>(MockBehavior.Strict);
        var handler = CreateHandler(storage.Object, SmallLimitPolicy(maxBytes: 10));

        var result = await handler.HandleAsync(Command(content: new MemoryStream(new byte[11])));

        Assert.Multiple(() =>
        {
            Assert.That(result.IsFailure, Is.True);
            Assert.That(result.Error.Code, Is.EqualTo("prilog.prevelik"));
        });
        storage.VerifyNoOtherCalls();
    }

    [Test]
    public async Task HandleAsync_TooLargeNonSeekableContent_RejectedAndNothingLeft()
    {
        var handler = CreateHandler(new LocalDiskAttachmentFileStorage(_root), SmallLimitPolicy(maxBytes: 1000));

        var result = await handler.HandleAsync(Command(content: new NonSeekableStream(new byte[1001])));

        var stored = await _attachments.ListByMaterialAsync(_material.Id);
        Assert.Multiple(() =>
        {
            Assert.That(result.IsFailure, Is.True);
            Assert.That(result.Error.Code, Is.EqualTo("prilog.prevelik"));
            Assert.That(stored, Is.Empty);
            Assert.That(Directory.GetFiles(_root), Is.Empty, "Na disku ne sme ostati ni privremena ni skraćena datoteka.");
        });
    }

    // US-05, tačka 3: jasna poruka o grešci pri odbijenoj datoteci.

    [Test]
    public async Task HandleAsync_NotAllowedType_MessageNamesFileAndListsAllowedTypes()
    {
        var handler = CreateHandler(new Mock<IAttachmentFileStorage>(MockBehavior.Strict).Object);

        var result = await handler.HandleAsync(Command(fileName: " program.exe ", contentType: "application/octet-stream",
            content: Content("x")));

        Assert.That(result.Error.Message, Is.EqualTo(
            "Datoteka 'program.exe' nije priložena: tip datoteke nije dozvoljen. " +
            "Dozvoljeni tipovi: .docx, .jpeg, .jpg, .pdf, .png, .pptx, .txt, .xlsx, .zip."));
    }

    [Test]
    public async Task HandleAsync_TooLargeSeekableContent_MessageNamesFileAndReadableLimit()
    {
        var handler = CreateHandler(new Mock<IAttachmentFileStorage>(MockBehavior.Strict).Object);
        var tooLarge = new MemoryStream(new byte[20 * 1024 * 1024 + 1]);

        var result = await handler.HandleAsync(Command(fileName: "velika.pdf", content: tooLarge));

        Assert.Multiple(() =>
        {
            Assert.That(result.Error.Message, Is.EqualTo("Datoteka 'velika.pdf' nije priložena: veća je od dozvoljenih 20 MB."));
            Assert.That(result.Error.Message, Does.Not.Contain("bajt"));
        });
    }

    [Test]
    public async Task HandleAsync_TooLargeNonSeekableContent_MessageIsSameAsForKnownSize()
    {
        var handler = CreateHandler(new LocalDiskAttachmentFileStorage(_root), SmallLimitPolicy(maxBytes: 1024));

        var result = await handler.HandleAsync(Command(fileName: "velika.pdf", content: new NonSeekableStream(new byte[2048])));

        Assert.That(result.Error.Message, Is.EqualTo("Datoteka 'velika.pdf' nije priložena: veća je od dozvoljenih 1 KB."));
    }

    private static AttachmentUploadPolicy SmallLimitPolicy(long maxBytes) =>
        AttachmentUploadPolicy.Create(new[] { ".pdf" }, maxBytes).Value;

    /// <summary>Skladište koje otkaže zahtev odmah posle uspešnog čuvanja.</summary>
    private sealed class CancelAfterSaveStorage : IAttachmentFileStorage
    {
        private readonly IAttachmentFileStorage _inner;
        private readonly CancellationTokenSource _cts;

        public CancelAfterSaveStorage(IAttachmentFileStorage inner, CancellationTokenSource cts)
        {
            _inner = inner;
            _cts = cts;
        }

        public bool Saved { get; private set; }

        public async Task<MaterialResult<string>> SaveAsync(Stream content, CancellationToken cancellationToken = default)
        {
            var saved = await _inner.SaveAsync(content, cancellationToken);
            Saved = saved.IsSuccess;
            _cts.Cancel();
            return saved;
        }

        public Task<MaterialResult<Stream>> OpenReadAsync(string storageKey, CancellationToken cancellationToken = default) =>
            _inner.OpenReadAsync(storageKey, cancellationToken);

        public Task<MaterialResult<bool>> DeleteAsync(string storageKey, CancellationToken cancellationToken = default) =>
            _inner.DeleteAsync(storageKey, cancellationToken);
    }

    /// <summary>Tok koji pukne posle prvog dela sadržaja (prekinut prenos, kao što radi .NET).</summary>
    private sealed class FailingStream : MemoryStream
    {
        private bool _first = true;

        public FailingStream() : base(new byte[1024]) { }

        public override ValueTask<int> ReadAsync(Memory<byte> buffer, CancellationToken cancellationToken = default)
        {
            if (!_first)
                throw new IOException("Prenos je prekinut.");
            _first = false;
            return base.ReadAsync(buffer[..Math.Min(buffer.Length, 10)], cancellationToken);
        }

        public override Task<int> ReadAsync(byte[] buffer, int offset, int count, CancellationToken cancellationToken) =>
            ReadAsync(buffer.AsMemory(offset, count), cancellationToken).AsTask();
    }

    /// <summary>Tok bez poznate dužine, kao telo HTTP zahteva.</summary>
    private sealed class NonSeekableStream : MemoryStream
    {
        public NonSeekableStream(byte[] bytes) : base(bytes) { }
        public override bool CanSeek => false;
        public override long Length => throw new NotSupportedException();
    }
}
