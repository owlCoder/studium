using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using Domain.Models;

namespace Application.Contributions;

public static class CreateContributionErrorCodes
{
    public const string RequestRequired = "doprinos.zahtev_obavezan";
    public const string NotTeamMember = "doprinos.nije_clan_tima";
    public const string PhaseLocked = "doprinos.faza_zakljucana";

    public static string MessageFor(string code) => code switch
    {
        RequestRequired => "Zahtev za evidentiranje doprinosa nije zadat.",
        ContributionErrorCodes.UserRequired => "Za evidentiranje doprinosa potrebna je prijava.",
        NotTeamMember => "Niste član tima kome pripada ovo zaduženje.",
        PhaseLocked => "Faza je zaključana; doprinos se više ne može evidentirati.",
        ContributionCreateErrors.TaskRequired => "Doprinos mora biti vezan za zaduženje.",
        ContributionCreateErrors.AuthorRequired => "Autor doprinosa nije zadat.",
        ContributionCreateErrors.PhaseRequired => "Faza doprinosa nije zadata.",
        ContributionCreateErrors.DescriptionRequired => "Opis urađenog posla je obavezan.",
        ContributionCreateErrors.EvidenceEmpty => "Dokaz mora biti veza ili datoteka.",
        ContributionCreateErrors.EvidenceLinkAndFile => "Dokaz može biti ili veza ili datoteka, ne oboje.",
        ContributionCreateErrors.EvidenceInvalidLink => "Veza mora biti ispravna http ili https adresa.",
        _ => "Evidentiranje doprinosa nije uspelo."
    };
}
