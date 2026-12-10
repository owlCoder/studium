using Application.Contributions;
using Domain.Models;

namespace Infrastructure.Contributions;

// Privremeno memorijsko skladište doprinosa (čitanje i čuvanje) dok se ne odluči o trajnom skladištu.
// Api ga koristi iz više zahteva istovremeno, zato su sve operacije iza zaključavanja.
// Ako tim doda pravi repozitorijum za Create, on treba da implementira IContributionReader i
// IContributionRepository, pa ova klasa više nije potrebna.
public class InMemoryContributionReader : IContributionReader, IContributionRepository, IContributionWriter, IContributionUpdater, IContributionRemover
{
    private readonly object _gate = new();
    private readonly List<Contribution> _items = new();

    public InMemoryContributionReader() { }

    public InMemoryContributionReader(IEnumerable<Contribution> items) => _items.AddRange(items);

    public void Add(Contribution contribution)
    {
        lock (_gate)
            _items.Add(contribution);
    }

    public Contribution? GetById(Guid id)
    {
        lock (_gate)
            return _items.FirstOrDefault(c => c.Id == id);
    }

    public IReadOnlyList<Contribution> GetByAuthor(Guid authorId)
    {
        lock (_gate)
            return _items.Where(c => c.AuthorId == authorId).ToList();
    }

    public IReadOnlyList<Contribution> GetAll()
    {
        lock (_gate)
            return _items.ToList();
    }

    public void Save(Contribution contribution)
    {
        lock (_gate)
        {
            _items.RemoveAll(c => c.Id == contribution.Id);
            _items.Add(contribution);
        }
    }

    public void SaveWithdrawal(Contribution contribution)
    {
        Save(contribution);
    }
}
