using System.Security.Claims;
using Api.Identity;
using Application.TeachingSessions;

namespace Api.TeachingSessions;

/// <summary>
/// Termine i prisustvo izvođenja unose i menjaju samo nastavnici i asistenti angažovani
/// baš na tom izvođenju (<see cref="ITeachingStaffAccess"/>). Ostali prijavljeni korisnici,
/// i studenti, dobijaju 403, a ništa se ne menja.
/// </summary>
internal static class TeachingAccess
{
    /// <returns><c>null</c> kada korisnik predaje na izvođenju; inače 401 ili 403.</returns>
    public static async Task<IResult?> CheckAsync(
        ClaimsPrincipal user,
        Guid offeringId,
        ITeachingStaffAccess staff,
        CancellationToken cancellationToken)
    {
        if (!user.TryGetSessionUserId(out var userId))
            return Results.Unauthorized();

        return await staff.TeachesOfferingAsync(userId, offeringId, cancellationToken)
            ? null
            : TeachingProblems.Forbidden();
    }
}
