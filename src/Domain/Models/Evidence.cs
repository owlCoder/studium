using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace Domain.Models;

public class Evidence
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public string FilePath { get; set; } = string.Empty;
    public string Link { get; set; } = string.Empty;
    public DateTime AddedAt {  get; set; } = DateTime.Now;

    public bool IsLink => !string.IsNullOrEmpty(Link);

    public bool IsValid(out string errorCode)
    {
        bool hasLink = !string.IsNullOrWhiteSpace(Link);
        bool hasFile = !string.IsNullOrWhiteSpace(FilePath);

        if (!hasLink && !hasFile)
        {
            errorCode = ContributionCreateErrors.EvidenceEmpty;
            return false;
        }

        if (hasLink && hasFile)
        {
            errorCode = ContributionCreateErrors.EvidenceLinkAndFile;
            return false;
        }

        if (hasLink && !IsHttpUrl(Link))
        {
            errorCode = ContributionCreateErrors.EvidenceInvalidLink;
            return false;
        }

        errorCode = string.Empty;
        return true;
    }

    private static bool IsHttpUrl(string value) =>
        Uri.TryCreate(value.Trim(), UriKind.Absolute, out Uri? uri)
        && (uri.Scheme == Uri.UriSchemeHttp || uri.Scheme == Uri.UriSchemeHttps);

}
