namespace ConsoleUi.Materials;

/// <summary>
/// Tumači odgovor na pitanje „(d/N)” u konzolnim formama za materijale i fascikle (ST-009, ST-010).
/// Podrazumevani odgovor je „ne”: potvrda su samo „d” i „da”, bez razlike velikih i malih slova.
/// Prazan red, kraj ulaza (<c>null</c>) i svaki drugi odgovor nisu potvrda.
/// </summary>
public static class ConfirmationAnswer
{
    public static bool IsConfirmed(string? answer) =>
        answer?.Trim().ToLowerInvariant() is "d" or "da";
}
