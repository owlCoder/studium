using System;
using System.Threading;
using System.Threading.Tasks;
using Studium.Domain.Enums;
using Studium.Domain.Models;

namespace Studium.Application.Reviews
{
    public class GetPublishedReviewQuery
    {
        public Guid RadId { get; set; }
    }

    public class PublishedReviewDto
    {
        public Guid RadId { get; set; }
        public string Komentar { get; set; } = string.Empty;
        public ReviewOutcome Outcome { get; set; }
        public DateTime? NoviRok { get; set; }
        public string AutorId { get; set; } = string.Empty;
    }

    public class GetPublishedReviewHandler
    {
        private readonly Studium.Application.Interfaces.Repositories.IReviewRepository _repository;

        public GetPublishedReviewHandler(Studium.Application.Interfaces.Repositories.IReviewRepository repository)
        {
            _repository = repository;
        }

        public async Task<PublishedReviewDto?> HandleAsync(GetPublishedReviewQuery upit, CancellationToken cancellationToken = default)
        {
            if (upit == null || upit.RadId == Guid.Empty)
            {
                return null;
            }

            var pregled = await _repository.GetByRadIdAsync(upit.RadId, cancellationToken);

            // Student ne sme da vidi nacrt, već isključivo objavljen pregled
            if (pregled == null || pregled.State != ReviewState.Objavljen || !pregled.Outcome.HasValue)
            {
                return null;
            }

            return new PublishedReviewDto
            {
                RadId = pregled.RadId,
                Komentar = pregled.Komentar,
                Outcome = pregled.Outcome.Value,
                NoviRok = pregled.NoviRok,
                AutorId = pregled.AutorId
            };
        }
    }
}