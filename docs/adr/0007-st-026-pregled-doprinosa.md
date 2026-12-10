# ADR-0007: ST-026 pregled doprinosa — identitet iz sesije, isti odgovor za „ne postoji” i „nije vaše”, Result sa kodovima greške

- **Status:** Predložen
- **Datum:** 2026-12-05
- **Vlasnici:** tim 1, ST-026
- **Pogođene projektne celine:** `Application/Contributions`, `Infrastructure/Contributions`, `Api` (`ContributionEndpoints`), `ConsoleUi`, `tests`

## Kontekst

Prva verzija HTTP pregleda doprinosa (PR #72) uzimala je `userId` i `role` iz query parametara, uz komentar da je to privremeno do prijave. Zato je bilo moguće poslati `role=Teacher` i pročitati ili pregledati tuđe doprinose. Recenzija je tražila da se pozivalac određuje samo iz proverenog identiteta, uz proveru prava nad konkretnim izvođenjem i negativne HTTP testove.

Prijava sesijom već postoji u `main` (`SessionAuthenticationHandler`, politika `SessionOnlyPolicy`), a angažovanja nastavnog osoblja po izvođenjima daje `IStaffOfferingsReader` (US-7.2, tim 2).

Dodatni uslovi:

- nastavno osoblje sme da vidi samo doprinose izvođenja na kome je angažovano, a doprinos je vezan za zaduženje (ST-025), ne za izvođenje;
- predmet traži rad po uzoru na Logger–Bloger (SOLID, Clean Architecture): interfejsi u `Application`, `sealed` servisi, `Result` sa kodovima grešaka, Moq testovi i `LayeringTests`;
- u repozitorijumu već postoje zajednički `Domain.Common.Result` (ADR-0006) i poseban rezultat tima za materijale (ADR-0005);
- raniji model doprinosa koristio je `int` za ID-eve, a identitet iz sesije je `Guid`; tim je dogovorio `public Guid Id { get; }` uz `Id = Guid.NewGuid();`.

## Odluka

1. **Identitet i prava samo sa servera.** `ContributionViewer` se pravi isključivo u `ViewerResolver` iz ID-ja iz sesije i iz aktivnih angažovanja tog korisnika (`IStaffOfferingsReader`). Nastavno osoblje je samo ko je angažovan na izvođenju kome doprinos pripada (odgovornost različita od `Unknown`). Obe GET rute (`GET /contributions`, `GET /contributions/{id}`) su u grupi sa `RequireAuthorization(SessionOnlyPolicy)`. Parametri `userId` i `role` se u njima ne čitaju. POST rute (potvrda i vraćanje na dopunu) nisu menjane i ostaju van ove odluke dok se ne prebace na isti mehanizam.
2. **Isti odgovor za „ne postoji” i „nemate pravo”.** Oba slučaja daju kod `doprinos.nije_dostupan`, status 404 i istu poruku, da se ne otkrije da tuđi doprinos postoji. Za nedostajuću prijavu postoji kod `doprinos.korisnik_obavezan` (401).
3. **Pravo pristupa je na jednom mestu.** `ContributionReadService.CanView`: autor ili osoblje izvođenja kome pripada zaduženje doprinosa. Api ne poznaje pravila; samo prevodi kod greške u HTTP status.
4. **Rezultat je `Domain.Common.Result<T>` (ADR-0006), sa kodom greške oblika `oblast.razlog` u polju `Error`**, a poruka za korisnika dolazi iz `ContributionErrorCodes.MessageFor`. Pri neuspehu `Value` je bezbedan prazan objekat. Ovim se ne uvodi novi tip rezultata.
5. **DTO-i su `sealed` klase sa praznim konstruktorom**, ne `record`-i, da bi neuspeh mogao da vrati prazan objekat umesto `null`. Imena JSON polja su ostala ista.
6. **Pregled pretpostavlja `Guid` ID-eve** (doprinos, verzija, dokaz, autor, zaduženje, faza), po dogovoru tima. Sama promena domena je zaseban commit, van ove odluke.
7. **Privremeni port `IContributionOfferingReader` (zaduženje → izvođenje).** Dok ST-025 ne obezbedi vezu, koristi se memorijski adapter sa demo podacima. Ako se veza ne zna, osoblje ne dobija pristup (zatvoreno po defaultu), a autor svoj doprinos vidi.

## Posledice

- **Koristi:** ne može se lažirati korisnik ni uloga; osoblje je ograničeno na svoja izvođenja; tuđi doprinosi se ne mogu „opipati” razlikom odgovora; pravilo pristupa se menja na jednom mestu; servis se testira bez infrastrukture i bez HTTP-a.
- **Kompromisi:** javni ugovor DTO-a promenjen je iz `record` u klase (isti JSON); `ContributionQueries` je uklonjen; u aplikacionom sloju postoje dva tipa „ko gleda” dok se potvrda ne prebaci: stari `Viewer` (uloga) za `ContributionReviewHandler` i novi `ContributionViewer` za pregled.
- **Rizici:** dok veza zaduženje → izvođenje ostaje demo adapter, stvarno osoblje ne vidi ništa; `AddContributions()` puni demo podatke u svim okruženjima (bezbedno dok prijave van `Development` nema); `ReviewResult` još nije `Result`, a POST rute za potvrdu i vraćanje nemaju prijavu i čitaju ulogu iz zahteva (kao što je bilo i u pregledu pre ove izmene); `LayeringTests` važe za ceo repozitorijum.
- **Potrebni testovi:** pozitivni, negativni i granični slučajevi servisa (Moq), `ViewerResolver`, HTTP testovi nad stvarnim Api-jem (401 bez sesije, 404 za tuđe i nepostojeće, lažni `userId` i `role`, nastavnik i asistentkinja po izvođenjima) i `LayeringTests`.

## Povezanost sa specifikacijom

- **Pogođeni zahtevi:** ST-026 (Read i prikaz); dodiruje ST-025 (zaduženja) i ST-007 (angažovanja, samo čitanje)
- **Promena javnih ugovora i zavisnosti:** DTO-i `Contribution*Dto` i `EvidenceDto` postaju klase; novi `IContributionReadService`, `IContributionOfferingReader`, `ContributionViewer`, `ViewerResolver`, `ContributionErrorCodes`; uklonjen `ContributionQueries`. `ContributionReviewHandler`, `Viewer`, `ReviewResult`, POST rute i domenski model nisu menjani. Ugovori drugih timova nisu menjani.
- **Uticaj na čuvanje i migraciju podataka:** nema; skladište je u memoriji (`InMemoryContributionReader`).
- **Testovi koji proveravaju odluku:** `ContributionReadServiceTests`, `ViewerResolverTests`, `ContributionViewerTests`, `ContributionErrorCodesTests`, `ContributionEndpointsTests`, `LayeringTests`

## Razmotrene alternative

- **Ostaviti `userId` i `role` u query-ju uz proveru formata:** ne rešava lažiranje; svako bi mogao da postavi ulogu.
- **Vraćati 403 za tuđi doprinos:** otkriva da zapis postoji; izabran je isti 404 kao za nepostojeći.
- **Ulogu (`Teacher`) čitati iz tokena ili zahteva:** uloga na nivou naloga ne kaže na kom izvođenju korisnik predaje; pravo mora da se proveri nad konkretnim izvođenjem.
- **Proveru prava staviti u Api:** pravilo bi bilo nedostupno testovima servisa i moglo bi se razlikovati između Api-ja i konzole.
- **`Result` sa kodom i porukom (`Domain.Results.Result<T>`, `Error(Code, Message)`) ili poseban tip tima:** u repozitorijumu već postoje tri varijante, a nova bi bila četvrta. `Domain.Common.Result<T>` već koristi modul početne strane sa kodovima u polju `Error`.
- **Izuzeci ili `null` za „nije pronađeno”:** protivi se ADR-0006 i uzoru.
- **`record` DTO-i uz `null` pri neuspehu:** pozivalac bi morao da proverava `null`; klase sa praznim konstruktorom daju bezbedan prazan objekat.
- **Čekati ST-025 pa tek onda proveravati izvođenje:** ostavilo bi pregled otvorenim za sve osoblje; privremeni port zadržava proveru i zamenjuje se bez izmene servisa.
