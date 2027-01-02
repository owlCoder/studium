using Domain.Results;
using GroupErrors = Domain.Entities.GroupErrors;

namespace Domain.TeachingGroups;

public enum GroupType
{
    Predavanja,
    AuditorneVezbe,
    LaboratorijskeVezbe
}

public class TeachingGroup
{
    public Guid Id { get; private set; }
    public Guid CourseExecutionId { get; private set; }
    public string Code { get; private set; }
    public string Name { get; private set; }
    public GroupType Type { get; private set; }
    public int? Capacity { get; private set; }

    private TeachingGroup(Guid id, Guid courseExecutionId, string code, string name, GroupType type, int? capacity)
    {
        Id = id;
        CourseExecutionId = courseExecutionId;
        Code = code;
        Name = name;
        Type = type;
        Capacity = capacity;
    }

    /// <summary>Neispravna grupa ne može da nastane: pri grešci se vraća <see cref="Result{T}"/> sa razlogom.</summary>
    public static Result<TeachingGroup> Create(
        Guid id,
        Guid courseExecutionId,
        string code,
        string name,
        GroupType type,
        int? capacity = null)
    {
        if (courseExecutionId == Guid.Empty)
            return Result<TeachingGroup>.Failure(GroupErrors.Invalid("Id izvođenja predmeta je obavezan."));

        if (string.IsNullOrWhiteSpace(code))
            return Result<TeachingGroup>.Failure(GroupErrors.Invalid("Oznaka grupe ne sme biti prazna."));

        if (string.IsNullOrWhiteSpace(name))
            return Result<TeachingGroup>.Failure(GroupErrors.Invalid("Naziv grupe ne sme biti prazan."));

        if (capacity.HasValue && capacity.Value <= 0)
            return Result<TeachingGroup>.Failure(GroupErrors.Invalid("Kapacitet grupe mora biti veći od nule."));

        return Result<TeachingGroup>.Success(
            new TeachingGroup(id, courseExecutionId, code.Trim(), name.Trim(), type, capacity));
    }
}
