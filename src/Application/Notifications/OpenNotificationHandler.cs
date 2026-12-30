using Application.Access;
using Domain.Notifications;

namespace Application.Notifications;

/// <summary>
/// Otvaranje obaveštenja i prelazak na izvor (ST-017, KT2 US-07).
/// Otvaranje uvek označi obaveštenje kao pročitano. Veza ka izvoru vraća se
/// samo kada izvor postoji, nije povučen i korisnik i dalje ima pristup.
/// Tuđe obaveštenje dobija isti odgovor kao nepostojeće. Ne baca izuzetke.
/// Sprint 3, US-04: pre čitanja proverava da li skladište radi, pa se
/// "skladište ne radi" (Unavailable) razlikuje od "obaveštenje nije pronađeno" (NotFound).
/// </summary>
public sealed class OpenNotificationHandler
{
    private readonly INotificationReader _reader;
    private readonly INotificationWriter _writer;
    private readonly ISourceStateReader _sources;
    private readonly IContentAccessPolicy _access;
    private readonly INotificationStoreStatus _status;

    /// <summary>Bez provere statusa (npr. konzolni demo nad memorijom, koja uvek radi).</summary>
    public OpenNotificationHandler(
        INotificationReader reader,
        INotificationWriter writer,
        ISourceStateReader sources,
        IContentAccessPolicy access)
        : this(reader, writer, sources, access, NotificationStoreAlwaysAvailable.Instance)
    {
    }

    public OpenNotificationHandler(
        INotificationReader reader,
        INotificationWriter writer,
        ISourceStateReader sources,
        IContentAccessPolicy access,
        INotificationStoreStatus status)
    {
        _reader = reader;
        _writer = writer;
        _sources = sources;
        _access = access;
        _status = status ?? NotificationStoreAlwaysAvailable.Instance;
    }

    public async Task<OpenNotificationResult> HandleAsync(
        Guid notificationId,
        UserContext? user,
        CancellationToken cancellationToken = default)
    {
        if (user is null)
            return OpenNotificationResult.NotFound();

        var status = await _status.CheckAsync(cancellationToken);
        if (!status.IsSuccess)
            return OpenNotificationResult.Unavailable();

        var notification = await _reader.GetByIdAsync(notificationId, cancellationToken);
        if (notification is null || notification.RecipientId != user.UserId)
            return OpenNotificationResult.NotFound();

        if (!notification.IsRead)
        {
            notification.MarkAsRead();
            var saved = await _writer.SaveAsync(notification, cancellationToken);
            if (!saved)
                return OpenNotificationResult.NotFound(); // obaveštenje više nije u skladištu
        }

        var state = await _sources.GetAsync(notification.Source, cancellationToken);
        if (state is null || state.State == ContentState.Withdrawn)
            return OpenNotificationResult.Withdrawn();

        var canView = await _access.CanViewAsync(user, state.OfferingId, state.State, cancellationToken);
        if (!canView)
            return OpenNotificationResult.NoAccess();

        return OpenNotificationResult.Opened(notification.Source);
    }
}
