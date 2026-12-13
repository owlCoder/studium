using Domain.Common;

namespace Domain.Academic;

/// <summary>
/// Akademska godina (ST-004): oznaka i granični datumi.
/// Greške se vraćaju kao Result, bez bacanja izuzetaka.
/// </summary>
public sealed class AcademicYear
{
    public Guid Id { get; }
    public string Label { get; }
    public DateTime StartsAt { get; }
    public DateTime EndsAt { get; }

    private AcademicYear(Guid id, string label, DateTime startsAt, DateTime endsAt)
    {
        Id = id;
        Label = label.Trim();
        StartsAt = startsAt;
        EndsAt = endsAt;
    }

    public static Result<AcademicYear> Create(
        Guid id,
        string label,
        DateTime startsAt,
        DateTime endsAt)
    {
        if (id == Guid.Empty)
        {
            return Result<AcademicYear>.Failure(
                "Identifikator mora biti zadat.");
        }

        if (string.IsNullOrWhiteSpace(label))
        {
            return Result<AcademicYear>.Failure(
                "Oznaka akademske godine je obavezna.");
        }

        if (startsAt >= endsAt)
        {
            return Result<AcademicYear>.Failure(
                "Početak godine mora prethoditi završetku.");
        }

        return Result<AcademicYear>.Success(
            new AcademicYear(id, label, startsAt, endsAt));
    }
}
