# US-8.11 Zaštita pristupa preko identifikatora (ST-008, tim 2)

Kao vlasnik sistema, želim da nacrt, povučeno i tuđe obaveštenje ne mogu da se otvore direktnom vezom, kako bi podaci ostali zaštićeni.

| Zadatak | Gde je urađeno | Test |
| --- | --- | --- |
| Proveriti članstvo i stanje pri svakom GET zahtevu po ID-u | `GET /api/obavestenja/{id}`, `GetAnnouncementHandler` (svaki zahtev iznova čita obaveštenje, članstvo i angažovanje) | `UpisanStudent_DobijaObjavljenoObavestenje`, `AngazovanoOsoblje_VidiNacrt`, `PovucenoObavestenje_NikoNeVidi` |
| Ista poruka za nepostojeće i nedostupno obaveštenje | oba slučaja vraćaju 404 `AnnouncementNotFound` i prazan objekat | `NepostojeceINedostupno_IstaGreska` |
| Ista pravila za pretragu i broj pogodaka (ST-018) | `AnnouncementSearchSource` daje pretrazi stvarna obaveštenja; pretraga ih filtrira istim pravilom (`ContentAccessPolicy`) | `StudentUPretraziNeVidiNacrt_IBrojPogodakaGaNeBroji` |
| Test: promena ID-a u URL-u ne otkriva nacrt | `tests/Tests/Application/Announcements/GetAnnouncementHandlerTests.cs` | `PromenaIdUUrlNaNacrt_StudentDobijaNotFound` |

## Pravilo vidljivosti

| Ko | Šta vidi |
| --- | --- |
| Student sa aktivnim članstvom na izvođenju | samo objavljeno obaveštenje |
| Osoblje angažovano na izvođenju (US-8.4) | nacrt i objavljeno |
| Svi ostali | ništa |
| Povučeno obaveštenje | niko |

Isto pravilo koristi i pretraga (ST-018): student ne dobija nacrt ni u pogocima ni u broju pogodaka.

## Ruta

`GET /api/obavestenja/{id}`, samo za prijavljenog korisnika; korisnik se uzima iz sesije (US-7.5), nikad iz zahteva.

| Ishod | Odgovor |
| --- | --- |
| Korisnik sme da vidi obaveštenje | 200 sa naslovom, tekstom, stanjem i vremenom objave |
| Bez prijave | 401 |
| Obaveštenje ne postoji, povučeno je ili korisnik nema pravo | 404 `{ "error": "AnnouncementNotFound" }`, uvek isto |

## Pretraga

Pretraga obaveštenja koristi dva izvora: stvarna obaveštenja iz ST-008 (`AnnouncementSearchSource`) i demo obaveštenja ST-018 (`SearchDemoData`), koja ostaju zbog testova tima ST-018. Oba izvora prolaze kroz istu proveru pristupa u `SearchContentHandler`. Za pretragu svih izvođenja port `IAnnouncementRepository` dobio je metodu `ListAllAsync`; postojeće metode nisu menjane.

## Pravila koda

- Handler zna samo za portove `IAnnouncementRepository`, `IStudentOfferingsReader` (US-7.1) i `IAnnouncementAccess` (US-8.4).
- Bez izuzetaka, bez `null` vrednosti i bez `record` tipova; greška se vraća kao `Result` sa praznim objektom `AnnouncementDetailsDto.Empty`.

## Kod

| Sloj | Fajl |
| --- | --- |
| Application | `src/Application/Announcements/GetAnnouncementHandler.cs`, `AnnouncementDetailsDto.cs`, `IAnnouncementRepository.cs` (`ListAllAsync`) |
| Infrastructure | `src/Infrastructure/Search/AnnouncementSearchSource.cs`, `src/Infrastructure/Announcements/JsonAnnouncementRepository.cs` (`ListAllAsync`) |
| Api | `src/Api/Announcements/AnnouncementDetailsEndpoint.cs`, registracije u `src/Api/Program.cs` |
| Testovi | `tests/Tests/Application/Announcements/GetAnnouncementHandlerTests.cs`, `tests/Tests/Infrastructure/AnnouncementSearchSourceTests.cs` |

## Zavisnosti

- US-8.1 (Mateja): model `Announcement` i port `IAnnouncementRepository`.
- US-7.1 (Mateja): aktivna članstva studenta (`IStudentOfferingsReader`).
- US-8.4 (Tamara): angažovanje osoblja (`IAnnouncementAccess`).
- US-7.5 (Dijana): korisnik iz sesije.
- ST-018: pretraga i pravilo pristupa `ContentAccessPolicy`.
