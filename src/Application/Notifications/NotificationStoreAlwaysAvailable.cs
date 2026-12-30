using Domain.Common;

namespace Application.Notifications;

/// <summary>
/// Status skladišta kada nije zadat: smatra se da skladište radi (sprint 3, US-04).
/// Koriste ga handler-i obaveštenja u starim konstruktorima, da postojeći pozivi
/// (konzolni demo, testovi) rade bez izmena.
/// </summary>
internal sealed class NotificationStoreAlwaysAvailable : INotificationStoreStatus
{
    public static readonly NotificationStoreAlwaysAvailable Instance = new();

    private NotificationStoreAlwaysAvailable()
    {
    }

    public Task<Result> CheckAsync(CancellationToken cancellationToken = default) =>
        Task.FromResult(Result.Success());
}
