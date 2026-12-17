using System.Text;
using Application.Materials;
using Infrastructure.Materials;
using NUnit.Framework;

namespace Tests.Infrastructure;

[TestFixture]
public sealed class LocalDiskAttachmentFileStorageTests
{
    private string _root = null!;

    [SetUp]
    public void SetUp()
    {
        _root = Path.Combine(Path.GetTempPath(), "studium-attachments-tests", Guid.NewGuid().ToString("N"));
    }

    [TearDown]
    public void TearDown()
    {
        if (Directory.Exists(_root))
        {
            Directory.Delete(_root, recursive: true);
        }
    }

    // Pozitivno ponašanje

    [Test]
    public async Task SaveAsync_ThenOpenReadAsync_ReturnsSameContent()
    {
        var storage = new LocalDiskAttachmentFileStorage(_root);
        var bytes = Encoding.UTF8.GetBytes("Predavanje 1 - uvod");

        var saved = await storage.SaveAsync(new MemoryStream(bytes));
        Assert.That(saved.IsSuccess, Is.True);
        var opened = await storage.OpenReadAsync(saved.Value);
        Assert.That(opened.IsSuccess, Is.True);
        await using var stream = opened.Value;

        using var copy = new MemoryStream();
        await stream.CopyToAsync(copy);
        Assert.That(copy.ToArray(), Is.EqualTo(bytes));
    }

    [Test]
    public async Task SaveAsync_SameContentTwice_ReturnsDifferentKeys()
    {
        var storage = new LocalDiskAttachmentFileStorage(_root);

        var first = await storage.SaveAsync(new MemoryStream(new byte[] { 1, 2, 3 }));
        var second = await storage.SaveAsync(new MemoryStream(new byte[] { 1, 2, 3 }));

        Assert.That(first.IsSuccess && second.IsSuccess, Is.True);
        Assert.That(first.Value, Is.Not.EqualTo(second.Value));
        Assert.That(Directory.GetFiles(_root), Has.Length.EqualTo(2));
    }

    [Test]
    public async Task SaveAsync_CreatesMissingRootDirectory()
    {
        var storage = new LocalDiskAttachmentFileStorage(_root);
        Assert.That(Directory.Exists(_root), Is.False, "Konstruktor ne sme da dira disk.");

        var saved = await storage.SaveAsync(new MemoryStream(new byte[] { 1 }));

        Assert.Multiple(() =>
        {
            Assert.That(saved.IsSuccess, Is.True);
            Assert.That(Directory.Exists(_root), Is.True);
        });
    }

    // Granično ponašanje

    [Test]
    public async Task SaveAsync_EmptyStream_IsStoredAsEmptyFile()
    {
        var storage = new LocalDiskAttachmentFileStorage(_root);

        var saved = await storage.SaveAsync(new MemoryStream());
        var opened = await storage.OpenReadAsync(saved.Value);
        await using var stream = opened.Value;

        Assert.That(opened.IsSuccess, Is.True);
        Assert.That(stream.Length, Is.EqualTo(0));
    }

    [Test]
    public async Task SaveAsync_StreamNotAtStart_StoresRemainingContent()
    {
        var storage = new LocalDiskAttachmentFileStorage(_root);
        var source = new MemoryStream(new byte[] { 9, 8, 7, 6 }) { Position = 2 };

        var saved = await storage.SaveAsync(source);
        await using var stream = (await storage.OpenReadAsync(saved.Value)).Value;

        Assert.That(stream.Length, Is.EqualTo(2));
    }

    // Negativno ponašanje

    // Nezadat koren ne obara konstruktor, nego svaka operacija vraća neuspeh (ADR-0005).
    [TestCase(null)]
    [TestCase("")]
    [TestCase("   ")]
    public async Task WithoutRootPath_OperationsReturnFailure(string? rootPath)
    {
        var storage = new LocalDiskAttachmentFileStorage(rootPath!);

        var saved = await storage.SaveAsync(new MemoryStream(new byte[] { 1 }));
        var opened = await storage.OpenReadAsync(Guid.NewGuid().ToString("N"));
        var deleted = await storage.DeleteAsync(Guid.NewGuid().ToString("N"));

        Assert.Multiple(() =>
        {
            Assert.That(saved.Error.Code, Is.EqualTo("prilog.cuvanje_neuspesno"));
            Assert.That(opened.Error.Code, Is.EqualTo("prilog.citanje_neuspesno"));
            Assert.That(opened.Value, Is.SameAs(Stream.Null));
            Assert.That(deleted.Error.Code, Is.EqualTo("prilog.cuvanje_neuspesno"));
        });
    }

    [Test]
    public async Task SaveAsync_WhenReadingSourceFails_ReturnsFailureAndLeavesNoFileBehind()
    {
        var storage = new LocalDiskAttachmentFileStorage(_root);

        var saved = await storage.SaveAsync(new FailingStream(bytesBeforeFailure: 10));

        Assert.Multiple(() =>
        {
            Assert.That(saved.IsFailure, Is.True);
            Assert.That(saved.Error.Code, Is.EqualTo("prilog.cuvanje_neuspesno"));
            Assert.That(saved.Value, Is.Empty);
            Assert.That(Directory.GetFiles(_root), Is.Empty);
        });
    }

    [Test]
    public async Task SaveAsync_FailureMessage_DoesNotRevealDiskPathOrExceptionText()
    {
        var storage = new LocalDiskAttachmentFileStorage(_root);

        var saved = await storage.SaveAsync(new FailingStream(bytesBeforeFailure: 10));

        Assert.Multiple(() =>
        {
            Assert.That(saved.Error.Message, Is.EqualTo("Sadržaj priloga nije sačuvan."));
            Assert.That(saved.Error.Message, Does.Not.Contain(_root));
            Assert.That(saved.Error.Message, Does.Not.Contain("Simuliran"));
        });
    }

    [Test]
    public async Task SaveAsync_WhenCancelledBeforeStart_ReturnsCancelledAndLeavesNoFileBehind()
    {
        var storage = new LocalDiskAttachmentFileStorage(_root);
        using var source = new CancellationTokenSource();
        source.Cancel();

        var saved = await storage.SaveAsync(new MemoryStream(new byte[] { 1 }), source.Token);

        // Otkazan zahtev ne dira disk, pa se ni direktorijum ne pravi.
        Assert.Multiple(() =>
        {
            Assert.That(saved.IsFailure, Is.True);
            Assert.That(saved.Error.Code, Is.EqualTo("zahtev.otkazan"));
            Assert.That(Directory.Exists(_root), Is.False);
        });
    }

    [Test]
    public async Task SaveAsync_WhenCancelledWhileCopying_ReturnsCancelledAndLeavesNoFileBehind()
    {
        var storage = new LocalDiskAttachmentFileStorage(_root);
        using var source = new CancellationTokenSource();

        var saved = await storage.SaveAsync(new CancelOnFirstReadStream(source), source.Token);

        Assert.Multiple(() =>
        {
            Assert.That(saved.IsFailure, Is.True);
            Assert.That(saved.Error.Code, Is.EqualTo("zahtev.otkazan"));
            Assert.That(Directory.GetFiles(_root), Is.Empty);
        });
    }

    [Test]
    public async Task OpenReadAsync_UnknownKey_ReturnsContentMissing()
    {
        var storage = new LocalDiskAttachmentFileStorage(_root);

        var opened = await storage.OpenReadAsync(Guid.NewGuid().ToString("N"));

        AssertContentMissing(opened);
    }

    [Test]
    public async Task OpenReadAsync_WhenCancelled_ReturnsCancelledWithoutThrowing()
    {
        var storage = new LocalDiskAttachmentFileStorage(_root);
        var saved = await storage.SaveAsync(new MemoryStream(new byte[] { 1 }));
        using var source = new CancellationTokenSource();
        await source.CancelAsync();

        var opened = await storage.OpenReadAsync(saved.Value, source.Token);

        Assert.Multiple(() =>
        {
            Assert.That(opened.Error.Code, Is.EqualTo("zahtev.otkazan"));
            Assert.That(opened.Value, Is.SameAs(Stream.Null));
        });
    }

    // Datoteka postoji, ali je drugi proces drži zaključanu, pa je disk ne da na čitanje.
    [Test]
    public async Task OpenReadAsync_WhenFileIsLocked_ReturnsReadFailedWithoutRevealingPath()
    {
        var storage = new LocalDiskAttachmentFileStorage(_root);
        var saved = await storage.SaveAsync(new MemoryStream(new byte[] { 1 }));
        var path = Path.Combine(_root, saved.Value);

        MaterialResult<Stream> opened;
        await using (new FileStream(path, FileMode.Open, FileAccess.ReadWrite, FileShare.None))
        {
            opened = await storage.OpenReadAsync(saved.Value);
        }

        Assert.Multiple(() =>
        {
            Assert.That(opened.Error.Code, Is.EqualTo("prilog.citanje_neuspesno"));
            Assert.That(opened.Error.Message, Is.EqualTo("Sadržaj priloga nije pročitan."));
            Assert.That(opened.Error.Message, Does.Not.Contain(_root));
            Assert.That(opened.Value, Is.SameAs(Stream.Null));
        });
    }

    [TestCase(null)]
    [TestCase("")]
    [TestCase("..\\..\\secret.txt")]
    [TestCase("../../secret.txt")]
    [TestCase("not-a-storage-key")]
    public async Task OpenReadAsync_InvalidKey_ReturnsContentMissing(string? key)
    {
        var storage = new LocalDiskAttachmentFileStorage(_root);

        var opened = await storage.OpenReadAsync(key!);

        AssertContentMissing(opened);
    }

    [Test]
    public async Task OpenReadAsync_FileOutsideRootWithValidLookingName_IsNotReachable()
    {
        var storage = new LocalDiskAttachmentFileStorage(_root);
        var outsideKey = Guid.NewGuid().ToString("N");
        var outsidePath = Path.Combine(Path.GetDirectoryName(_root)!, outsideKey);
        Directory.CreateDirectory(Path.GetDirectoryName(_root)!);
        await File.WriteAllTextAsync(outsidePath, "van skladista");

        try
        {
            var opened = await storage.OpenReadAsync(outsideKey);
            AssertContentMissing(opened);
        }
        finally
        {
            File.Delete(outsidePath);
        }
    }

    private static void AssertContentMissing(MaterialResult<Stream> opened)
    {
        Assert.Multiple(() =>
        {
            Assert.That(opened.IsFailure, Is.True);
            Assert.That(opened.Error.Code, Is.EqualTo("prilog.sadrzaj_nedostaje"));
            Assert.That(opened.Value, Is.SameAs(Stream.Null));
        });
    }

    /// <summary>Tok koji pri prvom čitanju otkaže zahtev i vrati deo sadržaja.</summary>
    private sealed class CancelOnFirstReadStream : MemoryStream
    {
        private readonly CancellationTokenSource _source;

        public CancelOnFirstReadStream(CancellationTokenSource source) : base(new byte[256 * 1024]) =>
            _source = source;

        public override ValueTask<int> ReadAsync(Memory<byte> buffer, CancellationToken cancellationToken = default)
        {
            _source.Cancel();
            return base.ReadAsync(buffer, CancellationToken.None);
        }
    }

    private sealed class FailingStream : Stream
    {
        private readonly int _bytesBeforeFailure;
        private int _read;

        public FailingStream(int bytesBeforeFailure) => _bytesBeforeFailure = bytesBeforeFailure;

        public override bool CanRead => true;
        public override bool CanSeek => false;
        public override bool CanWrite => false;
        public override long Length => throw new NotSupportedException();
        public override long Position { get => _read; set => throw new NotSupportedException(); }

        public override int Read(byte[] buffer, int offset, int count)
        {
            if (_read >= _bytesBeforeFailure)
            {
                throw new IOException("Simuliran prekid prenosa.");
            }

            var n = Math.Min(count, _bytesBeforeFailure - _read);
            Array.Fill(buffer, (byte)0xAB, offset, n);
            _read += n;
            return n;
        }

        public override void Flush() { }
        public override long Seek(long offset, SeekOrigin origin) => throw new NotSupportedException();
        public override void SetLength(long value) => throw new NotSupportedException();
        public override void Write(byte[] buffer, int offset, int count) => throw new NotSupportedException();
    }
}
