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
}
