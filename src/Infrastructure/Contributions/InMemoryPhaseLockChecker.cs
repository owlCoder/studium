using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using Application.Contributions;

namespace Infrastructure.Contributions;

public sealed class InMemoryPhaseLockChecker : IPhaseLockChecker
{
    private readonly HashSet<Guid> _lockedPhaseIds;

    public InMemoryPhaseLockChecker(IEnumerable<Guid> lockedPhaseIds)
    {
        _lockedPhaseIds = new HashSet<Guid>(lockedPhaseIds);
    }

    public bool IsLocked(Guid phaseId)
    {
        return _lockedPhaseIds.Contains(phaseId);
    }
}
