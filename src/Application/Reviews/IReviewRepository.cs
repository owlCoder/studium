using System;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using Domain.Reviews;
using Domain.Results;

namespace Application.Reviews
{
    public interface IReviewRepository
    {
        Task<PregledRada?> GetByIdAsync(Guid id, CancellationToken cancellationToken = default);
        Task<PregledRada?> GetByRadIdAsync(Guid radId, CancellationToken cancellationToken = default);
        Task<IReadOnlyList<PregledRada>> GetAllByRadIdAsync(Guid radId, CancellationToken cancellationToken = default);
        /// <summary>Dodaje pregled; <see cref="ReviewErrors.AlreadyExists"/> ako za isti rad (RadId) pregled već postoji.</summary>
        Task<Result> AddAsync(PregledRada pregled, CancellationToken cancellationToken = default);
        /// <summary>Menja postojeći pregled; <see cref="ReviewErrors.NotFound"/> ako pregled nije sačuvan.</summary>
        Task<Result> UpdateAsync(PregledRada pregled, CancellationToken cancellationToken = default);
    }
}
