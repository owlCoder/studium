namespace Application.Topics;

public enum TopicCapacityAccess
{
    Allowed,
    Denied,
    TopicNotFound
}

/// <summary>
/// Port za proveru da li trenutni korisnik sme da određuje broj dodela konkretne
/// teme: nastavnik angažovan na izvođenju kome tema pripada (pravila 2.1 i 2.2).
/// Implementacija zavisi od zapisa teme (ST-022, kreiranje teme), koji još ne postoji.
/// </summary>
public interface ITopicCapacityAccess
{
    Task<TopicCapacityAccess> CheckAsync(
        Guid topicId,
        CancellationToken cancellationToken = default);
}
