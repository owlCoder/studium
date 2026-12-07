namespace Domain.Notifications;

/// <summary>
/// Veza obaveštenja ka izvornom zapisu. Veza ne daje pravo pristupa izvoru;
/// pristup se proverava posebno pri otvaranju (ST-017).
/// Ispravnost veze proverava <see cref="Notification.Create"/>, bez izuzetaka.
/// </summary>
public sealed record SourceReference(SourceType Type, Guid Id);
