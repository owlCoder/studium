# ER model: akademske godine, izvođenja, angažovanja (ST-004, ST-005)

Šema: `src/Infrastructure/Persistance/SqliteSchema.cs`. Odluka: [ADR-0007](../adr/0007-trajno-cuvanje-sqlite-st-004.md).

```mermaid
erDiagram
    AcademicYears ||--o{ CourseOfferings : "ima izvođenja"
    CourseOfferings ||--o{ TeachingAssignments : "ima angažovanja"

    AcademicYears {
        TEXT Id PK
        TEXT Label
        TEXT LabelKey UK
        TEXT StartsAt
        TEXT EndsAt
    }
    CourseOfferings {
        TEXT Id PK
        TEXT CourseId "UNIQUE sa AcademicYearId"
        TEXT AcademicYearId FK
        INTEGER State "0 U pripremi, 1 Aktivno, 2 Završeno"
        INTEGER IsArchived
    }
    TeachingAssignments {
        TEXT Id PK
        TEXT OfferingId FK
        TEXT UserId
        INTEGER Responsibility "0 odgovorni, 1 nastavnik, 2 asistent"
        TEXT RemovedBy "prazan Guid znači aktivno"
        TEXT RemovedAt
    }
```

## Ograničenja

- Jedna godina ima više izvođenja; izvođenje pripada tačno jednoj godini.
- Par (CourseId, AcademicYearId) je jedinstven.
- Oznaka godine je jedinstvena bez razlike u veličini slova (`LabelKey`).
- Korisnik može imati samo jedno **aktivno** angažovanje po izvođenju (parcijalni UNIQUE indeks); uklonjeno ostaje kao red.
- `CourseId` nema strani ključ jer katalog predmeta (ST-003) nije u ovoj bazi.