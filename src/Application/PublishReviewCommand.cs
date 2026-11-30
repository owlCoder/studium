using System;
using Studium.Domain.Enums;

namespace Studium.Application
{
    public class PublishReviewCommand
    {
        public Guid RadId { get; set; }
        public string? AutorId { get; set; }
        public ReviewOutcome Outcome { get; set; }
        public DateTime? NoviRok { get; set; }
    }
}