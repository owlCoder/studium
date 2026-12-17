using Domain.Common;

namespace Domain.Enrollments;

/// <summary>
/// Članstvo studenta na izvođenju (US-7.1). Prekid ne briše zapis, već menja status,
/// da bi istorija ostala sačuvana. Ispravnost proverava <see cref="Validate"/>; čitač preskače neispravne zapise.
/// </summary>
public sealed class Membership
{
    public Guid Id { get; }
    public Guid StudentId { get; }
    public Guid OfferingId { get; }
    public MembershipStatus Status { get; private set; }

    public bool IsActive => Status == MembershipStatus.Active;

    public Membership(Guid id, Guid studentId, Guid offeringId, MembershipStatus status = MembershipStatus.Active)
    {
        Id = id;
        StudentId = studentId;
        OfferingId = offeringId;
        Status = status;
    }

    public Result Validate()
    {
        if (Id == Guid.Empty)
        {
            return Result.Failure(MembershipErrorCodes.MembershipRequired);
        }
        if (StudentId == Guid.Empty)
        {
            return Result.Failure(MembershipErrorCodes.StudentRequired);
        }
        if (OfferingId == Guid.Empty)
        {
            return Result.Failure(MembershipErrorCodes.OfferingRequired);
        }

        return Result.Success();
    }

    public void Terminate()
    {
        Status = MembershipStatus.Terminated;
    }
}
