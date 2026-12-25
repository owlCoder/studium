# US-8.5 Izmena i evidencija vremena (ST-008, tim 2)

Kao član nastavnog osoblja, želim da izmenim nacrt ili objavljeno obaveštenje, kako bih ispravio grešku u tekstu.

| Zadatak | Gde je urađeno | Test |
| --- | --- | --- |
| Endpoint za izmenu naslova i teksta uz istu validaciju | `PUT /api/obavestenja/{id}`; `EditAnnouncementHandler` poziva isti `Announcement.Validate()` kao čuvanje nacrta (US-8.1, US-8.2) | `PrazanNaslov_VracaTitleRequired_INeUpisuje` |
| Ažurirati vreme poslednje izmene | handler upisuje `UpdatedAt` iz `TimeProvider` | `IzmenaObjavljenog_MenjaUpdatedAt_ANeCreatedAt` |
| Sačuvati autora i vreme nastanka nepromenjene | handler prepisuje `AuthorId`, `CreatedAt`, stanje i vreme objave iz postojećeg zapisa | `IzmenaObjavljenog_MenjaUpdatedAt_ANeCreatedAt` |
| Test: izmena menja `updated_at`, a ne `created_at` | `tests/Tests/Application/Announcements/EditAnnouncementHandlerTests.cs` (Moq za skladište i pristup, fiksni sat) | `IzmenaObjavljenog_MenjaUpdatedAt_ANeCreatedAt` |

## Ruta

`PUT /api/obavestenja/{id}`, samo za prijavljenog korisnika. Korisnik se uzima iz sesije, nikad iz zahteva.

Telo zahteva:

```json
{ "title": "Vežbe u ponedeljak", "body": "Vežbe su u ponedeljak u 10h, u učionici A1." }
```

| Ishod | Odgovor |
| --- | --- |
| Izmena uspela | 204 bez tela |
| Bez prijave | 401 |
| Korisnik nije angažovano osoblje na tom izvođenju (US-8.4) | 403 `AnnouncementAccessDenied` |
| Obaveštenje ne postoji | 404 `AnnouncementNotFound` |
| Prazan naslov ili tekst, ili samo razmaci | 400 `TitleRequired` ili `BodyRequired` |
| Povučeno obaveštenje | 400 `AnnouncementWithdrawn` |

## Pravila

- Menjaju se samo naslov i tekst. Autor, izvođenje, stanje, vreme nastanka i vreme objave ostaju isti.
- Vreme poslednje izmene (`updated_at`) postaje trenutno vreme; vreme nastanka (`created_at`) se ne menja.
- Mogu da se menjaju nacrt i objavljeno obaveštenje; povučeno ne može.
- Validacija je ista kao pri čuvanju nacrta, jer obe priče koriste `Announcement.Validate()` iz modela.
- Pristup proverava zajednički port `IAnnouncementAccess` iz US-8.4, pre bilo kakve izmene.
- Handler zna samo za portove `IAnnouncementRepository` i `IAnnouncementAccess`, a ne za JSON fajl, pa promena skladišta ne menja ovaj kod.
- Bez izuzetaka, `null` vrednosti i `record` tipova.

## Kod

| Sloj | Fajl |
| --- | --- |
| Application | `src/Application/Announcements/EditAnnouncementHandler.cs` |
| Application | `src/Application/Announcements/EditAnnouncementErrorCodes.cs` |
| Api | `src/Api/Announcements/EditAnnouncementEndpoint.cs`, `EditAnnouncementRequest.cs`, registracija u `src/Api/Program.cs` |
| Testovi | `tests/Tests/Application/Announcements/EditAnnouncementHandlerTests.cs` |

## Testovi

| Test | Šta proverava |
| --- | --- |
| `IzmenaObjavljenog_MenjaUpdatedAt_ANeCreatedAt` | novi naslov i tekst, novo `UpdatedAt`; `CreatedAt`, autor, vreme objave i stanje isti |
| `PrazanNaslov_VracaTitleRequired_INeUpisuje` | naslov od samih razmaka se odbija i ništa se ne upisuje |
| `NepostojeceObavestenje_VracaNotFound` | nepostojeće obaveštenje vraća `AnnouncementNotFound` |
| `PovucenoObavestenje_SeNeMenja` | povučeno obaveštenje vraća `AnnouncementWithdrawn` i ništa se ne upisuje |
| `OsobljeBezAngazovanja_VracaAccessDenied_INeUpisuje` | osoblje bez angažovanja dobija `AnnouncementAccessDenied` (US-8.4) |

## Zavisnosti

- US-8.1 (Mateja): model `Announcement`, `Validate()` i port `IAnnouncementRepository`.
- US-8.4 (Tamara): port `IAnnouncementAccess` i provera angažovanja u ovom handleru.
- US-7.5 (Dijana): korisnik iz sesije (`TryGetSessionUserId`).
