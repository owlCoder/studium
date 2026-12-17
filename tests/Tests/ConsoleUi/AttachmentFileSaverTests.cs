using System.Text;
using Application.Materials;
using ConsoleUi.Materials;
using NUnit.Framework;

namespace Tests.ConsoleUi;

/// <summary>
/// ST-009, US-11 (stavka 3): čuvanje preuzetog priloga pod izvornim nazivom, bezbedno i bez prepisivanja.
/// </summary>
[TestFixture]
public sealed class AttachmentFileSaverTests
{
    private string _root = null!;
    private string _downloads = null!;

    [SetUp]
    public void SetUp()
    {
        _root = Path.Combine(Path.GetTempPath(), "studium-us11-saver-" + Guid.NewGuid().ToString("N"));
        _downloads = Path.Combine(_root, "Preuzimanja");
    }

    [TearDown]
    public void TearDown()
    {
        if (Directory.Exists(_root))
            Directory.Delete(_root, recursive: true);
    }

    private static MemoryStream Content(string text) => new(Encoding.UTF8.GetBytes(text));

    /// <summary>Putanja uspešno sačuvane datoteke.</summary>
    private static string PathOf(MaterialResult<string> result)
    {
        Assert.That(result.IsSuccess, Is.True, result.Error.Message);
        return result.Value;
    }

    private static void AssertFailure(MaterialResult<string> result, string code, string message)
    {
        Assert.Multiple(() =>
        {
            Assert.That(result.IsFailure, Is.True);
            Assert.That(result.Error.Code, Is.EqualTo(code));
            Assert.That(result.Error.Message, Is.EqualTo(message));
            Assert.That(result.Value, Is.Empty);
        });
    }

    // Pozitivno ponašanje

    [Test]
    public async Task SaveAsync_SavesContentUnderOriginalName()
    {
        var path = PathOf(await new AttachmentFileSaver(_downloads).SaveAsync("skripta.pdf", Content("sadrzaj")));

        Assert.Multiple(() =>
        {
            Assert.That(path, Is.EqualTo(Path.Combine(_downloads, "skripta.pdf")));
            Assert.That(File.ReadAllText(path), Is.EqualTo("sadrzaj"));
        });
    }

    [Test]
    public async Task SaveAsync_KeepsSpacesAndSerbianLetters()
    {
        var path = PathOf(await new AttachmentFileSaver(_downloads).SaveAsync("Vežbe 1 – čas.pdf", Content("x")));

        Assert.That(Path.GetFileName(path), Is.EqualTo("Vežbe 1 – čas.pdf"));
    }

    [Test]
    public async Task SaveAsync_CreatesMissingTargetDirectory()
    {
        Assert.That(Directory.Exists(_downloads), Is.False);

        PathOf(await new AttachmentFileSaver(_downloads).SaveAsync("a.txt", Content("x")));

        Assert.That(Directory.Exists(_downloads), Is.True);
    }

    // Granično ponašanje

    [Test]
    public async Task SaveAsync_ExistingFile_IsNotOverwrittenAndCopyGetsNumber()
    {
        var saver = new AttachmentFileSaver(_downloads);

        var first = PathOf(await saver.SaveAsync("skripta.pdf", Content("prva")));
        var second = PathOf(await saver.SaveAsync("skripta.pdf", Content("druga")));
        var third = PathOf(await saver.SaveAsync("skripta.pdf", Content("treca")));

        Assert.Multiple(() =>
        {
            Assert.That(File.ReadAllText(first), Is.EqualTo("prva"));
            Assert.That(Path.GetFileName(second), Is.EqualTo("skripta (2).pdf"));
            Assert.That(File.ReadAllText(second), Is.EqualTo("druga"));
            Assert.That(Path.GetFileName(third), Is.EqualTo("skripta (3).pdf"));
        });
    }

    [TestCase(@"..\..\virus.pdf", "virus.pdf")]
    [TestCase("../../virus.pdf", "virus.pdf")]
    [TestCase(@"C:\Windows\virus.pdf", "virus.pdf")]
    [TestCase("folder/podfolder/skripta.pdf", "skripta.pdf")]
    public async Task SaveAsync_NameWithPath_IsSavedInsideTargetDirectory(string originalName, string expectedName)
    {
        var path = PathOf(await new AttachmentFileSaver(_downloads).SaveAsync(originalName, Content("x")));

        Assert.Multiple(() =>
        {
            Assert.That(Path.GetDirectoryName(path), Is.EqualTo(_downloads));
            Assert.That(Path.GetFileName(path), Is.EqualTo(expectedName));
        });
    }

    [TestCase("ime:sa*zabranjenim?znakovima.pdf", "ime_sa_zabranjenim_znakovima.pdf")]
    [TestCase("navodnici\"<>|.txt", "navodnici____.txt")]
    [TestCase("tacka na kraju.", "tacka na kraju")]
    [TestCase("", "prilog")]
    [TestCase("   ", "prilog")]
    [TestCase("..", "prilog")]
    [TestCase(null, "prilog")]
    public void ToSafeFileName_ReturnsFileNameWithoutForbiddenCharacters(string? originalName, string expected)
    {
        Assert.That(AttachmentFileSaver.ToSafeFileName(originalName), Is.EqualTo(expected));
    }

    // Negativno ponašanje

    [Test]
    public async Task SaveAsync_ContentFailsWhileReading_NoPartialFileIsLeft()
    {
        var saver = new AttachmentFileSaver(_downloads);

        var result = await saver.SaveAsync("skripta.pdf", new FailingStream());

        AssertFailure(result, "prilog.cuvanje_neuspesno", "Prilog nije sačuvan na disku.");
        Assert.That(Directory.GetFiles(_downloads), Is.Empty);
    }

    [Test]
    public async Task SaveAsync_TargetDirectoryCannotBeCreated_ReturnsSaveFailedAndKeepsExistingFile()
    {
        // Na mestu direktorijuma već postoji datoteka, pa direktorijum ne može da nastane.
        Directory.CreateDirectory(_root);
        await File.WriteAllTextAsync(_downloads, "postojeca");

        var result = await new AttachmentFileSaver(_downloads).SaveAsync("a.pdf", Content("x"));

        AssertFailure(result, "prilog.cuvanje_neuspesno", "Prilog nije sačuvan na disku.");
        Assert.That(File.ReadAllText(_downloads), Is.EqualTo("postojeca"));
    }

    [Test]
    public async Task SaveAsync_CanceledBeforeSaving_NothingIsCreated()
    {
        using var cts = new CancellationTokenSource();
        cts.Cancel();

        var result = await new AttachmentFileSaver(_downloads).SaveAsync("a.pdf", Content("x"), cts.Token);

        AssertFailure(result, "zahtev.otkazan", "Zahtev je otkazan.");
        Assert.That(Directory.Exists(_downloads), Is.False);
    }

    [Test]
    public async Task SaveAsync_CanceledWhileCopying_NoPartialFileIsLeft()
    {
        using var cts = new CancellationTokenSource();

        var result = await new AttachmentFileSaver(_downloads)
            .SaveAsync("a.pdf", new CancelingStream(cts), cts.Token);

        AssertFailure(result, "zahtev.otkazan", "Zahtev je otkazan.");
        Assert.That(Directory.GetFiles(_downloads), Is.Empty);
    }

    [TestCase("")]
    [TestCase("   ")]
    public async Task SaveAsync_BlankDirectory_ReturnsInvalidConfiguration(string directory)
    {
        var result = await new AttachmentFileSaver(directory).SaveAsync("a.pdf", Content("x"));

        AssertFailure(result, "konfiguracija.neispravna", "Direktorijum za preuzimanje je obavezan.");
    }

    /// <summary>Tok koji posle prvog dela sadržaja otkaže zahtev.</summary>
    private sealed class CancelingStream : MemoryStream
    {
        private readonly CancellationTokenSource _cts;
        private bool _first = true;

        public CancelingStream(CancellationTokenSource cts) : base(new byte[1024]) => _cts = cts;

        public override ValueTask<int> ReadAsync(Memory<byte> buffer, CancellationToken cancellationToken = default)
        {
            if (!_first)
                _cts.Cancel();
            _first = false;
            return base.ReadAsync(buffer[..Math.Min(buffer.Length, 10)], cancellationToken);
        }

        public override Task<int> ReadAsync(byte[] buffer, int offset, int count, CancellationToken cancellationToken) =>
            ReadAsync(buffer.AsMemory(offset, count), cancellationToken).AsTask();
    }

    /// <summary>Tok koji pukne posle prvog dela sadržaja (prekinut prenos).</summary>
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
}
