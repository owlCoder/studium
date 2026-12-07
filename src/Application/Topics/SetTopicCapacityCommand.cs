namespace Application.Topics;

/// <summary>
/// Zahtev za određivanje broja raspoloživih dodela teme. Identitet nastavnika
/// se ne prosleđuje u zahtevu; proverava ga <see cref="ITopicCapacityAccess"/>.
/// </summary>
public sealed class SetTopicCapacityCommand
{
    public SetTopicCapacityCommand(Guid topicId, int capacity)
    {
        TopicId = topicId;
        Capacity = capacity;
    }

    public Guid TopicId { get; }

    public int Capacity { get; }
}
