namespace Domain.Enrollments;

/// <summary>
/// Članstvo studenta na izvođenju (US-7.1). Prekid ne briše zapis, već menja status,
/// da bi istorija ostala sačuvana. Model samo čuva stanje; ulaz proverava slučaj upotrebe.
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

    public void Terminate()
    {
        Status = MembershipStatus.Terminated;
    }
}
