using Domain.Models;

namespace Application.Contributions;

/// <summary>Port za čitanje doprinosa. Pravo pristupa se NE proverava ovde, već u <see cref="ContributionReadService"/>.</summary>
public interface IContributionReader
{
    Contribution? GetById(Guid id);
    IReadOnlyList<Contribution> GetByAuthor(Guid authorId);
    IReadOnlyList<Contribution> GetAll();
}
