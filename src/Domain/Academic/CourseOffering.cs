using Domain.Common;

namespace Domain.Academic;

/// <summary>
/// Izvođenje predmeta u jednoj akademskoj godini (ST-004).
/// Par (CourseId, AcademicYearId) jednoznačno određuje izvođenje.
/// Greške se vraćaju kao Result, bez bacanja izuzetaka.
/// </summary>
public sealed class CourseOffering
{
    public Guid Id { get; }
    public Guid CourseId { get; }
    public Guid AcademicYearId { get; }
    public OfferingState State { get; private set; }
    public bool IsArchived { get; private set; }

    private CourseOffering(Guid id, Guid courseId, Guid academicYearId)
    {
        Id = id;
        CourseId = courseId;
        AcademicYearId = academicYearId;
        State = OfferingState.InPreparation;
        IsArchived = false;
    }

    /// <summary>
    /// Pravi novo izvođenje u stanju "U pripremi" ili vraća razlog odbijanja.
    /// </summary>
    public static Result<CourseOffering> Create(Guid id, Guid courseId, Guid academicYearId)
    {
        if (id == Guid.Empty)
        {
            return Result<CourseOffering>.Failure("Identifikator mora biti zadat.");
        }

        if (courseId == Guid.Empty)
        {
            return Result<CourseOffering>.Failure("Predmet mora biti zadat.");
        }

        if (academicYearId == Guid.Empty)
        {
            return Result<CourseOffering>.Failure("Akademska godina mora biti zadata.");
        }

        return Result<CourseOffering>.Success(new CourseOffering(id, courseId, academicYearId));
    }

    /// <summary>
    /// Dozvoljeni prelazi: U pripremi → Aktivno → Završeno. Nazad i preskakanje nisu dozvoljeni.
    /// Arhivirano izvođenje se ne može menjati. Ako prelaz nije dozvoljen, stanje ostaje nepromenjeno.
    /// </summary>
    public Result ChangeState(OfferingState newState)
    {
        if (IsArchived)
        {
            return Result.Failure("Arhivirano izvođenje se ne može menjati.");
        }

        if (newState == State)
        {
            return Result.Failure($"Izvođenje je već u stanju {Name(State)}.");
        }

        bool allowed =
            (State == OfferingState.InPreparation && newState == OfferingState.Active) ||
            (State == OfferingState.Active && newState == OfferingState.Completed);

        if (!allowed)
        {
            return Result.Failure(
                $"Prelaz iz stanja {Name(State)} u stanje {Name(newState)} nije dozvoljen. " +
                "Dozvoljeno je samo: U pripremi → Aktivno → Završeno.");
        }

        State = newState;
        return Result.Success();
    }

    /// <summary>
    /// Arhiviranje (ST-004): dozvoljeno samo za Završeno izvođenje, jednom.
    /// Ništa se ne briše, samo se postavlja oznaka IsArchived.
    /// </summary>
    public Result Archive()
    {
        if (State != OfferingState.Completed)
        {
            return Result.Failure(
                $"Arhivirati se može samo završeno izvođenje. Trenutno stanje: {Name(State)}.");
        }

        if (IsArchived)
        {
            return Result.Failure("Izvođenje je već arhivirano.");
        }

        IsArchived = true;
        return Result.Success();
    }

    /// <summary>
    /// Naziv stanja onako kako ga vidi korisnik.
    /// </summary>
    private static string Name(OfferingState state) => state switch
    {
        OfferingState.InPreparation => "U pripremi",
        OfferingState.Active => "Aktivno",
        OfferingState.Completed => "Završeno",
        _ => state.ToString()
    };
}
