using System.Globalization;

namespace Api.TeachingSessions;

/// <summary>
/// Tehnička ograničenja ulaza za termine i prisustvo (ST-031, ST-032). Specifikacija
/// ih ne propisuje; uvedena su da neispravan ili preveliki zahtev ne bi bio sačuvan.
/// Proveravaju se samo na ulazu API-ja, pa ne menjaju pravila domena ni već sačuvane podatke.
/// Vrednosti su predlog tima i treba ih potvrditi.
/// </summary>
public static class TeachingInputLimits
{
    public const int KindMaxLength = 100;
    public const int LocationMaxLength = 200;
    public const int NoteMaxLength = 1000;
    public const int FirstYear = 2000;
    public const int LastYear = 2100;

    public const string DateFormat = "yyyy-MM-dd";

    /// <summary>
    /// Greška u podacima za unos termina, ili <c>null</c> kada su podaci u granicama.
    /// Pravila domena (npr. završetak posle početka) proverava domen.
    /// </summary>
    public static string? CheckSession(CreateSessionRequest request)
    {
        if (request.StartsAt is null)
            return "Početak termina je obavezan.";
        if (request.EndsAt is null)
            return "Završetak termina je obavezan.";
        if (!IsSupportedYear(request.StartsAt.Value) || !IsSupportedYear(request.EndsAt.Value))
            return $"Termin mora biti između {FirstYear}. i {LastYear}. godine.";
        if (request.Kind?.Trim().Length > KindMaxLength)
            return $"Vrsta nastave može imati najviše {KindMaxLength} znakova.";
        if (request.Location?.Trim().Length > LocationMaxLength)
            return $"Mesto održavanja može imati najviše {LocationMaxLength} znakova.";
        return null;
    }

    /// <summary>Greška u napomeni uz prisustvo, ili <c>null</c>.</summary>
    public static string? CheckNote(string? note) =>
        note?.Trim().Length > NoteMaxLength
            ? $"Napomena može imati najviše {NoteMaxLength} znakova."
            : null;

    /// <summary>
    /// Datum dana samo u obliku gggg-mm-dd (npr. 2026-11-07). Drugi oblici, kao 07.11.2026,
    /// se odbijaju, jer bi se inače mogli protumačiti kao drugi datum.
    /// </summary>
    public static bool TryParseDay(string? value, out DateOnly date) =>
        DateOnly.TryParseExact(value, DateFormat, CultureInfo.InvariantCulture, DateTimeStyles.None, out date);

    private static bool IsSupportedYear(DateTime value) =>
        value.Year >= FirstYear && value.Year <= LastYear;
}
