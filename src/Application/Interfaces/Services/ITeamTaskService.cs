using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using Domain.Models;
using Application.Contracts;
using Application.Results.TeamTask;

namespace Application.Interfaces.Services;

public interface ITeamTaskService
{
    TeamTaskResult<TeamTask> Create(CreateTeamTaskRequest request);
}
