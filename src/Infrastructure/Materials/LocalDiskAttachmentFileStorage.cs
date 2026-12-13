using Application.Materials;

namespace Infrastructure.Materials;

/// <summary>
/// Skladištenje priloga na lokalnom disku, u zadatom korenskom direktorijumu.
/// Sadržaj se prvo upisuje u privremenu datoteku, a tek po uspešnom upisu
/// premešta pod konačni ključ, tako da neuspeo upis ne ostavlja delimičnu datoteku.
/// </summary>
public sealed class LocalDiskAttachmentFileStorage : IAttachmentFileStorage
{
    private const string TempExtension = ".tmp";

    private readonly string _rootPath;

    public LocalDiskAttachmentFileStorage(string rootPath)
    {
        if (string.IsNullOrWhiteSpace(rootPath))
        {
            throw new ArgumentException("Korenski direktorijum skladišta je obavezan.", nameof(rootPath));
        }

        _rootPath = Path.GetFullPath(rootPath);
        Directory.CreateDirectory(_rootPath);
    }

    public async Task<MaterialResult<string>> SaveAsync(Stream content, CancellationToken cancellationToken = default)
    {
        if (cancellationToken.IsCancellationRequested)
            return SaveCancelled();

        var storageKey = Guid.NewGuid().ToString("N");
        var finalPath = Path.Combine(_rootPath, storageKey);
        var tempPath = finalPath + TempExtension;

        // Granica infrastrukture: disk, tok sadržaja i .NET otkazivanje prijavljuju greške
        // izuzecima. Hvataju se ovde i odmah pretvaraju u MaterialResult, pa ne putuju dalje.
        try
        {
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

    public Task<Stream?> OpenReadAsync(string storageKey, CancellationToken cancellationToken = default)
    {
        cancellationToken.ThrowIfCancellationRequested();

        if (!IsValidKey(storageKey))
        {
            return Task.FromResult<Stream?>(null);
        }

        var path = Path.Combine(_rootPath, storageKey);
        if (!File.Exists(path))
        {
            return Task.FromResult<Stream?>(null);
        }

        Stream stream = new FileStream(
            path, FileMode.Open, FileAccess.Read, FileShare.Read, bufferSize: 81920, useAsync: true);
        return Task.FromResult<Stream?>(stream);
    }

    public Task<MaterialResult<bool>> DeleteAsync(string storageKey, CancellationToken cancellationToken = default)
    {
        if (cancellationToken.IsCancellationRequested)
        {
            return Task.FromResult(MaterialResult<bool>.Failure(CancelledCode, CancelledMessage, false));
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

    // Poruke ne sadrže tekst izuzetka, jer bi on mogao da otkrije putanje na disku.
    private static MaterialResult<string> SaveCancelled() =>
        MaterialResult<string>.Failure(CancelledCode, CancelledMessage, string.Empty);

    private static MaterialResult<string> SaveFailed() =>
        MaterialResult<string>.Failure(StorageFailedCode, "Sadržaj priloga nije sačuvan.", string.Empty);

    private static MaterialResult<bool> DeleteFailed() =>
        MaterialResult<bool>.Failure(StorageFailedCode, "Sadržaj priloga nije obrisan.", false);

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
