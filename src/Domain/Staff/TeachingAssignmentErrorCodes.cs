using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace Domain.Staff;

public static class TeachingAssignmentErrorCodes
{
    public const string InvalidAssignment = "InvalidAssignment";
    public const string AlreadyRemoved = "AssignmentAlreadyRemoved";
    public const string RemovedByRequired = "RemovedByRequired";
}
