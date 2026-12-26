using System.Text.Encodings.Web;
using System.Text.Json;
using System.Text.Json.Serialization;

namespace Infrastructure.Persistence;

/// <summary>
/// Čitanje i upis jednog JSON fajla za skladišta bez baze (ADR-0006).
/// Upis ide u privremeni fajl u istom folderu, pa se zamenjuje ciljni fajl,
/// tako da prekid usred upisa ne ostavlja poluzapisan fajl.
/// Klasa ne zaključava ništa: pozivalac drži lock oko čitanja i upisa.
/// Ako ciljni fajl na trenutak drži drugi program, zamena se ponavlja (ukupno čeka najviše oko 0,4 s).
/// </summary>
public static class JsonFile
{
    private static readonly JsonSerializerOptions Options = new()
    {
        WriteIndented = true,
        PropertyNamingPolicy = JsonNamingPolicy.CamelCase,
        Encoder = JavaScriptEncoder.UnsafeRelaxedJsonEscaping,
        Converters = { new JsonStringEnumConverter() }
    };

    /// <summary>
    /// Čita fajl; ako fajl ne postoji, vraća <paramref name="empty"/>.
    /// Neispravan sadržaj prijavljuje izuzetkom, da se podaci ne bi tiho izgubili.
    /// </summary>
    public static T Read<T>(string path, T empty)
    {
        if (!File.Exists(path))
            return empty;

        try
        {
            using var stream = File.OpenRead(path);
            return JsonSerializer.Deserialize<T>(stream, Options) ?? empty;
        }
        catch (JsonException ex)
        {
            throw new InvalidDataException($"Fajl '{path}' nije ispravan JSON.", ex);
        }
    }

    public static void Write<T>(string path, T value)
    {
        var directory = Path.GetDirectoryName(Path.GetFullPath(path))!;
        Directory.CreateDirectory(directory);

        var tempPath = Path.Combine(directory, $".{Path.GetFileName(path)}.{Guid.NewGuid():N}.tmp");
        try
        {
            using (var stream = File.Create(tempPath))
            {
                JsonSerializer.Serialize(stream, value, Options);
            }
            ReplaceWithRetry(tempPath, path);
        }
        finally
        {
            if (File.Exists(tempPath))
                File.Delete(tempPath);
        }
    }

    /// <summary>
    /// Na Windows-u drugi program (antivirus, indeksiranje) ponekad na trenutak drži
    /// upravo upisan fajl otvorenim, pa zamena ne uspe. Zamena se tada ponovi nekoliko
    /// puta; ako fajl ostane zaključan, greška stiže do pozivaoca.
    /// </summary>
    private static void ReplaceWithRetry(string tempPath, string path)
    {
        for (var attempt = 1; ; attempt++)
        {
            try
            {
                File.Move(tempPath, path, overwrite: true);
                return;
            }
            catch (Exception ex) when (
                attempt < MoveAttempts && ex is IOException or UnauthorizedAccessException)
            {
                Thread.Sleep(MoveRetryDelayMs * attempt);
            }
        }
    }

    private const int MoveAttempts = 6;
    private const int MoveRetryDelayMs = 25;
}
