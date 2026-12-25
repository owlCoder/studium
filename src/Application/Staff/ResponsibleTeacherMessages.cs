using Domain.Staff;

namespace Application.Staff;

/// <summary>
/// ST-005 (odgovorni nastavnik): pretvara kod greške iz <see cref="ResponsibleTeacherErrorCodes"/> u jasno objašnjenje
/// za korisnika: zašto radnja nije dozvoljena i šta treba da uradi. Domen vraća samo kod; tekst je ovde,
/// da bi ga svaki ulaz (konzola, API, web) prikazao isto.
/// </summary>
public static class ResponsibleTeacherMessages
{
    public const string Unknown = "Radnja nije dozvoljena. Obratite se administratoru.";

    public static string Explain(string errorCode) => errorCode switch
    {
        ResponsibleTeacherErrorCodes.CannotRemoveSelf =>
            "Ne možete ukloniti sebe jer ste jedini odgovorni nastavnik na ovom aktivnom izvođenju. " +
            "Zamolite administratora da prvo dodeli drugog odgovornog nastavnika, a zatim ponovo pokušajte.",
        ResponsibleTeacherErrorCodes.LastResponsibleTeacher =>
            "Ovo je poslednji odgovorni nastavnik na aktivnom izvođenju, a izvođenje mora imati bar jednog. " +
            "Prvo dodelite drugog odgovornog nastavnika, pa tek onda uklonite ovog.",
        ResponsibleTeacherErrorCodes.AlreadyAssigned =>
            "Korisnik je već angažovan na ovom izvođenju. Ako treba da promeni ulogu, prvo ga uklonite pa ponovo dodajte.",
        ResponsibleTeacherErrorCodes.AssignmentNotActive =>
            "Ovo angažovanje je već uklonjeno, pa nema šta da se uklanja. Osvežite spisak nastavnog osoblja.",
        ResponsibleTeacherErrorCodes.AssignmentRequired =>
            "Angažovanje nije pronađeno na ovom izvođenju. Osvežite spisak nastavnog osoblja i pokušajte ponovo.",
        ResponsibleTeacherErrorCodes.NotAdministrator =>
            "Samo administrator može dodeliti ili zameniti odgovornog nastavnika.",
        ResponsibleTeacherErrorCodes.OnlyAdministratorRemoves =>
            "Odgovornog nastavnika uklanja samo administrator.",
        ResponsibleTeacherErrorCodes.OfferingNotFound =>
            "Izvođenje predmeta nije pronađeno. Osvežite spisak izvođenja i pokušajte ponovo.",
        ResponsibleTeacherErrorCodes.OfferingClosed =>
            "Izvođenje je završeno ili arhivirano, pa se odgovorni nastavnik više ne može menjati. " +
            "Izaberite izvođenje koje je u pripremi ili aktivno.",
        ResponsibleTeacherErrorCodes.UserNotFound =>
            "Izabrani korisnik ne postoji. Osvežite spisak korisnika i izaberite drugog nastavnika.",
        ResponsibleTeacherErrorCodes.UserInactive =>
            "Nalog izabranog korisnika je deaktiviran. Aktivirajte nalog ili izaberite drugog nastavnika.",
        ResponsibleTeacherErrorCodes.UserNotTeacher =>
            "Izabrani korisnik nema ulogu nastavnika, pa ne može biti odgovorni nastavnik. " +
            "Izaberite korisnika sa ulogom nastavnika.",
        ResponsibleTeacherErrorCodes.CurrentResponsibleNotFound =>
            "Osoba koju menjate nije odgovorni nastavnik na ovom izvođenju. " +
            "Osvežite spisak nastavnog osoblja i pokušajte ponovo.",
        ResponsibleTeacherErrorCodes.AlreadyResponsible =>
            "Izabrani nastavnik je već odgovorni nastavnik na ovom izvođenju. Izaberite drugog nastavnika.",
        _ => Unknown
    };
}
