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
}
