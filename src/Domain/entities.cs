using Domain.Results;

namespace Domain.Entities;

public class GroupMembership
{
    public Guid Id { get; set; }
    public Guid GroupId { get; set; }
    public Guid StudentId { get; set; }
    public DateTime StartDate { get; set; }
    public DateTime? EndDate { get; set; }

    public bool IsActive => EndDate == null;

    public Result Remove(DateTime endDate)
    {
        if (EndDate != null)
        {
            return Result.Failure(GroupErrors.Conflict("Clanstvo je vec zavrseno!"));
        }

        if (endDate < StartDate)
        {
            return Result.Failure(GroupErrors.Invalid("Ne moze biti pre datuma pocetka!"));
        }

        EndDate = endDate;
        return Result.Success();
    }
}

public enum GroupType
{
    Predavanja,
    Vezbe
}

public class Group
{
    public Guid Id { get; set; }

    public string Name { get; set; } = string.Empty;

    public GroupType Type { get; set; }

    public Guid CourseId { get; set; }

    public Result Rename(string name)
    {
        if (string.IsNullOrWhiteSpace(name))
        {
            return Result.Failure(GroupErrors.Invalid("Naziv grupe ne sme biti prazan."));
        }

        Name = name.Trim();
        return Result.Success();
    }
}
