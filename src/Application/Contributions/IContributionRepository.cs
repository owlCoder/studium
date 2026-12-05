using Domain.Models;

namespace Application.Contributions;

public interface IContributionRepository
{
    Contribution? GetById(Guid id);
    void Save(Contribution contribution);
}
