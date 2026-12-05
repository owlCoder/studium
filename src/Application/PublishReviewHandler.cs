using System;
using System.Threading;
using System.Threading.Tasks;
using Studium.Application.Interfaces.Repositories;

namespace Studium.Application
{
    public class PublishReviewHandler
    {
        private readonly IReviewRepository _repository;

        public PublishReviewHandler(IReviewRepository repository)
        {
            _repository = repository;
        }

        public async Task<bool> HandleAsync(PublishReviewCommand komanda, CancellationToken cancellationToken = default)
        {
            if (komanda.RadId == Guid.Empty || string.IsNullOrWhiteSpace(komanda.AutorId))
            {
                return false;
            }

            var pregled = await _repository.GetByRadIdAsync(komanda.RadId, cancellationToken);
            if (pregled == null)
            {
                return false;
            }

            // Kontrola vlasništva
            if (pregled.AutorId != komanda.AutorId)
            {
                return false;
            }

            try
            {
                pregled.Objavi(komanda.Outcome, komanda.NoviRok);
            }
            catch (InvalidOperationException)
            {
                return false;
            }

            await _repository.UpdateAsync(pregled, cancellationToken);
            return true;
        }
    }
}