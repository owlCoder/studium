using System;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using Domain.Courses;

namespace Application.Courses;

/// <summary>
/// Čita samo demonstracione podatke. Kasnije ugovore oblikovati prema zahtevima.
/// </summary>
public interface ICourseReader
{
    Task<IReadOnlyList<Course>> ListAsync(CancellationToken cancellationToken = default);

    Task<Course?> FindByIdAsync(Guid id, CancellationToken cancellationToken = default);
}
