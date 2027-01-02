using System.Text;
using Infrastructure.Materials;
using NUnit.Framework;

namespace Tests.Infrastructure;

/// <summary>
/// ST-009, US-06: brisanje sadržaja iz lokalnog skladišta priloga.
/// Uspeh nosi true (obrisano) ili false (nije bilo šta da se obriše); greške su MaterialResult.
/// </summary>
[TestFixture]
public sealed class LocalDiskAttachmentFileStorageDeleteTests
{
    private string _root = null!;

    [SetUp]
    public void SetUp()
    {
        _root = Path.Combine(Path.GetTempPath(), "studium-attachments-delete-tests", Guid.NewGuid().ToString("N"));
    }

    [TearDown]
    public void TearDown()
    {
        if (Directory.Exists(_root))
        {
            Directory.Delete(_root, recursive: true);
        }
    }

    private static async Task<string> SaveAsync(LocalDiskAttachmentFileStorage storage, byte[] content)
    {
        var saved = await storage.SaveAsync(new MemoryStream(content));
        Assert.That(saved.IsSuccess, Is.True, "Priprema testa: sadržaj mora biti sačuvan.");
        return saved.Value;
    }

    // Pozitivno ponašanje

    [Test]
    public async Task DeleteAsync_ExistingKey_RemovesContentAndReturnsTrue()
    {
        var storage = new LocalDiskAttachmentFileStorage(_root);
        var key = await SaveAsync(storage, Encoding.UTF8.GetBytes("sadrzaj"));

        var deleted = await storage.DeleteAsync(key);

        var reopened = await storage.OpenReadAsync(key);
        Assert.Multiple(() =>
        {
            Assert.That(deleted.IsSuccess, Is.True);
            Assert.That(deleted.Value, Is.True);
            Assert.That(reopened.Error.Code, Is.EqualTo("prilog.sadrzaj_nedostaje"));
            Assert.That(Directory.GetFiles(_root), Is.Empty);
        });
    }

    [Test]
    public async Task DeleteAsync_DeletesOnlyGivenKey()
    {
        var storage = new LocalDiskAttachmentFileStorage(_root);
        var first = await SaveAsync(storage, new byte[] { 1 });
        var second = await SaveAsync(storage, new byte[] { 2 });

        var deleted = await storage.DeleteAsync(first);

        var remaining = await storage.OpenReadAsync(second);
        await using var remainingContent = remaining.Value;
        Assert.Multiple(() =>
        {
            Assert.That(deleted.IsSuccess, Is.True);
            Assert.That(remaining.IsSuccess, Is.True);
        });
    }

    // Granično ponašanje

    [Test]
    public async Task DeleteAsync_CalledTwice_SecondSucceedsWithFalse()
    {
        var storage = new LocalDiskAttachmentFileStorage(_root);
        var key = await SaveAsync(storage, new byte[] { 1 });
        await storage.DeleteAsync(key);

        var second = await storage.DeleteAsync(key);

        Assert.Multiple(() =>
        {
            Assert.That(second.IsSuccess, Is.True, "Ponovljeno brisanje nije greška.");
            Assert.That(second.Value, Is.False);
        });
    }

    // Negativno ponašanje

    [Test]
    public async Task DeleteAsync_UnknownKey_SucceedsWithFalse()
    {
        var storage = new LocalDiskAttachmentFileStorage(_root);

        var deleted = await storage.DeleteAsync(Guid.NewGuid().ToString("N"));

        Assert.Multiple(() =>
        {
            Assert.That(deleted.IsSuccess, Is.True);
            Assert.That(deleted.Value, Is.False);
        });
    }

    [TestCase(null)]
    [TestCase("")]
    [TestCase("..")]
    [TestCase("../outside")]
    [TestCase("..\\outside")]
    public async Task DeleteAsync_InvalidKey_SucceedsWithFalse(string? key)
    {
        var storage = new LocalDiskAttachmentFileStorage(_root);

        var deleted = await storage.DeleteAsync(key!);

        Assert.Multiple(() =>
        {
            Assert.That(deleted.IsSuccess, Is.True);
            Assert.That(deleted.Value, Is.False);
        });
    }

    [Test]
    public async Task DeleteAsync_PathTraversal_DoesNotDeleteFileOutsideRoot()
    {
        var storage = new LocalDiskAttachmentFileStorage(Path.Combine(_root, "skladiste"));
        var outside = Path.Combine(_root, "van-skladista.txt");
        Directory.CreateDirectory(_root);
        await File.WriteAllTextAsync(outside, "ne sme biti obrisano");

        var deleted = await storage.DeleteAsync("../van-skladista.txt");

        Assert.Multiple(() =>
        {
            Assert.That(deleted.Value, Is.False);
            Assert.That(File.Exists(outside), Is.True);
        });
    }

    [Test]
    public async Task DeleteAsync_WhenCancelled_ReturnsCancelledAndKeepsContent()
    {
        var storage = new LocalDiskAttachmentFileStorage(_root);
        var key = await SaveAsync(storage, new byte[] { 1 });

        var deleted = await storage.DeleteAsync(key, new CancellationToken(canceled: true));

        Assert.Multiple(() =>
        {
            Assert.That(deleted.IsFailure, Is.True);
            Assert.That(deleted.Error.Code, Is.EqualTo("zahtev.otkazan"));
            Assert.That(Directory.GetFiles(_root), Has.Length.EqualTo(1));
        });
    }
}
