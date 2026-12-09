using MediatR;
using System;

namespace Studium.Application.ST015.Queries;

public record RezultatProverePredajeDto(
    bool Prihvacena,
    bool Zakasnela,
    DateTime StvarnoVremePredaje,
    DateTime PrimenljiviRedovniRok,
    TimeSpan Kasnjenje,
    string RazlogOdbijanja
);

public record ProveriPredajuRokaQuery(
    Guid StudentId,
    Guid ZadatakId,
    DateTime StvarnoVremePredaje,
    Guid AkterId,
    bool JeNastavnik,
    bool JeDorada = false
) : IRequest<RezultatProverePredajeDto>;