namespace Domain.Academic;

/// <summary>
/// Izvođenje predmeta u jednoj akademskoj godini (ST-004).
/// Par (CourseId, AcademicYearId) jednoznačno određuje izvođenje.
/// Kršenje pravila ne baca izuzetak, nego vraća OfferingResult sa porukom.
/// </summary>
public sealed class CourseOffering
{
    public Guid Id { get; }
    public Guid CourseId { get; }
    public Guid AcademicYearId { get; }
    public OfferingState State { get; private set; }
    public bool IsArchived { get; private set; }

    /// <summary>
    /// Novo izvođenje uvek počinje u stanju U pripremi i nije arhivirano.
    /// Postojanje predmeta i godine proverava handler pre kreiranja.
    /// </summary>
    public CourseOffering(Guid id, Guid courseId, Guid academicYearId)
    {
        Id = id;
        CourseId = courseId;
        AcademicYearId = academicYearId;
        State = OfferingState.InPreparation;
        IsArchived = false;
    }

    /// <summary>
    /// Dozvoljeni prelazi: U pripremi → Aktivno → Završeno. Nazad i preskakanje nisu dozvoljeni.
    /// </summary>
    public OfferingResult ChangeState(OfferingState newState)
    {
        if (newState == State)
        {
            return OfferingResult.Failure(
                $"Izvođenje je već u stanju {Name(State)}.");
        }

        bool allowed =
            (State == OfferingState.InPreparation && newState == OfferingState.Active) ||
            (State == OfferingState.Active && newState == OfferingState.Completed);

        if (!allowed)
        {
            return OfferingResult.Failure(
                $"Prelaz iz stanja {Name(State)} u stanje {Name(newState)} nije dozvoljen. " +
                "Dozvoljeno je samo: U pripremi → Aktivno → Završeno.");
        }

        State = newState;
        return OfferingResult.Success();
    }

    /// <summary>
    /// Arhiviranje (ST-004): dozvoljeno samo za Završeno izvođenje, jednom.
    /// Ništa se ne briše, samo se postavlja oznaka IsArchived.
    /// </summary>
    public OfferingResult Archive()
    {
        if (State != OfferingState.Completed)
        {
            return OfferingResult.Failure(
                $"Arhivirati se može samo završeno izvođenje. Trenutno stanje: {Name(State)}.");
        }

        if (IsArchived)
        {
            return OfferingResult.Failure("Izvođenje je već arhivirano.");
        }

        IsArchived = true;
        return OfferingResult.Success();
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
