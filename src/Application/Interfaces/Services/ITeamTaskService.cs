using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using Domain.Models;
using Domain.Enums;
using Application.Contracts;
using Application.Results.TeamTask;

namespace Application.Interfaces.Services;

public interface ITeamTaskService
{
    TeamTaskResult<TeamTask> Create(CreateTeamTaskRequest request);
    TeamTaskResult<TeamTask> Update(UpdateTeamTaskRequest request);

    TeamTaskResult<TeamTask> ChangeStatus(Guid taksId, TeamTaskStatus newStatus, Guid changedBy);
}
