# ADR-0008: Trajno čuvanje obaveštenja u JSON fajlu (ST-017)

- **Status:** Prihvaćen
- **Datum:** 2026-12-28
- **Vlasnici:** Tim 6 (Zoran Mišić, Ivana Radan)
- **Pogođene projektne celine:** Application (Notifications), Infrastructure (Notifications), Api (Program.cs), Tests

## Kontekst

Obaveštenja (skladište D1) su se čuvala samo u memoriji, pa su nestajala posle ponovnog pokretanja. Opšti zahtev 4.1 traži da potvrđene promene ostanu dostupne posle restarta, da početni podaci ne prepišu postojeće i da se neispravno skladište prijavi, bez stvaranja prazne evidencije. Zahtev 4.3 traži da se prazna lista razlikuje od neuspešnog učitavanja.

## Odluka

- `JsonNotificationRepository` implementira **iste portove** (`INotificationReader`, `INotificationWriter`) kao memorijsko skladište, pa handleri i kontroleri ostaju isti.
- Format fajla, čitanje i upis su u `NotificationsJsonFile`: verzija formata i lista zapisa; zapis se vraća u domen preko `Notification.Create`, pa važe iste domenske provere.
- Fajl se čita jednom, pri prvom pristupu. Svaka potvrđena promena odmah se upisuje: prvo u privremeni fajl, pa se njime menja stari. Ako upis ne uspe, promena se poništava i vraća se `false`.
- Nema fajla → prazno skladište. Oštećen fajl, nepoznata verzija, neispravan zapis ili duplikat → skladište je neispravno, upis se odbija i fajl se ne prepisuje.
- Početni podaci (seed): pri pokretanju API-ja, samo ako fajl ne postoji, upisuju se demo obaveštenja (`DemoNotifications`, `NotificationsJsonFile.EnsureCreated`); postojeći fajl, ispravan ili oštećen, ne dira se. Skripte `scripts/seed-st017.ps1` i `scripts/seed-st017.sh` brišu fajl i ponovo pokreću API.
- Novi port `INotificationStoreStatus` kaže da li skladište radi, pa handler razlikuje „nema obaveštenja“ od „skladište ne radi“ (4.3), bez menjanja postojećih portova.
- Prema ADR-0006 nema bacanja izuzetaka. Izuzeci .NET-a pri radu sa fajlom i JSON-om hvataju se samo u `NotificationsJsonFile` (granica sa frameworkom) i odmah postaju ishod sa porukom.
- Putanja: ključ `Notifications:JsonFilePath`, podrazumevano `App_Data/st-017/obavestenja.json`. Testovi zadaju privremeni fajl.
- Istovremeni zahtevi se redaju kroz `SemaphoreSlim`; pretpostavka je jedan proces.

## Posledice

- Koristi: obaveštenja i stanje „pročitano“ preživljavaju restart; duplikat po paru primalac + ključ događaja nije moguć ni posle restarta; tuđi kod nije menjan.
- Kompromisi: pri svakom upisu prepisuje se ceo fajl (O(n)), prihvatljivo za ovu količinu podataka; migracija postoji samo kroz polje `version`.
- Rizik: više procesa nad istim fajlom nije podržano.

## Povezanost sa specifikacijom

- **Pogođeni zahtevi:** ST-017; opšti zahtevi 4.1 i 4.3
- **Promena javnih ugovora i zavisnosti:** novi port `INotificationStoreStatus`; postojeći portovi nepromenjeni; bez novih paketa
- **Uticaj na čuvanje i migraciju podataka:** fajl `App_Data/st-017/obavestenja.json`, verzija 1
- **Testovi koji proveravaju odluku:** `NotificationStoreContractTests` (isti ugovor za memorijsko i JSON skladište), `JsonNotificationRepositoryTests` (restart, status „pročitano“, duplikat, nepostojeći, oštećen i fajl nepoznate verzije), `NotificationsSeedTests` (seed ne prepisuje postojeće), API testovi obaveštenja nad privremenim fajlom

## Razmotrene alternative

- **SQLite (kao ADR-0007):** jača pravila u bazi, ali nova zavisnost i SQL za jednu tabelu; za obim ST-017 nepotrebno.
- **Promena postojećih portova da vraćaju `Result`:** zahtevala bi izmenu tri handlera i oko 30 testova; izabran je poseban port za status.
- **Zadržati memoriju:** ne ispunjava zahtev 4.1.
