using Domain.Models;

namespace Application.Contributions;

public interface IContributionReader
{
    Contribution? GetById(Guid id);
    IReadOnlyList<Contribution> GetByAuthor(Guid authorId);
    IReadOnlyList<Contribution> GetAll();
}
