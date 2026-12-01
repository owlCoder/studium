namespace Application.Materials;

/// <summary>
/// Pravila za priloge nastavnog materijala (ST-009, US-05): dozvoljene ekstenzije
/// datoteka i maksimalna veličina jednog priloga. Vrednosti se zadaju konfiguracijom
/// u spoljnom sloju (<c>Api</c>). Klasa proverava naziv i veličinu konkretne datoteke,
/// a slučaj upotrebe otpremanja odlučuje šta se dešava sa odbijenom datotekom.
/// Konfiguracija se proverava u <see cref="Create"/>, koja grešku vraća kao
/// <see cref="MaterialResult{TValue}"/> umesto izuzetka (ADR-0005).
/// </summary>
public sealed class AttachmentUploadPolicy
{
    private const string InvalidConfigurationCode = "konfiguracija.neispravna";

    /// <summary>
    /// Dozvoljene ekstenzije, malim slovima i sa vodećom tačkom (npr. <c>.pdf</c>).
    /// </summary>
    public IReadOnlySet<string> AllowedExtensions { get; }

    /// <summary>
    /// Maksimalna veličina jednog priloga u bajtovima.
    /// </summary>
    public long MaxSizeInBytes { get; }

    /// <summary>
    /// Pravi polisu bez provere vrednosti: ekstenzije se samo svode na mala slova bez razmaka,
    /// duplikati se spajaju, a prazne stavke preskaču. Za vrednosti iz konfiguracije koristi se
    /// <see cref="Create"/>, koja proverava pravila.
    /// </summary>
    public AttachmentUploadPolicy(IEnumerable<string?> allowedExtensions, long maxSizeInBytes)
    {
        var normalized = new HashSet<string>(StringComparer.Ordinal);
        foreach (var extension in allowedExtensions)
        {
            if (!string.IsNullOrWhiteSpace(extension))
                normalized.Add(Normalize(extension));
        }

        AllowedExtensions = normalized;
        MaxSizeInBytes = maxSizeInBytes;
        AllowedExtensionsDisplay = string.Join(", ", normalized.Order(StringComparer.Ordinal));
        MaxSizeDisplay = FormatSize(maxSizeInBytes);
    }

    /// <summary>
    /// Pravi polisu iz konfiguracije i proverava je: maksimalna veličina mora biti veća od nule,
    /// mora biti zadata bar jedna ekstenzija i svaka mora biti oblika <c>.pdf</c>.
    /// Neispravna konfiguracija vraća neuspeh sa kodom <c>konfiguracija.neispravna</c>;
    /// tada je vrednost polisa koja ne dozvoljava nijedan tip datoteke.
    /// </summary>
    public static MaterialResult<AttachmentUploadPolicy> Create(
        IEnumerable<string?>? allowedExtensions, long maxSizeInBytes)
    {
        if (maxSizeInBytes <= 0)
            return Invalid("Maksimalna veličina priloga mora biti veća od nule.");

        var extensions = allowedExtensions?.ToList() ?? new List<string?>();
        foreach (var extension in extensions)
        {
            if (string.IsNullOrWhiteSpace(extension))
                return Invalid("Dozvoljena ekstenzija ne sme biti prazna.");

            if (!IsWellFormed(Normalize(extension)))
                return Invalid($"Ekstenzija '{extension}' nije ispravna; očekuje se oblik '.pdf'.");
        }

        if (extensions.Count == 0)
            return Invalid("Mora biti zadata bar jedna dozvoljena ekstenzija priloga.");

        return MaterialResult<AttachmentUploadPolicy>.Success(
            new AttachmentUploadPolicy(extensions, maxSizeInBytes));
    }

    // Fallback je polisa bez dozvoljenih tipova: ako se vrednost greškom pročita posle neuspeha,
    // nijedna datoteka ne prolazi.
    private static MaterialResult<AttachmentUploadPolicy> Invalid(string message) =>
        MaterialResult<AttachmentUploadPolicy>.Failure(
            InvalidConfigurationCode,
            message,
            new AttachmentUploadPolicy(Array.Empty<string>(), 0));

    /// <summary>
    /// Dozvoljene ekstenzije za prikaz korisniku, azbučno i odvojene zarezom
    /// (npr. <c>.docx, .pdf, .zip</c>).
    /// </summary>
    public string AllowedExtensionsDisplay { get; }

    /// <summary>
    /// Maksimalna veličina za prikaz korisniku (npr. <c>20 MB</c>), gde je 1 MB = 1024 × 1024 bajtova.
    /// </summary>
    public string MaxSizeDisplay { get; }

    /// <summary>
    /// Poruka za korisnika kada je datoteka odbijena (US-05, tačka 3). Isti tekst koriste
    /// provera na serveru i provera na klijentu, da korisnik uvek dobije istu poruku.
    /// </summary>
    public string DescribeRejection(AttachmentRejectionReason reason, string fileName)
    {
        var name = fileName?.Trim() ?? string.Empty;
        return reason switch
        {
            AttachmentRejectionReason.UnsupportedType =>
                $"Datoteka '{name}' nije priložena: tip datoteke nije dozvoljen. " +
                $"Dozvoljeni tipovi: {AllowedExtensionsDisplay}.",
            AttachmentRejectionReason.TooLarge =>
                $"Datoteka '{name}' nije priložena: veća je od dozvoljenih {MaxSizeDisplay}.",
            _ => $"Datoteka '{name}' nije priložena.",
        };
    }

    private static string FormatSize(long bytes)
    {
        const long kilobyte = 1024;
        const long megabyte = kilobyte * 1024;

        if (bytes >= megabyte)
            return OneDecimalRoundedDown(bytes, megabyte) + " MB";
        if (bytes >= kilobyte)
            return OneDecimalRoundedDown(bytes, kilobyte) + " KB";
        return bytes.ToString(System.Globalization.CultureInfo.InvariantCulture) + " B";
    }

    // Zaokružuje se naniže, da prikazana granica nikad ne bude veća od stvarne.
    private static string OneDecimalRoundedDown(long bytes, long unit) =>
        (Math.Floor(bytes * 10.0 / unit) / 10).ToString("0.#", System.Globalization.CultureInfo.InvariantCulture);

    /// <summary>
    /// Da li je tip datoteke dozvoljen, prema ekstenziji iz izvornog naziva
    /// (bez obzira na velika i mala slova). Proverava se samo poslednja ekstenzija,
    /// pa se npr. <c>skripta.pdf.exe</c> odbija. Naziv bez ekstenzije nije dozvoljen.
    /// </summary>
    public bool IsAllowedFileName(string? fileName)
    {
        if (string.IsNullOrWhiteSpace(fileName))
            return false;

        var extension = Path.GetExtension(fileName.Trim());
        return extension.Length > 1 && AllowedExtensions.Contains(extension.ToLowerInvariant());
    }

    /// <summary>
    /// Da li veličina u bajtovima ne prelazi dozvoljeni maksimum (granica je uključena).
    /// </summary>
    public bool IsWithinMaxSize(long sizeInBytes) =>
        sizeInBytes >= 0 && sizeInBytes <= MaxSizeInBytes;

    private static string Normalize(string extension) => extension.Trim().ToLowerInvariant();

    // Ispravna ekstenzija počinje tačkom, ima bar jedan znak posle nje i nema razmaka.
    private static bool IsWellFormed(string normalizedExtension) =>
        normalizedExtension.Length >= 2
        && normalizedExtension[0] == '.'
        && !normalizedExtension.Any(char.IsWhiteSpace);
}
