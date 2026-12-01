using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using Domain.Models;
using Application.Results.TeamTask;

namespace Application.Interfaces.Repositories;

public interface ITeamMembershipReader
{
    bool TeamExists(Guid teamId);
    bool IsMember(Guid teamId,Guid memberId);
}
