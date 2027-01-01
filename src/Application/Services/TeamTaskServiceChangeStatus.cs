using System;
using Domain.Models;
using Domain.Enums;
using Application.Results.TeamTask;

namespace Application.Services;

public sealed partial class TeamTaskService
{
    public TeamTaskResult<TeamTask> ChangeStatus(Guid taskId, TeamTaskStatus newStatus, Guid changedBy)
    {
        if (!Enum.IsDefined(typeof(TeamTaskStatus), newStatus))
        {
            return Fail("validacija.nepoznat_status", "Nepoznato stanje zaduzenja.");
        }

        if (changedBy == Guid.Empty)
        {
            return Fail("validacija.autor_obavezan", "Autor izmene je obavezan.");
        }

        TeamTaskResult<TeamTask> pronadjen = _teamTaskRepository.GetBy(taskId);
        if (pronadjen.IsFailure)
        {
            return pronadjen;
        }

        TeamTask zaduzenje = pronadjen.Value;

        if (!_membershipReader.IsMember(zaduzenje.TeamID, changedBy))
        {
            return Fail("zaduzenje.zabranjen_pristup", "Samo clan tima moze menjati stanje zaduzenja.");
        }

        if (zaduzenje.Status == newStatus)
        {
            return Fail("zaduzenje.isti_status", "Zaduzenje je vec u tom stanju.");
        }

        zaduzenje.Status = newStatus;
        zaduzenje.LastChangedBy = changedBy;
        zaduzenje.LastChangedAt = _timeProvider.GetUtcNow().UtcDateTime;

        // Faza se namerno ne dira: po specifikaciji zavrsetak svih zaduzenja
        // ne potvrdjuje fazu automatski.
        return _teamTaskRepository.Update(zaduzenje);
    }
}
