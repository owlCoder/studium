namespace Domain.Users;

public sealed partial class User
{
    public bool IsEmailConfirmed { get; private set; }

    public void UpdateEmail(string? email)
    {
        if (string.IsNullOrWhiteSpace(email))
        {
            Email = null;
            IsEmailConfirmed = false;
            return;
        }

        var trimmed = email.Trim().ToLowerInvariant();

        if (!trimmed.Contains('@') ||
            trimmed.StartsWith('@') ||
            trimmed.EndsWith('@') ||
            trimmed.Count(c => c == '@') != 1 ||
            trimmed.Any(char.IsWhiteSpace))
        {
            throw new ArgumentException("Email nije u ispravnom formatu.", nameof(email));
        }

        // Svaka promjena email adrese zahtijeva novu potvrdu
        if (!string.Equals(Email, trimmed, StringComparison.Ordinal))
        {
            Email = trimmed;
            IsEmailConfirmed = false;
        }
    }

    public void ConfirmEmail()
    {
        if (string.IsNullOrWhiteSpace(Email))
        {
            throw new InvalidOperationException("Korisnik nema unesenu adresu elektronske pošte za potvrdu.");
        }

        if (IsEmailConfirmed)
        {
            throw new InvalidOperationException("Adresa elektronske pošte je već potvrđena.");
        }

        IsEmailConfirmed = true;
    }
}
