using Domain.Topics;

namespace Application.Topics;

public enum SetTopicCapacityStatus
{
    Saved,
    InvalidRequest,
    Forbidden,
    TopicNotFound,
    Canceled
}

public sealed class SetTopicCapacityResult
{
    private SetTopicCapacityResult(
        SetTopicCapacityStatus status,
        TopicCapacity? capacity,
        string error)
    {
        Status = status;
        Capacity = capacity;
        Error = error;
    }

    public SetTopicCapacityStatus Status { get; }

    /// <summary>Sačuvana vrednost; postavljena samo kad je <see cref="IsSuccess"/> tačno.</summary>
    public TopicCapacity? Capacity { get; }

    public string Error { get; }

    public bool IsSuccess => Status == SetTopicCapacityStatus.Saved;

    public static SetTopicCapacityResult Saved(TopicCapacity capacity) =>
        new(SetTopicCapacityStatus.Saved, capacity, string.Empty);

    public static SetTopicCapacityResult InvalidRequest(string error) =>
        new(SetTopicCapacityStatus.InvalidRequest, null, error);

    public static SetTopicCapacityResult Forbidden() =>
        new(SetTopicCapacityStatus.Forbidden, null,
            "Nemate pravo da određujete broj dodela ove teme.");

    public static SetTopicCapacityResult TopicNotFound() =>
        new(SetTopicCapacityStatus.TopicNotFound, null, "Projektna tema ne postoji.");

    public static SetTopicCapacityResult Canceled() =>
        new(SetTopicCapacityStatus.Canceled, null,
            "Zahtev je otkazan pre čuvanja broja dodela teme.");
}
