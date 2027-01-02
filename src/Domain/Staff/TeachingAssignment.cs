using Domain.Common;

namespace Domain.Staff;

public sealed class TeachingAssignment
{
    public TeachingAssignment() { }

    public TeachingAssignment(Guid id, Guid offeringId, Guid userId, Responsibility responsibility) : this(id, offeringId, userId, responsibility, Guid.Empty, DateTimeOffset.MinValue) { }

    public TeachingAssignment(Guid id, Guid offeringId, Guid userId, Responsibility responsibility, Guid removedBy, DateTimeOffset removedAt)
    {
        Id = id;
        OfferingId = offeringId;
        UserId = userId;
        Responsibility = responsibility;
        RemovedBy = removedBy;
        RemovedAt = removedAt;
    }

    public Guid Id { get; }
    public Guid OfferingId { get; }
    public Guid UserId { get; }
    public Responsibility Responsibility { get; } = Responsibility.Unknown;
    public Guid RemovedBy { get; }
    public DateTimeOffset RemovedAt { get; } = DateTimeOffset.MinValue;

    public bool IsActive => RemovedBy == Guid.Empty;

    /// <summary>Angažovanje je ispravno kad su zadati zapis, izvođenje i korisnik, a uloga je poznata.</summary>
    public Result Validate()
    {
        var valid = Id != Guid.Empty
            && OfferingId != Guid.Empty
            && UserId != Guid.Empty
            && Responsibility != Responsibility.Unknown
            && Enum.IsDefined(Responsibility);

        return valid ? Result.Success() : Result.Failure(TeachingAssignmentErrorCodes.InvalidAssignment);
    }
}
