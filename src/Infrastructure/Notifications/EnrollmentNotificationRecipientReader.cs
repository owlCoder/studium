using Application.Interfaces;
using Application.Notifications;

namespace Infrastructure.Notifications;

/// <summary>
/// Adapter koji primaoce obaveštenja čita iz upisa studenata (ST-006).
/// </summary>
public sealed class EnrollmentNotificationRecipientReader : INotificationRecipientReader
{
    private readonly IEnrollmentRepository _enrollments;

    public EnrollmentNotificationRecipientReader(IEnrollmentRepository enrollments)
    {
        _enrollments = enrollments;
    }

    public async Task<IReadOnlyList<Guid>> ListActiveStudentsAsync(
        Guid offeringId,
        CancellationToken cancellationToken = default)
    {
        var enrollments = await _enrollments.GetEnrollmentsByOfferingAsync(offeringId);

        if (enrollments is null)
            return Array.Empty<Guid>();

        return enrollments
            .Where(e => e.IsActive)
            .Select(e => e.StudentId)
            .Distinct()
            .ToList();
    }
}
