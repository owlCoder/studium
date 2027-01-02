# Upotreba alata veštačke inteligencije – ST-004: cijeli tok sa trajnim čuvanjem i početni podaci (Sara Samardžić, tim 5)

## Alat

Claude (Anthropic), korišćen kao asistent u razgovoru. AI je samo čitao kod sa GitHub-a (javni repozitorijum)
i predloge provjeravao na svojoj kopiji; nije imao pristup mom računaru niti pravo da mijenja repozitorijum.
Sve izmjene unosim ručno u Visual Studio-u, a build, testove, demo i commit-ove radim lokalno, samo preko Visual Studio-a.

## Za šta je AI korišćen

- Čitanje kartice sa Tapiz board-a i poruka kolega (Magdalena, Nikola) i pravljenje plana rada po koracima.
- Pregled postojećeg koda u `main` grani: `FullFlowDemo`, `St005ReplacementScenario`, SQLite repozitorijumi,
  `AssignResponsibleTeacherHandler` i `GetAcademicYearOverviewHandler`.
- Predlog klase za početne podatke (`InitialAcademicData`): stalni identifikatori, upis samo u praznu bazu,
  izvođenja kroz domenska pravila (`ChangeState`, `Archive`) umjesto direktnog upisa stanja.
- Predlog izmjena u `FullFlowDemo` (SQLite umjesto memorije, dodjela odgovornog preko handlera, pregled godina,
  ponašanje pri ponovnom pokretanju, putanja do baze kao parametar).
- Predlog testova: 7 testova za početne podatke (pozitivni i negativni) i izmjena smoke testa za prvo i ponovno pokretanje.
- Nacrt dokumentacije ([st-004-tok-baza.md](st-004-tok-baza.md)) i ovog fajla.
- Uputstva za Git u Visual Studio-u (Pull, nova grana, commit) i za otvaranje projekta poslije premještanja foldera.

## Šta se radi i provjerava ručno

- Svaki predlog unosim ručno, pokrećem build, oba demo pokretanja (`--tok` dva puta zaredom) i testove
  (`dotnet test`), i tek tada radim commit.
- Pokrenut je cijeli skup testova rješenja (2103, 0 palo), da se provjeri da izmjene ne kvare tuđe dijelove.
- Provjerena je usklađenost sa pravilima tima: bez `throw` i `catch`, sve preko zajedničkog `Result`.
- Tuđe handlere (Magdalenin, Nikolin) samo koristim, ne mijenjam ih.

## Greške AI-ja koje su uočene i ispravljene

- Prva verzija `FullFlowDemo` je uvijek koristila isti fajl baze, pa bi postojeći `FullFlowDemoSmokeTests`
  pao (očekivao je 3 odbijena koraka i praznu memoriju). Uočeno pregledom postojećih testova prije commit-a;
  ispravljeno dodavanjem putanje kao parametra i izmjenom smoke testa (privremena baza po testu).
- Novi test fajl je koristio `Domain.Common.Result` i pao na `CS0234` zbog sukoba sa namespace-om `Tests.Domain`;
  ispravljeno dodavanjem `using Domain.Common`.
- Predložena komanda `Tests.exe --filter ...` više ne pokreće testove poslije promjene `Tests.csproj` na `main`
  (ništa ne ispisuje); koristi se `dotnet test`.

## Pravila tima za rad uz AI

Od ovog sprinta AI na početku rada čita [pravila za rad uz AI](pravila-za-ai.md) (bez izuzetaka i `null`,
`Result`, slojevi, testovi uz svaku radnju, šta AI ne smije sam da mijenja), a predlozi se provjeravaju
po koracima iz tog dokumenta.

## Sprint „početni podaci i demonstracija sistema" (grana `feature/seed-demo-tim-5`)

### Za šta je AI korišćen

- Čitanje plana tima i dogovor sa članovima: predlozi poruka za Nikolu (putanja i povezivanje sa Api-jem),
  Magdalenu (nalozi) i Mateju iz tima 2 (zajednička seed skripta).
- Pregled seed skripte tima 2 i predlog zajedničke `scripts/seed.ps1` i `scripts/seed.sh`: dio tima 2 prenesen
  bez izmjena, ispod njega brisanje baze tima 5, a `dotnet run` jednom na kraju (kako je tražila Mateja).
- Predlog klase `Tim5Database.OpenAsync` (otvaranje baze, šema i punjenje prazne baze iz `InitialAcademicData`)
  i 3 testa za nju; `--tok` je prebačen da koristi istu metodu kao Api.
- Predlog metode `InitialAcademicData.AddAccountsAsync` (Petar, Ana i Marko kao stvarni nalozi preko
  `IUserRepository`, samo ako ne postoje) po Magdaleninom prijedlogu, i 5 testova za nju.
- Pregled mojih fajlova po pravilima tima i nacrt sekcije „Početni podaci i seed" u README-u.

### Šta je urađeno ručno ili drugačije od predloga

- `seed.sh` je sačuvan sa LF krajem reda (inače ne radi na Linux-u i macOS-u).
- `Program.cs` nisam mijenjala: po dogovoru tima povezivanje `Tim5Database` i naloga sa Api-jem radi Nikola.
- Fajlove tima za naloge (`DemoUsers`) i tuđe registracije nisam dirala; nalozi se dodaju samo preko `AddAsync`.
- Naših 17 testova (`Tim5DatabaseTests`, `InitialAcademicDataTests`, `InitialAccountsTests`, `FullFlowDemoSmokeTests`)
  pokrenuto je poslije svakog koraka.

### Greške AI-ja koje su uočene i ispravljene

- U `AddAccountsAsync` AI je pretpostavio da `User.Activate` vraća naš `Result` (`Domain.Common`), a vraća
  `Result` tima za naloge (`Domain.Results`), pa build nije prošao (`CS1061`, `CS0029`). Ispravljeno prevođenjem
  njihove greške u naš `Result` (`activated.Error is AccountError error`).
- U kodu iz prethodnog sprinta (PR #253) AI je predložio ili zadržao `.First(...)` (baca izuzetak kad nema rezultata),
  `Value!` i `FirstOrDefault`. Na korak sa `FirstOrDefault` je ukazao Stefan u pregledu PR-a, a ostalo je uočeno
  pri provjeri pravila „bez null"; ispravljeno provjerom tipa (`is not SqliteStore store`) i listama.
- AI je u komentarima ostavio riječi `null` i `try/catch`, a u smoke testu je bio `try/finally`, što pravila tima
  ne dozvoljavaju. Komentari su preformulisani, a vraćanje konzole je prebačeno u `TearDown`.
