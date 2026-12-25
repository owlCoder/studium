# US-8.6 Upit liste obaveštenja za studenta (ST-008, tim 2)

Kao student, želim da dobijem objavljena obaveštenja svog izvođenja od najnovijeg, kako ne bih propustio važnu informaciju.

| Zadatak | Gde je urađeno | Test |
| --- | --- | --- |
| Upit samo za stanje Objavljeno | `ListStudentAnnouncementsHandler`: uslov `State == AnnouncementState.Published` | `HandleAsync_StudentDobijaDvaObjavljena_ANeDobijaNacrt` |
| Ograničiti na izvođenja sa aktivnim članstvom | handler čita samo izvođenja iz `IStudentOfferingsReader.ListActiveForStudentAsync` (US-7.1), koji vraća samo aktivna članstva | prekid članstva: `PrekinutoClanstvo_SeIzostavlja` (US-7.1, `JsonStudentOfferingsReaderTests`); moj test proverava da se obaveštenja traže samo za izvođenja koja port vrati |
| Sortirati po vremenu objave, najnovije prvo | `OrderByDescending(a => a.PublishedAt)` | `HandleAsync_StudentDobijaDvaObjavljena_ANeDobijaNacrt` (redosled „Novije”, pa „Starije”) |
| Test: student dobija dva objavljena, a ne dobija nacrt | `tests/Tests/Application/Announcements/ListStudentAnnouncementsHandlerTests.cs` (Moq za oba porta) | `HandleAsync_StudentDobijaDvaObjavljena_ANeDobijaNacrt` |

## Ruta

`GET /api/obavestenja`, samo za prijavljenog korisnika. Student se uzima iz sesije, nikad iz zahteva. Bez prijave odgovor je 401.

Odgovor je lista obaveštenja, najnovije prvo. Primer sa početnim podacima za ERS 2026/27:

```json
[
  { "id": "88888888-0000-0000-0000-000000000002", "offeringId": "33333333-0000-0000-0000-000000000001", "title": "Prvi kolokvijum", "body": "Prvi kolokvijum je 15. decembra u 12h.", "publishedAt": "2026-12-02T11:00:00+00:00" },
  { "id": "88888888-0000-0000-0000-000000000001", "offeringId": "33333333-0000-0000-0000-000000000001", "title": "Vežbe u petak", "body": "Vežbe su u petak u 10h, u učionici A1.", "publishedAt": "2026-12-01T10:00:00+00:00" }
]
```

Nacrt „Konsultacije” i povučeno „Otkazano predavanje” iz početnih podataka se ne vraćaju.

## Pravila

- Vraćaju se samo obaveštenja u stanju Objavljeno; nacrt i povučeno obaveštenje se ne vraćaju.
- Izvođenje na kome je članstvo prekinuto se ne vidi.
- Arhivirano izvođenje (ST-004) se takođe ne vidi, jer `Program.cs` uvezuje `NonArchivedStudentOfferingsReader`.
- Student bez aktivnog članstva dobija praznu listu.
- Obaveštenja sa svih izvođenja studenta su u jednoj listi, poređana po vremenu objave, najnovija prvo.
- Handler zna samo za portove `IStudentOfferingsReader` i `IAnnouncementRepository`, a ne za JSON fajlove, pa promena skladišta ne menja ovaj kod.
- Bez izuzetaka, `null` vrednosti i `record` tipova.

## Kod

| Sloj | Fajl |
| --- | --- |
| Application | `src/Application/Announcements/ListStudentAnnouncementsHandler.cs` |
| Application | `src/Application/Announcements/StudentAnnouncementDto.cs` |
| Api | `src/Api/Announcements/StudentAnnouncementsEndpoint.cs`, registracija u `src/Api/Program.cs` |
| Testovi | `tests/Tests/Application/Announcements/ListStudentAnnouncementsHandlerTests.cs` |

## Zavisnosti

- US-8.1 (Mateja): model `Announcement` i port `IAnnouncementRepository`.
- US-7.1 (Mateja): `IStudentOfferingsReader`, samo aktivna članstva.
- US-8.3 (Svetislav): objava postavlja stanje Objavljeno i vreme objave, koje ovaj upit čita.