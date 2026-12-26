using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

using Domain.Activities;

namespace Application.Activities;

/// <summary>
/// Stabilni kodovi neuspeha za otvorene aktivnosti (US-7.3, US-7.9).
/// Kod se ne menja kada se promeni tekst poruke.
/// </summary>
public static class OpenActivityErrorCodes
{
    public const string StudentRequired = ActivityErrorCodes.StudentRequired;
    public const string OfferingRequired = ActivityErrorCodes.OfferingRequired;
    public const string ActivityRequired = ActivityErrorCodes.ActivityRequired;
    public const string ActivityTypeRequired = ActivityErrorCodes.ActivityTypeRequired;
    public const string SubmissionRequired = ActivityErrorCodes.SubmissionRequired;
    public const string ActivityNotFound = "ActivityNotFound";
    public const string RequestCancelled = "RequestCancelled";

    public const string StorageUnavailable = "ActivitiesStorageUnavailable";
}
