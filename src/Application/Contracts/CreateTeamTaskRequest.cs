using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace Application.Contracts;

public sealed class CreateTeamTaskRequest
{
    public Guid Id { get; set; }
    public Guid TeamId { get; set; }
    public string Name { get; set; } = string.Empty;
    public string Description { get; set; } = string.Empty;
    public Guid PhaseId { get; set; }
    public Guid ResponsibleMemberId { get; set; }
    public Guid CreatedBy { get; set; }
    public CreateTeamTaskRequest() { }

    public CreateTeamTaskRequest(Guid id, Guid teamId, string name, string description, Guid phaseId, Guid responsibleMemberId, Guid createdBy)
    {
        Id = id;
        TeamId = teamId;
        Name = name;
        Description=description;
        PhaseId = phaseId;
        ResponsibleMemberId = responsibleMemberId;
        CreatedBy = createdBy;

    }
}
