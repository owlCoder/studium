namespace Infrastructure.Persistence;

/// <summary>
/// Šema baze (ER model: docs/baza). Ograničenja su u bazi, ne samo u kodu:
/// - AcademicYears.LabelKey UNIQUE: oznaka godine je jedinstvena bez obzira na velika i mala slova
/// - CourseOfferings UNIQUE (CourseId, AcademicYearId): jedno izvođenje po paru (predmet, godina)
/// - CourseOfferings.AcademicYearId i TeachingAssignments.OfferingId su strani ključevi
/// - UX_TeachingAssignments_Active: jedno aktivno angažovanje korisnika po izvođenju
/// Ništa se ne briše: uklonjeno angažovanje ostaje kao red sa RemovedBy/RemovedAt (autorstvo se čuva).
/// CourseId nema strani ključ jer se katalog predmeta (ST-003) još čuva van ove baze.
/// </summary>
internal static class SqliteSchema
{
    public const string Sql = """
        CREATE TABLE IF NOT EXISTS AcademicYears (
            Id        TEXT NOT NULL PRIMARY KEY,
            Label     TEXT NOT NULL,
            LabelKey  TEXT NOT NULL UNIQUE,
            StartsAt  TEXT NOT NULL,
            EndsAt    TEXT NOT NULL,
            CHECK (length(trim(Label)) > 0),
            CHECK (StartsAt < EndsAt)
        );

        CREATE TABLE IF NOT EXISTS CourseOfferings (
            Id              TEXT NOT NULL PRIMARY KEY,
            CourseId        TEXT NOT NULL,
            AcademicYearId  TEXT NOT NULL REFERENCES AcademicYears (Id),
            State           INTEGER NOT NULL CHECK (State IN (0, 1, 2)),
            IsArchived      INTEGER NOT NULL DEFAULT 0 CHECK (IsArchived IN (0, 1)),
            CHECK (IsArchived = 0 OR State = 2),
            UNIQUE (CourseId, AcademicYearId)
        );

        CREATE TABLE IF NOT EXISTS TeachingAssignments (
            Id              TEXT NOT NULL PRIMARY KEY,
            OfferingId      TEXT NOT NULL REFERENCES CourseOfferings (Id),
            UserId          TEXT NOT NULL,
            Responsibility  INTEGER NOT NULL CHECK (Responsibility IN (0, 1, 2)),
            RemovedBy       TEXT NOT NULL,
            RemovedAt       TEXT NOT NULL
        );

        CREATE UNIQUE INDEX IF NOT EXISTS UX_TeachingAssignments_Active
            ON TeachingAssignments (OfferingId, UserId)
            WHERE RemovedBy = '00000000-0000-0000-0000-000000000000';
        """;
}
