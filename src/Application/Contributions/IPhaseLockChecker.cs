using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace Application.Contributions;

public interface IPhaseLockChecker
{
    bool IsLocked(Guid phaseId);
}
