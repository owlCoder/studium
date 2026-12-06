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
            if (komanda.RadId == Guid.Empty
                || string.IsNullOrWhiteSpace(komanda.Komentar)
                || string.IsNullOrWhiteSpace(komanda.AutorId))
            {
                return false;
            }

            var pregled = await _repository.GetByRadIdAsync(komanda.RadId, cancellationToken);

            if (pregled == null)
            {
                var novi = new PregledRada(komanda.RadId, komanda.Komentar, komanda.AutorId, komanda.Outcome);
                if (await _repository.AddAsync(novi, cancellationToken))
                {
                    return true;
                }

                // Istovremeno je neko drugi napravio nacrt za isti rad: dalje važi
                // ista provera vlasništva kao za postojeći nacrt.
                pregled = await _repository.GetByRadIdAsync(komanda.RadId, cancellationToken);
                if (pregled == null)
                {
                    return false;
                }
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