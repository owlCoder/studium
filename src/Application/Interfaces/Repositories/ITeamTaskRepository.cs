using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using Domain.Models;
using Application.Results.TeamTask;

namespace Application.Interfaces.Repositories;

public interface ITeamTaskRepository
{
    TeamTaskResult<TeamTask> Add(TeamTask task);

    TeamTaskResult<TeamTask> GetBy(Guid taskId);

    TeamTaskResult<IReadOnlyList<TeamTask>> GetByTeam(Guid teamId);

    TeamTaskResult<TeamTask> Update(TeamTask task);


}
