#!/usr/bin/env bash
# Demonstracija ST-031 (termini nastave) i ST-032 (evidencija prisustva) kroz HTTP API,
# za macOS i Linux (radi i u Git Bash-u na Windows-u). Potreban je samo curl.
# Celo uputstvo: docs/st-031-032/pokretanje.md
# Pre pokretanja, u prvom prozoru iz korena repozitorijuma:
#   dotnet run --project src/Api --urls http://localhost:49701
# i sačekati "Application started". Tokeni se kopiraju iz tog prozora.
# Pokretanje ove skripte u drugom prozoru, iz korena repozitorijuma:
#   bash docs/st-031-032/demo-st-031-032.sh

B="http://localhost:49701"
IZVODJENJE="33333333-0000-0000-0000-000000000001"   # ERS 2026/27 (demo)
GRUPA_V1="77777777-0000-0000-0000-000000000001"
STUDENT1="aaaaaaaa-0000-0000-0000-000000000001"     # demo student, član grupe V1

read -r -p "Nalepi 'Demo token sesije nastavnika': " NASTAVNIK
read -r -p "Nalepi 'Demo token sesije studenta': " STUDENT
NASTAVNIK="${NASTAVNIK//[[:space:]]/}"
STUDENT="${STUDENT//[[:space:]]/}"

ODGOVOR=""

# posalji METOD PUTANJA TOKEN [TELO]
posalji() {
  local metod="$1" putanja="$2" token="$3" telo="$4" izlaz kod
  local args=(-s -w $'\n%{http_code}' -X "$metod" "$B$putanja")
  [ -n "$token" ] && args+=(-H "Authorization: Bearer $token")
  if [ -n "$telo" ]; then
    izlaz=$(printf '%s' "$telo" | curl "${args[@]}" -H "Content-Type: application/json; charset=utf-8" --data-binary @-)
  else
    izlaz=$(curl "${args[@]}")
  fi
  kod="${izlaz##*$'\n'}"
  ODGOVOR="${izlaz%$'\n'*}"
  if [ "$kod" = "000" ]; then
    echo "Aplikacija ne odgovara. Da li je pokrenuta (dotnet run --project src/Api --urls http://localhost:49701)?"
    exit 1
  fi
  echo "  $metod $putanja  ->  $kod"
  [ -n "$ODGOVOR" ] && echo "$ODGOVOR"
}

korak() { echo; read -r -p "[Enter] $1"; }

TERMIN='{"kind":"Vežbe","offeringId":"'$IZVODJENJE'","groupId":"'$GRUPA_V1'","startsAt":"2026-12-07T10:00:00","endsAt":"2026-12-07T11:30:00","location":"Učionica 101"}'

korak "1. Nastavnik unosi termin vežbi (ST-031) - očekuje se 201, stanje Planiran"
posalji POST "/sessions" "$NASTAVNIK" "$TERMIN"
ID=$(printf '%s' "$ODGOVOR" | grep -o '"id":"[^"]*"' | head -1 | cut -d'"' -f4)

korak "2. Student pokušava da unese termin - očekuje se 403"
posalji POST "/sessions" "$STUDENT" "$TERMIN"

korak "3. Neispravan termin (završetak pre početka) - očekuje se 400 sa porukom"
posalji POST "/sessions" "$NASTAVNIK" "${TERMIN/11:30:00/09:00:00}"

korak "4. Spisak za prisustvo pre nego što je termin održan - očekuje se 409"
posalji GET "/sessions/$ID/attendance" "$NASTAVNIK"

korak "5. Nastavnik označava termin kao održan - očekuje se 200, stanje Odrzan"
posalji POST "/sessions/$ID/held" "$NASTAVNIK"

korak "6. Spisak za prisustvo (ST-032) - svi su Neevidentirano"
posalji GET "/sessions/$ID/attendance" "$NASTAVNIK"

korak "7. Nastavnik upisuje prisustvo studentu - očekuje se 200"
posalji PUT "/sessions/$ID/attendance/$STUDENT1" "$NASTAVNIK" '{"state":"Prisutan","note":"Došao na vreme"}'

korak "8. Student pokušava sam sebi da upiše prisustvo - očekuje se 403"
posalji PUT "/sessions/$ID/attendance/$STUDENT1" "$STUDENT" '{"state":"Prisutan"}'

korak "9. Spisak posle unosa - 1 unet, ostali Neevidentirano"
posalji GET "/sessions/$ID/attendance" "$NASTAVNIK"

korak "10. Održan termin ne može da se otkaže - očekuje se 409"
posalji POST "/sessions/$ID/cancel" "$NASTAVNIK"

korak "11. Termini izabranog dana"
posalji GET "/offerings/$IZVODJENJE/sessions?date=2026-12-07" "$NASTAVNIK"

korak "12. Zahtev bez prijave - očekuje se 401"
posalji POST "/sessions" "" "$TERMIN"

echo
echo "Kraj. Da pokažeš trajno čuvanje: ugasi aplikaciju (Ctrl+C), pokreni je ponovo,"
echo "pokreni skriptu sa novim tokenima i u koraku 11 vide se i termini iz prethodnog pokretanja."
echo "Podaci su u src/Api/App_Data/st-031-032/termini.json i prisustvo.json."
