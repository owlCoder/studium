namespace Domain.Activities;

/// <summary>Stabilni kodovi neispravnog ulaza za aktivnosti, predaje i pojedinačne rokove (US-7.3, US-7.9).</summary>
public static class ActivityErrorCodes
{
    public const string ActivityRequired = "ActivityRequired";
    public const string OfferingRequired = "OfferingRequired";
    public const string ActivityTypeRequired = "ActivityTypeRequired";
    public const string SubmissionRequired = "SubmissionRequired";
    public const string StudentRequired = "StudentRequired";
}
