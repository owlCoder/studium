using Application.Materials;

namespace ConsoleUi.Materials;

/// <summary>
/// Čuva preuzeti prilog u izabranom direktorijumu pod izvornim nazivom (ST-009, US-11, stavka 3).
/// Izvorni naziv dolazi od nastavnika, pa se pre upisa svodi na bezbedno ime datoteke:
/// putanja se odbacuje (datoteka ne može da izađe iz direktorijuma), a znakovi koji nisu
/// dozvoljeni u imenu datoteke menjaju se sa <c>_</c>. Postojeća datoteka se nikad ne prepisuje:
/// novi prilog dobija ime <c>naziv (2).ext</c>, <c>naziv (3).ext</c>…, kao u pregledačima.
/// Greške se vraćaju kroz <see cref="MaterialResult{TValue}"/>, bez izuzetaka (ADR-0005).
/// </summary>
public sealed class AttachmentFileSaver
{
    private const string FallbackFileName = "prilog";

    // Isti skup na svakom operativnom sistemu, da se naziv ponaša isto lokalno (Windows) i u CI (Linux).
    private static readonly char[] ForbiddenFileNameChars =
        Path.GetInvalidFileNameChars()
            .Concat(new[] { '<', '>', ':', '"', '/', '\\', '|', '?', '*' })
            .Distinct()
            .ToArray();

    private readonly string _targetDirectory;

    public AttachmentFileSaver(string targetDirectory)
    {
        _targetDirectory = targetDirectory;
    }

    /// <summary>
    /// Upisuje sadržaj i vraća punu putanju sačuvane datoteke.
    /// Neuspeh (vrednost je prazna putanja): <c>zahtev.otkazan</c>,
    /// <c>konfiguracija.neispravna</c> (direktorijum nije zadat) i
    /// <c>prilog.cuvanje_neuspesno</c> (greška diska ili prekinuto čitanje sadržaja).
    /// Ako upis ne uspe, ne ostaje delimično zapisana datoteka.
    /// </summary>
    public async Task<MaterialResult<string>> SaveAsync(
        string originalFileName,
        Stream content,
        CancellationToken cancellationToken = default)
    {
        if (cancellationToken.IsCancellationRequested)
            return Cancelled();

        if (string.IsNullOrWhiteSpace(_targetDirectory))
            return Failure("konfiguracija.neispravna", "Direktorijum za preuzimanje je obavezan.");

        // Putanja datoteke koju je napravio ovaj poziv; prazna dok datoteka ne nastane.
        // Posle greške se briše samo ona, nikad tuđa datoteka.
        var createdPath = string.Empty;

        // Granica prema disku i toku sadržaja: .NET greške prijavljuje izuzecima, pa se ovde
        // hvataju i odmah pretvaraju u MaterialResult (isto kao LocalDiskAttachmentFileStorage).
        try
        {
            var directory = Path.GetFullPath(_targetDirectory);
            Directory.CreateDirectory(directory);
            var path = FirstFreePath(directory, ToSafeFileName(originalFileName));

            // CreateNew: ako datoteka sa tim imenom u međuvremenu nastane, upis se odbija umesto da je prepiše.
            await using (var target = new FileStream(
                path, FileMode.CreateNew, FileAccess.Write, FileShare.None, bufferSize: 81920, useAsync: true))
            {
                createdPath = path;
                await content.CopyToAsync(target, cancellationToken);
            }
        }
        catch (OperationCanceledException)
        {
            TryDelete(createdPath);
            return Cancelled();
        }
        catch (IOException)
        {
            TryDelete(createdPath);
            return SaveFailed();
        }
        catch (UnauthorizedAccessException)
        {
            TryDelete(createdPath);
            return SaveFailed();
        }

        return MaterialResult<string>.Success(createdPath);
    }

    private static MaterialResult<string> Cancelled() =>
        Failure("zahtev.otkazan", "Zahtev je otkazan.");

    // Poruka ne sadrži tekst izuzetka, jer bi on mogao da otkrije putanje na disku.
    private static MaterialResult<string> SaveFailed() =>
        Failure("prilog.cuvanje_neuspesno", "Prilog nije sačuvan na disku.");

    private static MaterialResult<string> Failure(string code, string message) =>
        MaterialResult<string>.Failure(code, message, string.Empty);

    /// <summary>
    /// Svodi izvorni naziv na ime datoteke bez putanje i bez nedozvoljenih znakova.
    /// </summary>
    public static string ToSafeFileName(string? originalFileName)
    {
        var withoutPath = (originalFileName ?? string.Empty)
            .Replace('\\', '/')
            .Split('/')
            .Last();

        var safe = new string(withoutPath
            .Select(c => ForbiddenFileNameChars.Contains(c) ? '_' : c)
            .ToArray());

        // Windows ne dozvoljava tačku ili razmak na kraju imena; "." i ".." nisu imena datoteka.
        safe = safe.Trim().TrimEnd('.', ' ');

        return safe.Length == 0 ? FallbackFileName : safe;
    }

    private static string FirstFreePath(string directory, string fileName)
    {
        var path = Path.Combine(directory, fileName);
        var name = Path.GetFileNameWithoutExtension(fileName);
        var extension = Path.GetExtension(fileName);

        for (var copy = 2; File.Exists(path); copy++)
            path = Path.Combine(directory, $"{name} ({copy}){extension}");

        return path;
    }

    private static void TryDelete(string path)
    {
        try
        {
            if (File.Exists(path))
                File.Delete(path);
        }
        catch (IOException)
        {
            // Čišćenje nije uspelo; pozivalac i dalje dobija izvornu grešku upisa.
        }
        catch (UnauthorizedAccessException)
        {
        }
    }
}
