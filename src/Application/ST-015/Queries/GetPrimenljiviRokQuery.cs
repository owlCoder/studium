using MediatR;
using System;

namespace Studium.Application.ST015.Queries;

public record PrimenljiviRokDto(
    DateTime PrimenljiviRedovniRok,
    bool DozvoljenoKasnjenje,
    DateTime? DodatniDatumZaKasnjenje,
    bool ZaDoradu
);

public record GetPrimenljiviRokQuery(
    Guid StudentId,
    Guid ZadatakId,
    Guid AkterId,
    bool JeNastavnik,
    bool JeDorada = false
) : IRequest<PrimenljiviRokDto>;