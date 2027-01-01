using Domain.Common;

namespace Domain.Users;

public sealed partial class User
{
    public bool IsEmailConfirmed { get; private set; }

    /// <summary>
    /// Postavlja (normalizovanu) adresu e-pošte bez izuzetaka. Neispravan format vraća
    /// UserErrorCodes.EmailInvalid, a postojeća adresa ostaje nepromenjena.
    /// </summary>
    public Result TryUpdateEmail(string? email)
    {
        if (string.IsNullOrWhiteSpace(email))
        {
            Email = null;
            IsEmailConfirmed = false;
            return Result.Success();
        }

        var trimmed = email.Trim().ToLowerInvariant();

        if (!EmailFormat.IsValid(trimmed))
        {
            return Result.Failure(UserErrorCodes.EmailInvalid);
        }

        // Svaka promjena email adrese zahtijeva novu potvrdu
        if (!string.Equals(Email, trimmed, StringComparison.Ordinal))
        {
            Email = trimmed;
            IsEmailConfirmed = false;
        }

        return Result.Success();
    }

    /// <summary>
    /// Zadržano zbog postojećeg pozivaoca (SetUserEmailHandler) koji očekuje izuzetak.
    /// Novi kod koristi TryUpdateEmail.
    /// </summary>
    ///
    // TODO(ST-001): SetUserEmailHandler treba da pređe na TryUpdateEmail; posle toga obrisati ovaj omotač.
    public void UpdateEmail(string? email)
    {
        var result = TryUpdateEmail(email);
        if (result.IsFailure)
        {
            throw new ArgumentException("Email nije u ispravnom formatu.", nameof(email));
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
