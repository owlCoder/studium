namespace Domain.Staff;

/// <summary>ST-005 (odgovorni nastavnik): kodovi grešaka pravila iz <see cref="ResponsibleTeacherRules"/>.</summary>
public static class ResponsibleTeacherErrorCodes
{
    public const string AssignmentsRequired = "AssignmentsRequired";
    public const string AssignmentRequired = "AssignmentRequired";
    public const string AlreadyAssigned = "AlreadyAssignedToOffering";
    public const string AssignmentNotActive = "AssignmentNotActive";
    public const string LastResponsibleTeacher = "LastResponsibleTeacher";
    public const string CannotRemoveSelf = "CannotRemoveSelf";
    public const string NotAdministrator = "NotAdministrator";
    public const string OfferingNotFound = "OfferingNotFound";
    public const string OfferingClosed = "OfferingClosed";
    public const string UserNotFound = "UserNotFound";
    public const string UserInactive = "UserInactive";
    public const string UserNotTeacher = "UserNotTeacher";
    public const string CurrentResponsibleNotFound = "CurrentResponsibleNotFound";
    public const string AlreadyResponsible = "AlreadyResponsible";
    public const string OnlyAdministratorRemoves = "OnlyAdministratorRemoves";
}
