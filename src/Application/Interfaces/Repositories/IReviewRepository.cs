using System;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using Studium.Domain.Models;

namespace Studium.Application.Interfaces.Repositories
{
    public interface IReviewRepository
    {
        Task<PregledRada?> GetByIdAsync(Guid id, CancellationToken cancellationToken = default);
        Task<PregledRada?> GetByRadIdAsync(Guid radId, CancellationToken cancellationToken = default);
        Task<IReadOnlyList<PregledRada>> GetAllByRadIdAsync(Guid radId, CancellationToken cancellationToken = default);
        /// <summary>Dodaje pregled; vraća false ako za isti rad (RadId) pregled već postoji.</summary>
        Task<bool> AddAsync(PregledRada pregled, CancellationToken cancellationToken = default);
        Task UpdateAsync(PregledRada pregled, CancellationToken cancellationToken = default);
    }
}