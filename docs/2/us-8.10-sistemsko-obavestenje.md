# US-8.10 Sistemsko obaveštenje pri objavi (ST-008, tim 2)

Kao student, želim da dobijem sistemsko obaveštenje kada se nešto objavi, kako ne bih morao stalno da proveravam predmet.

| Zadatak | Gde je urađeno | Test |
| --- | --- | --- |
| Pri objavi kreirati sistemsko obaveštenje primaocima (ST-017) | `AnnouncementPublishedNotifier`, poziva se posle uspešne objave u `AnnouncementPublicationEndpoints` (`POST /api/obavestenja/{id}/objava`) | `HandleAsync_KadaJeObjavljeno_PraviTacnoJednoObavestenjePoStudentu` |
| Ne slati obaveštenje za nacrt ni za povlačenje | notifier prihvata samo stanje Objavljeno, a ostalo odbija kodom `AnnouncementNotPublished`; povlačenje i čuvanje nacrta ga ne pozivaju | `HandleAsync_KadaJeNacrt_VracaNotPublished_INistaNeSalje`, `HandleAsync_KadaJePovuceno_VracaNotPublished_INistaNeSalje` |
| Test: objava jednog obaveštenja pravi tačno jedno sistemsko obaveštenje po studentu | ključ događaja `announcement-published:{id}` je isti za isto obaveštenje, pa ponovljena objava ne pravi duplikat | `HandleAsync_KadaJeObjavljeno_PraviTacnoJednoObavestenjePoStudentu` |

## Tok

1. Osoblje objavi nacrt (US-8.3). Pravo objave proverava US-8.4.
2. Ako je objava uspela, endpoint poziva `AnnouncementPublishedNotifier.HandleAsync(id)`.
3. Notifier učita obaveštenje i proveri da je stanje Objavljeno.
4. Preko `INotificationRecipientReader` (ST-017) uzme studente sa aktivnim upisom na izvođenju.
5. Preko `INotificationRecorder` (ST-017) svakom studentu upiše jedno obaveštenje tipa „objavljen sadržaj" sa vezom na obaveštenje.

## Pravila

- Bez izuzetaka i `null`: notifier vraća `Result`, a neobjavljeno obaveštenje je `Result.Failure(AnnouncementNotificationErrorCodes.NotPublished)`.
- Handler objave (US-8.3) nije menjan; obaveštavanje je dodat korak posle uspešne objave (Open/Closed).
- Notifier zavisi samo od interfejsa (`IAnnouncementRepository`, `INotificationRecipientReader`, `INotificationRecorder`), a konkretne klase bira `Program.cs` (Dependency Inversion).
- Sistemska obaveštenja čuva skladište tima 6 (ST-017), koje je za sada u memoriji.

## Kod i testovi

- Kod: `src/Application/Announcements/AnnouncementPublishedNotifier.cs`, `AnnouncementNotificationErrorCodes.cs`, registracija u `src/Api/Program.cs`, poziv u `src/Api/Announcements/AnnouncementPublicationEndpoints.cs`
- Testovi: `tests/Tests/Application/Announcements/AnnouncementPublishedNotifierTests.cs`s
