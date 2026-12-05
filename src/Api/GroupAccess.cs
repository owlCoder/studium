using System.Security.Claims;

namespace Api;

internal static class GroupAccess
{
    public static bool CanManageGroup(ClaimsPrincipal user, Guid groupId)
    {
        if (user.IsInRole("Admin"))
        {
            return true;
        }

        var allowedGroupClaim = user.FindFirst("AllowedGroup");

        return allowedGroupClaim != null &&
               Guid.TryParse(allowedGroupClaim.Value, out var allowedId) &&
               allowedId == groupId;
    }

    public static bool CanViewStudent(ClaimsPrincipal user, Guid studentId)
    {
        if (user.IsInRole("Admin"))
        {
            return true;
        }

        var studentClaim =
            user.FindFirst(ClaimTypes.NameIdentifier) ??
            user.FindFirst("sub") ??
            user.FindFirst("StudentId");

        return studentClaim != null &&
               Guid.TryParse(studentClaim.Value, out var loggedStudentId) &&
               loggedStudentId == studentId;
    }
}