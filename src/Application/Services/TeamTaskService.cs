using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using Domain.Models;
using Domain.Enums;
using Application.Contracts;
using Application.Interfaces.Repositories;
using Application.Interfaces.Services;
using Application.Results.TeamTask;
using System.Diagnostics.Contracts;

namespace Application.Services;

public sealed partial class TeamTaskService: ITeamTaskService
{
    private readonly ITeamTaskRepository _teamTaskRepository;
    private readonly ITeamMembershipReader _membershipReader;
    private readonly TimeProvider _timeProvider;

    public TeamTaskService(ITeamTaskRepository teamTaskRepository, ITeamMembershipReader membershipReader, TimeProvider timeProvider)
    {
        _teamTaskRepository = teamTaskRepository;
        _membershipReader = membershipReader;
        _timeProvider = timeProvider;
    }

    public TeamTaskResult<TeamTask> Create(CreateTeamTaskRequest request)
    {
        if (request is null || string.IsNullOrWhiteSpace(request.Name))
        {
            return Fail("validacij.naziv_obavezan", "Naziv zaduzenja je obavezan");
        }

        if (request.TeamId == Guid.Empty)
        {
            return Fail("validacija.tim_obavezan", "Zaduženje mora biti vezano za tim.");
        }

        if (request.PhaseId == Guid.Empty)
        {
            return Fail("validacija.faza_obavezna", "Zaduženje mora biti vezano za projektnu fazu.");
        }

        if (request.ResponsibleMemberId == Guid.Empty)
        {
            return Fail("validacija.odgovorna_osoba_obavezna", "Odgovorna osoba je obavezna.");
        }

        if (request.CreatedBy == Guid.Empty)
        {
            return Fail("validacija.autor_obavezan", "Autor izmene je obavezan.");
        }

        if (!_membershipReader.TeamExists(request.TeamId))
        {
            return Fail("Zaduzenje.tim_ne_postoji", "Tim ne postoji");
        }

        if (!_membershipReader.IsMember(request.TeamId, request.CreatedBy))
        {
            return Fail("zaduzenje.zabranjen_pristup","Samo clan tima moze kreirati zaduzenje");
        }

        if (!_membershipReader.IsMember(request.TeamId, request.ResponsibleMemberId))
        {
            return Fail("zaduzenje.odgovorni_nije_clan_tima","Odgovorna osoba mora biti clan tima");
        }

        TeamTask zaduzenje = new(
            request.Id,
            request.TeamId,
            request.Name.Trim(),
            request.Description?.Trim() ?? string.Empty,
            TeamTaskStatus.Planned,
            request.PhaseId,
            request.ResponsibleMemberId,
            request.CreatedBy,
            _timeProvider.GetUtcNow().UtcDateTime
            );

        return _teamTaskRepository.Add(zaduzenje);
    }

    private static TeamTaskResult<TeamTask> Fail(string code, string message) =>
        TeamTaskResult<TeamTask>.Failure(code, message, new TeamTask());
}
