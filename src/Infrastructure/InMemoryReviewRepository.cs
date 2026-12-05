using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using Studium.Application.Interfaces.Repositories;
using Studium.Domain.Models;

namespace Studium.Infrastructure
{
    /// <summary>
    /// Memorijsko skladište pregleda. Registrovano je kao singleton, pa je svaki pristup
    /// listi zaključan, a dodavanje je atomsko: za jedan rad (RadId) postoji najviše jedan pregled.
    /// </summary>
    public class InMemoryReviewRepository : IReviewRepository
    {
        private readonly List<PregledRada> _pregledi = new();
        private readonly object _lock = new();

        public Task<PregledRada?> GetByIdAsync(Guid id, CancellationToken cancellationToken = default)
        {
            lock (_lock)
                return Task.FromResult(_pregledi.FirstOrDefault(p => p.Id == id));
        }

        public Task<PregledRada?> GetByRadIdAsync(Guid radId, CancellationToken cancellationToken = default)
        {
            lock (_lock)
                return Task.FromResult(_pregledi.FirstOrDefault(p => p.RadId == radId));
        }

        public Task<IReadOnlyList<PregledRada>> GetAllByRadIdAsync(Guid radId, CancellationToken cancellationToken = default)
        {
            lock (_lock)
            {
                IReadOnlyList<PregledRada> result = _pregledi.Where(p => p.RadId == radId).ToList();
                return Task.FromResult(result);
            }
        }

        public Task<bool> AddAsync(PregledRada pregled, CancellationToken cancellationToken = default)
        {
            ArgumentNullException.ThrowIfNull(pregled);

            lock (_lock)
            {
                // Provera i dodavanje pod istim zaključavanjem: dva istovremena čuvanja
                // ne mogu oba da naprave pregled za isti rad.
                if (_pregledi.Any(p => p.RadId == pregled.RadId))
                    return Task.FromResult(false);

                _pregledi.Add(pregled);
                return Task.FromResult(true);
            }
        }

        public Task UpdateAsync(PregledRada pregled, CancellationToken cancellationToken = default)
        {
            ArgumentNullException.ThrowIfNull(pregled);

            lock (_lock)
            {
                var index = _pregledi.FindIndex(p => p.Id == pregled.Id);
                if (index >= 0)
                {
                    _pregledi[index] = pregled;
                }
            }
            return Task.CompletedTask;
        }
    }
}
