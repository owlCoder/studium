using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using Domain.Common;
using Domain.Models;

namespace Application.Contributions;

public sealed class SupplementContributionHandler
{
    private readonly IContributionReader _reader;
    private readonly IContributionUpdater _updater;
    private readonly IPhaseLockChecker _phases;

    public SupplementContributionHandler(
        IContributionReader reader,
        IContributionUpdater updater,
        IPhaseLockChecker phases)
    {
        _reader = reader;
        _updater = updater;
        _phases = phases;
    }

    public Result Handle(
        Guid contributionId,
        Guid authorId,
        string description,
        IEnumerable<Evidence> evidence)
    {
        var contribution = _reader.GetById(contributionId);
        if (authorId == Guid.Empty || contribution is null || contribution.AuthorId != authorId)
            return Result.Failure("Doprinos ne postoji ili nemate pravo pristupa.");

        if (_phases.IsLocked(contribution.PhaseId))
            return Result.Failure("Faza je zaključana.");

        if (!contribution.Supplement(authorId, description, evidence, out var error))
            return Result.Failure(error);

        _updater.Save(contribution);
        return Result.Success();
    }
}
