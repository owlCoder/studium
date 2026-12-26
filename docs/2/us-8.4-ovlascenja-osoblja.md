# US-8.4 Ovlašćenja osoblja po izvođenju (ST-008, tim 2)

Kao vlasnik sistema, želim da obaveštenja piše i menja samo osoblje angažovano na tom izvođenju, kako drugi ne bi mogli da objavljuju u njegovo ime.

| Zadatak | Gde je urađeno | Test |
| --- | --- | --- |
| Provera angažovanja na izvođenju pri svakoj izmeni | `StaffAnnouncementAccess.CanWriteAsync`, poziva se u `EditAnnouncementHandler` pre izmene | `OsobljeBezAngazovanja_VracaAccessDenied_INeUpisuje` |
| Pravo na objavu iz ST-030 | `StaffAnnouncementAccess.CanPublishAsync` i port `IPublishRightReader` (`JsonPublishRightStore`, trajno u JSON fajlu) | `KadaAsistentNemaPravoObjave_VracaAccessDenied`, `KadaAsistentImaPravoObjave_Uspeva_APoOpozivuNe`, `KadaAsistentImaPravoNaDrugomIzvodjenju_VracaAccessDenied` |
| Isključen saradnik uklonjen sa izvođenja | angažovanja se čitaju iz `IStaffOfferingsReader` (US-7.2), koji vraća samo aktivna angažovanja | `CanWriteAsync_KadaJeSaradnikUklonjenSaIzvodjenja_VracaAccessDenied` |
| Odbijen pristup bez otkrivanja sadržaja | `EditAnnouncementEndpoint`: 403 sa telom `{ "error": "AnnouncementAccessDenied" }` | `OsobljeBezAngazovanja_VracaAccessDenied_INeUpisuje` |
| Test: nastavnik drugog predmeta ne može da objavi | | `CanPublishAsync_KadaJeNastavnikDrugogPredmeta_VracaAccessDenied` |

## Pravilo

| Uloga na izvođenju | Piše i menja | Objavljuje |
| --- | --- | --- |
| Odgovorni nastavnik | da | da |
| Nastavnik | da | da |
| Asistent (saradnik) | da | samo sa pravom objave iz ST-030 |
| Uklonjen sa izvođenja, osoblje drugog predmeta, student | ne | ne |

- Korisnik se uzima samo iz sesije (`TryGetSessionUserId`), nikad iz zahteva.
- Provera ide pre provere stanja obaveštenja, pa odbijen korisnik ne saznaje ni da li je obaveštenje povučeno.
- Pravo objave važi samo na jednom izvođenju i može se opozvati bez uklanjanja saradnika. Opoziv važi od sledećeg zahteva, jer se ništa ne pamti unapred.
- Bez izuzetaka i `null`: obe provere vraćaju `Result`, a odbijanje je kod `AnnouncementAccessErrorCodes.AccessDenied`.
- Prava objave se čuvaju trajno u `App_Data/st-008/prava-objave.json` (`version` i niz `rights` sa `user_id` i `offering_id`), isto kao obaveštenja (ADR-0008). Fajl se pravi pri prvom davanju prava, a fajl druge verzije se ne prepisuje.

## Kako koriste ostale priče

Ostale priče ST-008 dobijaju `IAnnouncementAccess` kroz konstruktor (registrovan u `Program.cs`) i proveru pozivaju pre upisa:

- US-8.2 čuvanje nacrta i US-8.5 izmena: `CanWriteAsync(userId, offeringId)`
- US-8.3 objava: `CanPublishAsync(userId, offeringId)`

Kad ST-030 napravi pravu evidenciju prava, menja se samo registracija `IPublishRightReader` u `Program.cs`. Handleri ostaju isti.

## Kod i testovi

- Kod: `src/Application/Announcements/IAnnouncementAccess.cs`, `StaffAnnouncementAccess.cs`, `IPublishRightReader.cs`, `AnnouncementAccessErrorCodes.cs`, `src/Infrastructure/Announcements/JsonPublishRightStore.cs`
- Testovi: `tests/Tests/Application/Announcements/StaffAnnouncementAccessTests.cs`, `EditAnnouncementHandlerTests.cs`, `tests/Tests/Infrastructure/Announcements/JsonPublishRightStoreTests.cs`
