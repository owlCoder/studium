using System;
using System.Threading;
using System.Threading.Tasks;
using Studium.Application.Interfaces.Repositories;
using Studium.Domain.Models;

namespace Studium.Application
{
    public class SaveReviewDraftHandler
    {
        private readonly IReviewRepository _repository;

        public SaveReviewDraftHandler(IReviewRepository repository)
        {
            _repository = repository;
        }

        public async Task<bool> HandleAsync(SaveReviewDraftCommand komanda, CancellationToken cancellationToken = default)
        {
            if (string.IsNullOrWhiteSpace(komanda.Komentar) || string.IsNullOrWhiteSpace(komanda.AutorId))
            {
                return false;
            }

            var pregled = await _repository.GetByRadIdAsync(komanda.RadId, cancellationToken);

            if (pregled == null)
            {
                pregled = new PregledRada(komanda.RadId, komanda.Komentar, komanda.AutorId, komanda.Outcome);
                await _repository.AddAsync(pregled, cancellationToken);
                return true;
            }

            // Kontrola vlasništva
            if (pregled.AutorId != komanda.AutorId)
            {
                return false;
            }

            try
            {
                pregled.AzurirajNacrt(komanda.Komentar, komanda.AutorId, komanda.Outcome);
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