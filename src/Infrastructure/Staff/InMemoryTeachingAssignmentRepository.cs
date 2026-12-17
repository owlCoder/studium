using Application.Staff;
using Domain.Staff;

namespace Infrastructure.Staff;

public sealed class InMemoryTeachingAssignmentRepository : ITeachingAssignmentRepository
{
    private readonly List<TeachingAssignment> _assignments = new();
    private readonly object _lock = new();

    public Task<TeachingAssignment?> GetActiveAsync(
        Guid offeringId, Guid userId, CancellationToken cancellationToken = default)
    {
        lock (_lock)
        {
            var found = _assignments.FirstOrDefault(a =>
                a.IsActive && a.OfferingId == offeringId && a.UserId == userId);
            return Task.FromResult(found);
        }
    }

    public Task<IReadOnlyList<TeachingAssignment>> ListActiveByOfferingAsync(
        Guid offeringId, CancellationToken cancellationToken = default)
    {
        lock (_lock)
        {
            IReadOnlyList<TeachingAssignment> active = _assignments
                .Where(a => a.IsActive && a.OfferingId == offeringId)
                .ToList();
            return Task.FromResult(active);
        }
    }

    /// <summary>Svi redovi izvođenja, uključujući uklonjene (za proveru autorstva).</summary>
    public Task<IReadOnlyList<TeachingAssignment>> ListAllByOfferingAsync(
        Guid offeringId, CancellationToken cancellationToken = default)
    {
        lock (_lock)
        {
            IReadOnlyList<TeachingAssignment> all = _assignments
                .Where(a => a.OfferingId == offeringId)
                .ToList();
            return Task.FromResult(all);
        }
    }

    public Task<bool> TryAddAsync(
        TeachingAssignment assignment, CancellationToken cancellationToken = default)
    {
        lock (_lock)
        {
            // Provera i upis pod istim lock-om: dva istovremena zahteva ne mogu oba da prođu.
            if (_assignments.Any(a =>
                    a.IsActive && a.OfferingId == assignment.OfferingId && a.UserId == assignment.UserId))
            {
                return Task.FromResult(false);
            }

            _assignments.Add(assignment);
            return Task.FromResult(true);
        }
    }

    public Task<bool> UpdateAsync(
        TeachingAssignment assignment, CancellationToken cancellationToken = default)
    {
        lock (_lock)
        {
            var index = _assignments.FindIndex(a => a.Id == assignment.Id);
            if (index < 0)
            {
                return Task.FromResult(false);
            }

            _assignments[index] = assignment;
            return Task.FromResult(true);
        }
    }

    public Task<bool> ReplaceAsync(
         TeachingAssignment removed, TeachingAssignment newResponsible, CancellationToken cancellationToken = default)
    {
        lock (_lock)
        {
            // Sve provjere idu prije prvog upisa: ako nešto nije u redu, ništa se ne mijenja.
            var oldIndex = _assignments.FindIndex(a => a.Id == removed.Id && a.IsActive);
            var existingIndex = _assignments.FindIndex(a => a.Id == newResponsible.Id);
            var existingWasRemoved = existingIndex >= 0 && !_assignments[existingIndex].IsActive;
            var hasOtherAssignment = _assignments.Any(a =>
                a.IsActive && a.Id != newResponsible.Id
                && a.OfferingId == newResponsible.OfferingId && a.UserId == newResponsible.UserId);

            if (oldIndex < 0 || existingWasRemoved || hasOtherAssignment)
            {
                return Task.FromResult(false);
            }

            _assignments[oldIndex] = removed;
            if (existingIndex >= 0)
            {
                _assignments[existingIndex] = newResponsible;
            }
            else
            {
                _assignments.Add(newResponsible);
            }

            return Task.FromResult(true);
        }
    }
}
