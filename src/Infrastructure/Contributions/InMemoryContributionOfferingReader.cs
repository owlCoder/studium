using Application.Contributions;

namespace Infrastructure.Contributions;

/// <summary>
/// PRIVREMENI adapter: veza "zaduženje → izvođenje" za doprinose, dok se ST-025 (zaduženja)
/// ne integriše u main. Kad zaduženja dobiju tim i izvođenje, ovaj adapter se zamenjuje pravim.
/// Za nepoznato zaduženje vraća <c>null</c>, pa nastavno osoblje nema pristup (zabrana je podrazumevana).
/// </summary>
public sealed class InMemoryContributionOfferingReader : IContributionOfferingReader
{
    private readonly object _gate = new();
    private readonly Dictionary<Guid, Guid> _offeringByTask = new();

    public void Link(Guid taskId, Guid offeringId)
    {
        lock (_gate)
            _offeringByTask[taskId] = offeringId;
    }

    public Guid? FindOfferingId(Guid taskId)
    {
        lock (_gate)
            return _offeringByTask.TryGetValue(taskId, out var offeringId) ? offeringId : null;
    }
}
