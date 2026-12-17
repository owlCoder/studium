using Application.Materials;

namespace Infrastructure.Materials;

/// <summary>
/// Skladištenje priloga na lokalnom disku, u zadatom korenskom direktorijumu.
/// Sadržaj se prvo upisuje u privremenu datoteku, a tek po uspešnom upisu
/// premešta pod konačni ključ, tako da neuspeo upis ne ostavlja delimičnu datoteku.
/// Konstruktor ne baca izuzetak i ne dira disk: korenski direktorijum se pravi pri prvom
/// čuvanju, a nezadat koren se prijavljuje kao neuspeh operacija (ADR-0005).
/// Ispravnost podešavanja proverava se pri pokretanju aplikacije.
/// </summary>
public sealed class LocalDiskAttachmentFileStorage : IAttachmentFileStorage
{
    private const string TempExtension = ".tmp";

    private readonly string _rootPath;

    public LocalDiskAttachmentFileStorage(string rootPath)
    {
        // Prazan koren znači da skladište nije podešeno; Path.GetFullPath bi za njega bacio izuzetak.
        _rootPath = string.IsNullOrWhiteSpace(rootPath) ? string.Empty : Path.GetFullPath(rootPath);
    }

    private bool HasRoot => _rootPath.Length > 0;

    public async Task<MaterialResult<string>> SaveAsync(Stream content, CancellationToken cancellationToken = default)
    {
        if (cancellationToken.IsCancellationRequested)
            return SaveCancelled();

        if (!HasRoot)
            return SaveFailed();

        var storageKey = Guid.NewGuid().ToString("N");
        var finalPath = Path.Combine(_rootPath, storageKey);
        var tempPath = finalPath + TempExtension;

        // Granica infrastrukture: disk, tok sadržaja i .NET otkazivanje prijavljuju greške
        // izuzecima. Hvataju se ovde i odmah pretvaraju u MaterialResult, pa ne putuju dalje.
        try
        {
            Directory.CreateDirectory(_rootPath);

            await using (var target = new FileStream(
                tempPath, FileMode.CreateNew, FileAccess.Write, FileShare.None, bufferSize: 81920, useAsync: true))
            {
                await content.CopyToAsync(target, cancellationToken);
                await target.FlushAsync(cancellationToken);
            }

            File.Move(tempPath, finalPath);
        }
        catch (OperationCanceledException)
        {
            TryDelete(tempPath);
            return SaveCancelled();
        }
        catch (IOException)
        {
            TryDelete(tempPath);
            return SaveFailed();
        }
        catch (UnauthorizedAccessException)
        {
            TryDelete(tempPath);
            return SaveFailed();
        }

        return MaterialResult<string>.Success(storageKey);
    }

    public Task<MaterialResult<Stream>> OpenReadAsync(string storageKey, CancellationToken cancellationToken = default)
    {
        if (cancellationToken.IsCancellationRequested)
            return Task.FromResult(OpenFailure(CancelledCode, CancelledMessage));

        if (!HasRoot)
            return Task.FromResult(ReadFailed());

        if (!IsValidKey(storageKey))
            return Task.FromResult(ContentMissing());

        var path = Path.Combine(_rootPath, storageKey);
        if (!File.Exists(path))
            return Task.FromResult(ContentMissing());

        // Granica infrastrukture: FileStream prijavljuje greške diska izuzecima.
        try
        {
            Stream stream = new FileStream(
                path, FileMode.Open, FileAccess.Read, FileShare.Read, bufferSize: 81920, useAsync: true);
            return Task.FromResult(MaterialResult<Stream>.Success(stream));
        }
        catch (FileNotFoundException)
        {
            // Datoteka je obrisana između provere i otvaranja.
            return Task.FromResult(ContentMissing());
        }
        catch (DirectoryNotFoundException)
        {
            return Task.FromResult(ContentMissing());
        }
        catch (IOException)
        {
            return Task.FromResult(ReadFailed());
        }
        catch (UnauthorizedAccessException)
        {
            return Task.FromResult(ReadFailed());
        }
    }

    public Task<MaterialResult<bool>> DeleteAsync(string storageKey, CancellationToken cancellationToken = default)
    {
        if (cancellationToken.IsCancellationRequested)
        {
            return Task.FromResult(MaterialResult<bool>.Failure(CancelledCode, CancelledMessage, false));
        }

        if (!HasRoot)
        {
            return Task.FromResult(DeleteFailed());
        }

        if (!IsValidKey(storageKey))
        {
            return Task.FromResult(MaterialResult<bool>.Success(false));
        }

        var path = Path.Combine(_rootPath, storageKey);
        if (!File.Exists(path))
        {
            return Task.FromResult(MaterialResult<bool>.Success(false));
        }

        // Granica infrastrukture: File.Delete prijavljuje greške diska izuzecima.
        try
        {
            File.Delete(path);
        }
        catch (IOException)
        {
            return Task.FromResult(DeleteFailed());
        }
        catch (UnauthorizedAccessException)
        {
            return Task.FromResult(DeleteFailed());
        }

        return Task.FromResult(MaterialResult<bool>.Success(true));
    }

    private const string CancelledCode = "zahtev.otkazan";
    private const string CancelledMessage = "Zahtev je otkazan.";
    private const string StorageFailedCode = "prilog.cuvanje_neuspesno";
    private const string ContentMissingCode = "prilog.sadrzaj_nedostaje";
    private const string ReadFailedCode = "prilog.citanje_neuspesno";

    // Poruke ne sadrže tekst izuzetka, jer bi on mogao da otkrije putanje na disku.
    private static MaterialResult<string> SaveCancelled() =>
        MaterialResult<string>.Failure(CancelledCode, CancelledMessage, string.Empty);

    private static MaterialResult<string> SaveFailed() =>
        MaterialResult<string>.Failure(StorageFailedCode, "Sadržaj priloga nije sačuvan.", string.Empty);

    private static MaterialResult<bool> DeleteFailed() =>
        MaterialResult<bool>.Failure(StorageFailedCode, "Sadržaj priloga nije obrisan.", false);

    private static MaterialResult<Stream> OpenFailure(string code, string message) =>
        MaterialResult<Stream>.Failure(code, message, Stream.Null);

    private static MaterialResult<Stream> ContentMissing() =>
        OpenFailure(ContentMissingCode, "Sadržaj priloga ne postoji u skladištu.");

    private static MaterialResult<Stream> ReadFailed() =>
        OpenFailure(ReadFailedCode, "Sadržaj priloga nije pročitan.");

    // Ključ mora biti tačno u formatu koji skladište generiše (32 heksadecimalna znaka),
    // čime se sprečava pristup putanjama van korenskog direktorijuma (npr. "..\\").
    private static bool IsValidKey(string? storageKey) =>
        storageKey is { Length: 32 } && Guid.TryParseExact(storageKey, "N", out _);

    private static void TryDelete(string path)
    {
        try
        {
            if (File.Exists(path))
            {
                File.Delete(path);
            }
        }
        catch (IOException)
        {
            // Privremena datoteka se ne prijavljuje kao prilog; čišćenje nije kritično.
        }
        catch (UnauthorizedAccessException)
        {
        }
    }
}
