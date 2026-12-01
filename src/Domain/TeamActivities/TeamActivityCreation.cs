namespace Domain.TeamActivities;

/// <summary>
/// Rezultat kreiranja timske aktivnosti. Domen ne baca izuzetke za neispravne podatke,
/// već vraća grešku koju sloj iznad prevodi u odgovor klijentu.
/// </summary>
public sealed record TeamActivityCreation(TeamActivity? TeamActivity, string? Error)
{
    public bool IsSuccess => TeamActivity is not null;

    public static TeamActivityCreation Success(TeamActivity groupActivity) =>
        new(groupActivity, null);

    public static TeamActivityCreation Failure(string error) =>
        new(null, error);
}
