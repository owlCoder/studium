# US-8.3 Objava i povlačenje obaveštenja (ST-008, tim 2)

Kao član nastavnog osoblja, želim da objavim nacrt i povučem objavljeno obaveštenje, kako bi studenti videli samo važeće informacije.

| Zadatak | Gde je urađeno | Test |
| --- | --- | --- |
| Prelaz Nacrt → Objavljeno sa zapisom vremena objave | `AnnouncementPublication.Publish` upisuje `PublishedAt` i `UpdatedAt`; poziva ga `PublishAnnouncementHandler` | `Publish_WhenDraft_SetsPublishedStateAndPublishTime`, `HandleAsync_WhenDraft_SavesPublishedWithPublishTime` |
| Prelaz Objavljeno → Povučeno bez brisanja zapisa | `AnnouncementPublication.Withdraw` menja samo stanje i `UpdatedAt`; `WithdrawAnnouncementHandler` čuva zapis preko `UpdateAsync` | `Withdraw_WhenPublished_KeepsRecordDataAndPublishTime`, `HandleAsync_WhenPublished_SavesWithdrawnWithoutDeletingRecord` |
| Odbiti nedozvoljene prelaze uz jasnu poruku | kodovi `OnlyDraftCanBePublished` i `OnlyPublishedCanBeWithdrawn`, poruka iz `AnnouncementPublication.MessageFor`; endpoint vraća 409 sa `error` i `message` | `Publish_WhenWithdrawn_ReturnsOnlyDraftCanBePublished`, `Withdraw_WhenDraft_ReturnsOnlyPublishedCanBeWithdrawn`, `Withdraw_WhenAlreadyWithdrawn_ReturnsOnlyPublishedCanBeWithdrawn` |
| Ponovljena potvrda objave ne pravi duplikat | objava već objavljenog vraća isto obaveštenje, sa istim `Id` i istim vremenom objave; ne poziva se `AddAsync` | `Publish_WhenAlreadyPublished_KeepsOriginalPublishTime`, `HandleAsync_WhenAlreadyPublished_DoesNotCreateDuplicateAndKeepsPublishTime` |
| Test za svaki dozvoljen i zabranjen prelaz | `tests/Tests/Domain/Announcements/AnnouncementPublicationTests.cs` | tabela ispod |

## Prelazi stanja

| Iz \ U | Objavljeno | Povučeno |
| --- | --- | --- |
| Nacrt | dozvoljeno, upisuje se vreme objave | zabranjeno (`OnlyPublishedCanBeWithdrawn`) |
| Objavljeno | ponovljena objava: bez promene, bez duplikata | dozvoljeno, zapis ostaje |
| Povučeno | zabranjeno (`OnlyDraftCanBePublished`) | zabranjeno (`OnlyPublishedCanBeWithdrawn`) |

```mermaid
stateDiagram-v2
    [*] --> Nacrt: US-8.2
    Nacrt --> Objavljeno: objava (PublishedAt = sada)
    Objavljeno --> Objavljeno: ponovljena objava (bez promene)
    Objavljeno --> Povuceno: povlačenje (zapis ostaje)
```

## Tok zahteva

1. `POST /api/obavestenja/{id}/objava` ili `POST /api/obavestenja/{id}/povlacenje`; korisnik se uzima samo iz sesije.
2. Handler čita obaveštenje (`IAnnouncementRepository.FindByIdAsync`); nepostojeće je prazan objekat → 404.
3. Pravo se proverava preko `IAnnouncementAccess.CanPublishAsync` (US-8.4), i za objavu i za povlačenje → 403.
4. Domenski servis `AnnouncementPublication` odlučuje da li je prelaz dozvoljen → 409 sa kodom i porukom.
5. Izmenjeno obaveštenje se čuva preko `UpdateAsync` → 204.

Studenti vide samo objavljena obaveštenja (US-8.6), pa povučeno obaveštenje nestaje iz njihove liste, a zapis ostaje u JSON tabeli. Bez izuzetaka i `null` vrednosti: sve vraća `Result` sa kodom.

## Zavisnosti

- Oslanja se na: US-8.1 (model `Announcement` i port `IAnnouncementRepository`, Mateja), US-8.2 (nacrt, Marko), US-8.4 (`CanPublishAsync`, Tamara).
- Na nju se nadovezuje: US-8.6 (lista objavljenih za studenta, Milena).

## Kod i testovi

- Kod: `src/Domain/Announcements/AnnouncementPublication.cs`, `AnnouncementErrorCodes.cs`, `src/Application/Announcements/PublishAnnouncementHandler.cs`, `WithdrawAnnouncementHandler.cs`, `src/Api/Announcements/AnnouncementPublicationEndpoints.cs`
- Testovi: `tests/Tests/Domain/Announcements/AnnouncementPublicationTests.cs` (6), `tests/Tests/Application/Announcements/PublishAnnouncementHandlerTests.cs` (5), `WithdrawAnnouncementHandlerTests.cs` (4)
- Pokretanje: `dotnet test Solution.sln --filter "FullyQualifiedName~AnnouncementPublication|FullyQualifiedName~PublishAnnouncementHandler|FullyQualifiedName~WithdrawAnnouncementHandler"`