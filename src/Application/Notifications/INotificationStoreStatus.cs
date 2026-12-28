using Domain.Common;

namespace Application.Notifications;

/// <summary>
/// Da li je skladište obaveštenja (D1) ispravno i dostupno (ST-017, zahtevi 4.1 i 4.3).
/// Odvojeno od čitanja i upisa, da bi handler razlikovao "nema obaveštenja" od
/// "skladište ne radi" bez menjanja postojećih portova (ISP, OCP).
/// </summary>
public interface INotificationStoreStatus
{
    /// <summary>Uspeh ako skladište radi; neuspeh sa porukom ako ne može da se pročita.</summary>
    Task<Result> CheckAsync(CancellationToken cancellationToken = default);
}
