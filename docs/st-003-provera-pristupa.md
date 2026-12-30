# ST-003: provera identiteta i ovlašćenja nad katalogom predmeta

Radna tačka 5 (tim 9), autor: marovichn.

## Obim

- Provera pri svakom zahtevu na serveru: identitet, uloga i da li je nalog i dalje aktivan.
- Katalog predmeta (ST-003) koristi samo administrator: `GET /courses`, `GET /courses/{id}`, `PUT /courses/{id}`.
- Odbijanje nedozvoljenih radnji: nalog administratora, nastavnika ili asistenta preko `POST /users`
  pravi samo administrator (401 bez sesije, 403 za ostale). Pravljenje studentskog naloga nije menjano.
- Van obima: prijava i sesije (ST-002), evidencija naloga (ST-001), poslovna pravila samog kataloga.

## Ishodi

| Stanje | Odgovor |
| --- | --- |
| Nema sesije, nalog ne postoji, deaktiviran ili neaktiviran | 401 |
| Nalog je u redu, ali uloga nije dozvoljena | 403 |
| Aktivan administrator | zahtev stiže do slučaja upotrebe |

## Kod

| Sloj | Putanja |
| --- | --- |
| Application | `src/Application/Courses/Access` (`AuthorizeRequestHandler`, port `IAccountReader`) |
| Infrastructure | `src/Infrastructure/Courses/Access` (adapter nad evidencijom korisnika) |
| Api | `src/Api/Courses/Access` (filter, `RequireRoles`, port `IRequestIdentityResolver`) |
| Testovi | `tests/Tests/Courses/Access` |

## Novi endpoint kataloga

Svaki novi endpoint kataloga (npr. kreiranje, deaktivacija, ponovna aktivacija) dobija
`.RequireRoles(UserRole.Administrator)`.
