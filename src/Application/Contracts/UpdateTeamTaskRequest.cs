using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace Application.Contracts;

public sealed class UpdateTeamTaskRequest
{
    public Guid TaskId { get; set; }
    public string Name { get; set; } = string.Empty;
    public string Description { get; set; } = string.Empty;
    public Guid PhaseId { get; set; }
    public Guid ResponsibleMemberId { get; set; }
    public Guid UpdatedBy { get; set; }
    public UpdateTeamTaskRequest() { }

    public UpdateTeamTaskRequest(Guid taskId, string name, string description, Guid phaseId, Guid responsibleMemberId, Guid updatedBy)
    {
        TaskId = taskId;
        Name = name;
        Description = description;
        PhaseId = phaseId;
        ResponsibleMemberId = responsibleMemberId;
        UpdatedBy = updatedBy;
    }
}
