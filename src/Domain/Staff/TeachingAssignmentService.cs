using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

using Domain.Common;

namespace Domain.Staff;

public sealed class TeachingAssignmentService
{
    /// <summary>Saradnik se uklanja sa izvođenja: zapis ostaje, ali više nije aktivan.</summary>
    public Result<TeachingAssignment> Remove(TeachingAssignment assignment, Guid removedBy, DateTimeOffset removedAt)
    {
        if (assignment is null || !assignment.Validate().IsSuccess)
            return Result<TeachingAssignment>.Failure(TeachingAssignmentErrorCodes.InvalidAssignment, new TeachingAssignment());

        if (!assignment.IsActive)
            return Result<TeachingAssignment>.Failure(TeachingAssignmentErrorCodes.AlreadyRemoved, new TeachingAssignment());

        if (removedBy == Guid.Empty)
            return Result<TeachingAssignment>.Failure(TeachingAssignmentErrorCodes.RemovedByRequired, new TeachingAssignment());

        return Result<TeachingAssignment>.Success(new TeachingAssignment(assignment.Id, assignment.OfferingId, assignment.UserId, assignment.Responsibility, removedBy, removedAt));
    }

    /// <summary>Aktivno angažovanje dobija ulogu odgovornog nastavnika.</summary>
    public Result<TeachingAssignment> PromoteToResponsible(TeachingAssignment assignment)
    {
        if (assignment is null || !assignment.Validate().IsSuccess)
            return Result<TeachingAssignment>.Failure(TeachingAssignmentErrorCodes.InvalidAssignment, new TeachingAssignment());

        if (!assignment.IsActive)
            return Result<TeachingAssignment>.Failure(TeachingAssignmentErrorCodes.AlreadyRemoved, new TeachingAssignment());

        return Result<TeachingAssignment>.Success(new TeachingAssignment(assignment.Id, assignment.OfferingId, assignment.UserId, Responsibility.ResponsibleTeacher));
    }
}
