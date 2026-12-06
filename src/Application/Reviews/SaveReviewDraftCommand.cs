using System;
using Studium.Domain.Enums;

namespace Studium.Application
{
    public class SaveReviewDraftCommand
    {
        public Guid RadId { get; set; }
        public string? Komentar { get; set; }
        public string? AutorId { get; set; }
        public ReviewOutcome? Outcome { get; set; }
    }
}