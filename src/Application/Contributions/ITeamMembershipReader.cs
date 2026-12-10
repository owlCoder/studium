using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace Application.Contributions;

public interface ITeamMembershipReader
{
    bool IsTeamMember(Guid studentId, Guid taskId);
}
