using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace Domain.Models;

public static class ContributionCreateErrors
{
    public const string TaskRequired = "doprinos.zaduzenje_obavezno";
    public const string AuthorRequired = "doprinos.autor_obavezan";
    public const string PhaseRequired = "doprinos.faza_obavezna";
    public const string DescriptionRequired = "doprinos.opis_obavezan";
    public const string EvidenceEmpty = "doprinos.dokaz_prazan";
    public const string EvidenceLinkAndFile = "doprinos.dokaz_veza_i_datoteka";
    public const string EvidenceInvalidLink = "doprinos.dokaz_neispravna_veza";
}
