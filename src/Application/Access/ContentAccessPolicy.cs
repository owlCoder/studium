namespace Application.Access;

/// <summary>
/// Pravila pristupa sadržaju izvođenja (ST-018, KT2 US-09).
/// Student vidi samo objavljen sadržaj izvođenja na kome ima aktivan upis.
/// Ne baca izuzetke: neispravan korisnik, izvođenje ili stanje znači "ne sme".
/// </summary>
public sealed class ContentAccessPolicy : IContentAccessPolicy
{
    private readonly IMembershipReader _memberships;

    public ContentAccessPolicy(IMembershipReader memberships)
    {
        _memberships = memberships;
    }

    public async Task<bool> CanViewAsync(
        UserContext user,
        Guid offeringId,
        ContentState state,
        CancellationToken cancellationToken = default)
    {
        if (user?.IsValid != true || offeringId == Guid.Empty || !Enum.IsDefined(state))
            return false;

        return user.Role switch
        {
            UserRole.Student => await StudentCanViewAsync(user.UserId, offeringId, state, cancellationToken),
            _ => false
        };
    }

    /// <summary>
    /// Student: samo objavljeno, i samo uz aktivan upis. Nacrt i povučeno se ne proveravaju dalje.
    /// </summary>
    private async Task<bool> StudentCanViewAsync(
        Guid userId,
        Guid offeringId,
        ContentState state,
        CancellationToken cancellationToken)
    {
        if (state != ContentState.Published)
            return false;

        return await _memberships.IsActiveStudentAsync(userId, offeringId, cancellationToken);
    }
}
