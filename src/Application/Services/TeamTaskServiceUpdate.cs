using System;
using Application.Contracts;
using Application.Interfaces.Repositories;
using Application.Results.TeamTask;
using Domain.Models;

namespace Application.Services;

public sealed partial class TeamTaskService
{
    public TeamTaskResult<TeamTask> Update(UpdateTeamTaskRequest request)
    {
        if (request is null || string.IsNullOrWhiteSpace(request.Name))
        {
            return Fail("validacija.naziv_obavezan", "Naziv zaduzenja je obavezan.");
        }

        if (request.PhaseId == Guid.Empty)
        {
            return Fail("validacija.faza_obavezna", "Zaduženje mora biti vezano za projektnu fazu.");
        }

        if (request.ResponsibleMemberId == Guid.Empty)
        {
            return Fail("validacija.odgovorna_osoba_obavezna", "Odgovorna osoba je obavezna.");
        }

        if (request.UpdatedBy == Guid.Empty)
        {
            return Fail("validacija.autor_obavezan", "Autor izmene je obavezan.");
        }

        TeamTaskResult<TeamTask> pronadjen = _teamTaskRepository.GetBy(request.TaskId);
        if (pronadjen.IsFailure)
        {
            return pronadjen;
        }

        TeamTask zaduzenje = pronadjen.Value;

        if (!_membershipReader.IsMember(zaduzenje.TeamID, request.UpdatedBy))
        {
            return Fail("zaduzenje.zabranjen_pristup", "Samo clan tima moze menjati zaduzenje.");
        }

        if (!_membershipReader.IsMember(zaduzenje.TeamID, request.ResponsibleMemberId))
        {
            return Fail("zaduzenje.odgovorni_nije_clan_tima", "Odgovorna osoba mora biti clan tima.");
        }

        zaduzenje.Name = request.Name.Trim();
        zaduzenje.Description = request.Description?.Trim() ?? string.Empty;
        zaduzenje.PhaseId = request.PhaseId;
        zaduzenje.ResponsibleMemberId = request.ResponsibleMemberId;
        zaduzenje.LastChangedBy = request.UpdatedBy;
        zaduzenje.LastChangedAt = _timeProvider.GetUtcNow().UtcDateTime;

        return _teamTaskRepository.Update(zaduzenje);
    }
}
