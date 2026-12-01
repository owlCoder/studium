using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace Application.Activities;

/// <summary>
/// Stabilni kodovi neuspeha za otvorene aktivnosti (US-7.3, US-7.9).
/// Kod se ne menja kada se promeni tekst poruke.
/// </summary>
public static class OpenActivityErrorCodes
{
    public const string StudentRequired = "StudentRequired";
    public const string OfferingRequired = "OfferingRequired";
    public const string ActivityRequired = "ActivityRequired";
    public const string ActivityTypeRequired = "ActivityTypeRequired";
    public const string SubmissionRequired = "SubmissionRequired";
    public const string ActivityNotFound = "ActivityNotFound";
    public const string RequestCancelled = "RequestCancelled";
}
