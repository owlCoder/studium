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