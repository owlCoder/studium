# ST-021 — aktivnosti izvođenja predmeta (tim 15)

Ovaj dokument opisuje deo funkcionalnosti **ST-021** koji je pripremljen u repozitorijumu: evidenciju aktivnosti izvođenja predmeta. Nije zamena za projektnu specifikaciju i **ne predstavlja završenu implementaciju ST-021**; demo podaci i memorijski adapteri služe za razvoj i proveru.

Dijagrami: [arhitektura](activity_team_architecture.png) · [DFD za ST-021 i ST-022](dfd_st021_st022.png)

## Rute

- `POST /Course/{contextSlug}/CreateTeamActivity` dodaje aktivnost izvođenju koje razrešava port `ITeamActivityContextReader` i vraća `201 Created`. Nepostojeći kontekst daje `404`, a nevažeći naziv ili interval daje `400` bez promene stanja. Dupli identifikator aktivnosti vraća `409`.
- `GET /ListTeamActivities` vraća sve aktivnosti sortirane po datumu početka.

## Model

Kanonski zapis aktivnosti je ST-007 tip `Domain.Activities.Activity` (identifikator, izvođenje, vrsta, objavljenost, rok). Taj tip se ne menja; `Domain.TeamActivities.TeamActivity` ga obavija kompozicijom (klasa je `sealed`, pa nasleđivanje nije moguće) i dodaje naziv, opis i početak, koje ST-007 model ne čuva. Timska aktivnost se upisuje sa vrstom `project`, objavljena je i rok joj je kraj aktivnosti. Vrsta `project` nije u registru podržanih vrsta (US-7.6), pa pravilo otvorene aktivnosti ne broji timske aktivnosti u studentske obaveze dok se ST-021 i ST-007 eksplicitno ne povežu. `DateTime` bez oznake zone tumači se kao UTC.

Domen i memorijski adapter ne bacaju izuzetke za neispravne podatke ni za otkazane zahteve: `TeamActivity.TryCreate` vraća `TeamActivityCreation`, a port `ITeamActivityRepository` vraća `TeamActivityAddResult` odnosno `TeamActivityListResult` sa eksplicitnim statusom (`Added`, `DuplicateId`, `InvalidActivity`, `Canceled`). Otkazan zahtev se prema klijentu prijavljuje statusom `499`, a ne izuzetkom.

## Oznaka konteksta

`contextSlug` je kratka oznaka oblika `OZNAKA-GODINA-xxxxx`, gde je `OZNAKA` oznaka predmeta, `GODINA` akademska godina izvođenja (`2026/27` se u putanji piše `2026-27`), a `xxxxx` poslednjih pet znakova identifikatora izvođenja (bez razlike između velikih i malih slova). Isti obrazac važi i za buduće rute pojedinačne aktivnosti (`/Course/{contextSlug}/TeamActivity/{activitySlug}`, gde je `activitySlug` oblika `NAZIV-xxxxx`).

Oznaku iz putanje razrešava isključivo `ITeamActivityContextReader`, pa rukovalac ne zna kako je oznaka nastala. Registrovana implementacija je `OfferingTeamActivityContextReader`: aktivnost pripada **izvođenju predmeta**, pa `TeamActivityContext` nosi identifikator izvođenja (ST-004), koji se dalje predaje ST-007 zapisu kao `OfferingId`. Demo ERS izvođenje 2026/27 sa identifikatorom `33333333-0000-0000-0000-000000000001` daje `ERS-2026-27-00001`, a starija godina `ERS-2025-26-00003`. Kataloška oznaka predmeta (`ERS-11111`) više nije važeći kontekst i vraća `404`. Ruta je preimenovana u `/Course/{contextSlug}/CreateTeamActivity` da se razlikuje od ST-007 evidencije aktivnosti; oznaka i dalje opisuje izvođenje. Spisak demo izvođenja je u `Infrastructure.Demo.DemoActivityOfferings` i zamenjuje se ST-004 čitaocem kada njihov model uđe u `main`. Port vraća `TeamActivityContextLookup` sa statusima `Found`, `NotFound`, `Ambiguous` i `Canceled` — bez izuzetaka. Odgovor API-ja vraća polje `offeringId` (ranije `contextId`).

Oznaka se normalizuje: zadržavaju se slova, cifre, `-`, `_` i `.`, svaki drugi znak (razmak, `/` i sl.) zamenjuje se jednom crticom, a vodeće i završne crtice se uklanjaju. Ako oznaka nakon normalizacije ostane prazna, slug sadrži samo `xxxxx`.

## Primer zahteva

Koristi demo izvođenje iz `DemoActivityOfferings`; ERS 2026/27 daje `ERS-2026-27-00001` kao oznaku konteksta.

```bash
# Demo token se ispisuje pri pokretanju API-ja u Development okruženju.
TOKEN="<demo-token>"

curl -X POST http://localhost:5000/Course/ERS-2026-27-00001/CreateTeamActivity \
  -H "Authorization: Bearer $TOKEN" \
  -H "Content-Type: application/json" \
  -d '{"name":"Timski projekat","description":"Prva faza","startDate":"2026-03-01T08:00:00Z","endDate":"2026-03-15T23:59:00Z"}'
```

## Pristup

Obe rute zahtevaju prijavljenog korisnika (sesija, politika `StudiumSessionOnly`); bez sesije se vraća `401`. Kreiranje aktivnosti sme samo **nastavno osoblje izvođenja** (`ITeamActivityStaffChecker`, ST-005; odvojen od provere koju koriste materijali ST-009); student dobija `403`, a identitet se uzima isključivo iz sesije, nikada iz zaglavlja ili tela zahteva. Demo angažovanja: nastavnik je odgovorni na ERS i nastavnik na OIB izvođenju, asistentkinja je asistent na OIB.

## Ograničenja

Timske aktivnosti se čuvaju samo u memoriji procesa preko porta `ITeamActivityRepository` (`InMemoryTeamActivityRepository`) i gube se pri ponovnom pokretanju. Nema trajne baze, a `GET /ListTeamActivities` vraća aktivnosti svih izvođenja (port nije kontekstno ograničen).
