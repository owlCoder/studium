namespace Domain.Users;

public static class UserErrors
{
    public const string InvalidTargetUserId =
        "ID korisnika za deaktivaciju nije ispravan.";

    public const string ActorNotAuthenticated =
        "Akter nije autentifikovan ili njegov nalog ne postoji.";

    public const string ActorNotAuthorized =
        "Samo aktivan administrator može da deaktivira nalog.";

    public const string UserNotFound =
        "Korisnik koji treba da se deaktivira nije pronađen.";

    public const string UserAlreadyInactive =
        "Korisnički nalog je već deaktiviran.";

    public const string LastActiveAdministrator =
        "Nije moguće deaktivirati poslednjeg aktivnog administratora.";

    public const string RequestCancelled =
        "Zahtev za deaktivaciju je otkazan.";
}
