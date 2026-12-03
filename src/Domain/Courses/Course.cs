
using System;
using Domain.Common;

namespace Domain.Courses;

public sealed class Course
{
    public Guid Id { get; }
    public string Code { get; private set; }
    public string Name { get; private set; }
    public string Description { get; private set; }
    public bool IsActive { get; set; }

    public Course(Guid id, string code, string name)
    {
        if (id == Guid.Empty)
            throw new ArgumentException("ID predmeta nije validan.", nameof(id));

        if (string.IsNullOrWhiteSpace(code))
            throw new ArgumentException("Oznaka predmeta je obavezna.", nameof(code));

        if (string.IsNullOrWhiteSpace(name))
            throw new ArgumentException("Naziv predmeta je obavezan.", nameof(name));

        Id = id;
        Code = code.Trim().ToUpperInvariant();
        Name = name.Trim();
        Description = string.Empty;
        IsActive = true;
    }

    public Course(Guid id, string code, string name, string description) : this(id, code, name)
    {
        Description = description?.Trim() ?? string.Empty;
    }

    public Result Update(string code, string name, string description, ICourseOfferingLookup offeringLookup)
    {
        if (offeringLookup is null)
            return Result.Failure("Provera aktivnih izvođenja nije dostupna.", CourseErrorCodes.InvalidCourseData);

        if (string.IsNullOrWhiteSpace(code))
            return Result.Failure("Oznaka predmeta je obavezna.", CourseErrorCodes.InvalidCourseData);

        if (string.IsNullOrWhiteSpace(name))
            return Result.Failure("Naziv predmeta je obavezan.", CourseErrorCodes.InvalidCourseData);

        string normalizedCode = code.Trim().ToUpperInvariant();

        if (Code != normalizedCode && offeringLookup.HasActiveOfferings(Id))
            return Result.Failure("Oznaka predmeta se ne može menjati jer predmet ima aktivna izvođenja.", CourseErrorCodes.CourseCodeLocked);

        Code = normalizedCode;
        Name = name.Trim();
        Description = description?.Trim() ?? string.Empty;

        return Result.Success();
    }
}
