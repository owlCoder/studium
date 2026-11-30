using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using Studium.Application.Interfaces.Repositories;
using Studium.Domain.Models;

namespace Studium.Infrastructure
{
    public class InMemoryReviewRepository : IReviewRepository
    {
        private readonly List<PregledRada> _pregledi = new();

        public Task<PregledRada?> GetByIdAsync(Guid id, CancellationToken cancellationToken = default)
        {
            return Task.FromResult(_pregledi.FirstOrDefault(p => p.Id == id));
        }

        public Task<PregledRada?> GetByRadIdAsync(Guid radId, CancellationToken cancellationToken = default)
        {
            return Task.FromResult(_pregledi.FirstOrDefault(p => p.RadId == radId));
        }

        public Task<IReadOnlyList<PregledRada>> GetAllByRadIdAsync(Guid radId, CancellationToken cancellationToken = default)
        {
            IReadOnlyList<PregledRada> result = _pregledi.Where(p => p.RadId == radId).ToList();
            return Task.FromResult(result);
        }

        public Task AddAsync(PregledRada pregled, CancellationToken cancellationToken = default)
        {
            _pregledi.Add(pregled);
            return Task.CompletedTask;
        }

        public Task UpdateAsync(PregledRada pregled, CancellationToken cancellationToken = default)
        {
            var index = _pregledi.FindIndex(p => p.Id == pregled.Id);
            if (index >= 0)
            {
                _pregledi[index] = pregled;
            }
            return Task.CompletedTask;
        }
    }
}