namespace Application.Auth;

/// <summary>Ishod aktivacije naloga (ST-002).</summary>
public enum ActivateAccountResult
{
    /// <summary>Lozinka je postavljena, token je poništen.</summary>
    Success,

    /// <summary>Prazno korisničko ime, token ili lozinka.</summary>
    InvalidInput,

    /// <summary>Lozinka ne ispunjava minimalne uslove.</summary>
    InvalidPassword,

    /// <summary>
    /// Nepoznat korisnik, pogrešan, istekao ili već iskorišćen token, ili deaktiviran nalog.
    /// Namerno isti odgovor, da se ne otkriva stanje naloga.
    /// </summary>
    InvalidToken
}