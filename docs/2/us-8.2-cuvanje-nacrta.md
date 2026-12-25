\# US-8.2 Čuvanje nacrta obaveštenja (ST-008, tim 2)



Kao član nastavnog osoblja, želim da sačuvam nacrt sa naslovom i tekstom, kako bih ga pripremio pre objave.



| Zadatak | Gde je urađeno | Test |

| --- | --- | --- |

| Endpoint za kreiranje nacrta | `CreateAnnouncementDraftEndpoint`: `POST /api/izvodjenja/{offeringId}/obavestenja`, odgovor 201 sa nacrtom i adresom `/api/obavestenja/{id}` | `HandleAsync\_WhenDraftVezbeUPetak\_SavesItInStateDraft` |

| Validacija: naslov i tekst nisu prazni ni samo razmaci | pravilo je u modelu `Announcement.Validate` (US-8.1); `CreateAnnouncementDraftHandler` ga poziva pre upisa, a razmake sa krajeva uklanja | `HandleAsync\_WhenTitleIsEmptyOrWhitespace\_ReturnsTitleRequiredAndSavesNothing`, `HandleAsync\_WhenBodyIsEmptyOrWhitespace\_ReturnsBodyRequiredAndSavesNothing`, `HandleAsync\_WhenTextHasSurroundingSpaces\_SavesTrimmedText` |

| Upisati autora i vreme nastanka | autor je korisnik iz sesije (`TryGetSessionUserId`), nikad iz zahteva; vreme daje `TimeProvider`, pa je u testu fiksno | `HandleAsync\_WhenDraftVezbeUPetak\_SavesItInStateDraft` |

| Test: nacrt „Vežbe u petak” dobija stanje Nacrt | | `HandleAsync\_WhenDraftVezbeUPetak\_SavesItInStateDraft` |



\## Tok



1\. Endpoint uzima korisnika iz sesije; bez sesije odgovor je 401.

2\. Slučaj upotrebe (`ICreateAnnouncementDraft`) prvo proverava pravo pisanja na izvođenju (`IAnnouncementAccess.CanWriteAsync`, US-8.4).

3\. Pravi nacrt preko `Announcement.CreateDraft` (stanje Nacrt, bez vremena objave) i proverava ga sa `Validate`.

4\. Upisuje ga preko porta `IAnnouncementRepository` u JSON fajl `src/Api/App\_Data/st-008/obavestenja.json` (US-8.1).



Svaki neuspeh je `Result` sa kodom i praznim DTO-om, bez izuzetaka i `null` vrednosti.



| Ishod | HTTP odgovor |

| --- | --- |

| Nacrt sačuvan | 201 i nacrt (`stateName: "Draft"`) |

| Nema sesije | 401 |

| Korisnik nije angažovan na izvođenju (student, osoblje drugog predmeta) | 403 `{ "error": "AnnouncementAccessDenied" }` |

| Prazan naslov ili tekst | 400 `{ "error": "TitleRequired" }` ili `{ "error": "BodyRequired" }` |

| Skladište nedostupno | 500 `{ "error": "StorageUnavailable" }` |



\## Zavisnosti



\- Oslanja se na: US-8.1 (model `Announcement`, port `IAnnouncementRepository`, JSON skladište, Mateja), US-8.4 (`CanWriteAsync`, Tamara), US-7.2 (aktivna angažovanja osoblja, Marko).

\- Na nju se nadovezuju: US-8.3 (objava nacrta) i US-8.5 (izmena).



\## Kako probati



Pokrenuti Api (`dotnet run --project src/Api --environment Development`) i uzeti demo token nastavnika iz loga. Napraviti fajl `nacrt.json`:



```json

{ "title": "Vežbe u petak", "body": "Vežbe su u petak u 10h." }

```



Pa poslati zahtev za ERS 2026/27:



```

curl.exe -k -X POST -H "Authorization: Bearer <token nastavnika>" -H "Content-Type: application/json" --data-binary "@nacrt.json" https://127.0.0.1:<port>/api/izvodjenja/33333333-0000-0000-0000-000000000001/obavestenja

```



Odgovor je 201 sa `"stateName":"Draft"`. Isti zahtev sa tokenom studenta vraća 403.



\## Testovi



\- `tests/Tests/Application/Announcements/CreateAnnouncementDraftHandlerTests.cs`: 8 slučajeva (uspeh, prazan naslov i tekst, bez prava pisanja, uklanjanje razmaka, greška skladišta).

\- `tests/Tests/Architecture/AnnouncementDraftConventionsTests.cs`: produkcioni kod nema `throw`, `return null` ni `record`.

