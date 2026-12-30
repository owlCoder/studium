using Domain.Common;

namespace Domain.Users;

/// <summary>ST-002: heš lozinke i vraćanje naloga iz trajnog skladišta.</summary>
public sealed partial class User
{
    /// <summary>Heš lozinke, ili null dok korisnik ne postavi prvu lozinku. Sama lozinka se nigde ne čuva.</summary>
    public string? PasswordHash { get; private set; }

    public Result SetPasswordHash(string passwordHash)
    {
        if (string.IsNullOrWhiteSpace(passwordHash))
        {
            return Result.Failure(PasswordErrorCodes.PasswordHashRequired);
        }

        PasswordHash = passwordHash;
        return Result.Success();
    }

    /// <summary>
    /// Pravi korisnika iz sačuvanih podataka. Osnovna pravila proverava <see cref="Create"/>,
    /// pa neispravan zapis ne može da postane korisnik.
    /// </summary>
    public static Result<User> Restore(
        Guid id,
        string firstName,
        string lastName,
        string username,
        UserRole role,
        string? email,
        bool isEmailConfirmed,
        UserStatus status,
        bool isActivated,
        DateTimeOffset? activatedAtUtc,
        string? passwordHash)
    {
        if (!Enum.IsDefined(status))
        {
            return Result<User>.Failure(PasswordErrorCodes.UserStatusInvalid);
        }

        var created = Create(id, firstName, lastName, username, role, email);
        if (created.Value is not User user)
        {
            return created;
        }

        user.IsEmailConfirmed = isEmailConfirmed;
        user.Status = status;
        user.IsActivated = isActivated;
        user.ActivatedAtUtc = activatedAtUtc;
        user.PasswordHash = string.IsNullOrWhiteSpace(passwordHash) ? null : passwordHash;
        return created;
    }
}
