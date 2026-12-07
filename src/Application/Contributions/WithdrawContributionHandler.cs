using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using Domain.Common;

namespace Application.Contributions;

public sealed class WithdrawContributionHandler
{
    private readonly IContributionReader _reader;
    private readonly IContributionRemover _remover;
    private readonly IPhaseLockChecker _phases;

    public WithdrawContributionHandler(
        IContributionReader reader,
        IContributionRemover remover,
        IPhaseLockChecker phases)
    {
        _reader = reader;
        _remover = remover;
        _phases = phases;
    }

    public Result Handle(Guid contributionId, Guid authorId)
    {
        var contribution = _reader.GetById(contributionId);
        if (authorId == Guid.Empty || contribution is null || contribution.AuthorId != authorId)
            return Result.Failure("Doprinos ne postoji ili nemate pravo pristupa.");

        if (_phases.IsLocked(contribution.PhaseId))
            return Result.Failure("Faza je zaključana.");

        if (!contribution.Withdraw(authorId, out var error))
            return Result.Failure(error);

        _remover.SaveWithdrawal(contribution);
        return Result.Success();
    }
}
