#!/usr/bin/env sh
# Zajednicka seed skripta za ceo repozitorijum: vraca sacuvane podatke na pocetak i pokrece Api.
# Svaki tim iznad poslednjeg dela dopisuje brisanje SAMO svojih podataka.
# Api pri pokretanju sam upise pocetne podatke svakog tima.
set -e
root="$(cd "$(dirname "$0")/.." && pwd)"

# --- Tim 2 (ST-007, ST-008): JSON fajlovi u src/Api/App_Data ---
rm -rf "$root/src/Api/App_Data/st-007" "$root/src/Api/App_Data/st-008"

# --- Tim 5 (ST-004, ST-005): SQLite baza App_Data/studium.db i njeni pomocni fajlovi (-journal, -wal, -shm) ---
rm -f "$root"/App_Data/studium.db*

# --- Tim 16 (ST-034 Pregled prisustva): nema sacuvanih podataka za brisanje ---
# Demo podaci se pri svakom pokretanju Api-ja prave iznova u memoriji
# (AttendanceOverviewDemoData.Create u src/Infrastructure/AttendanceOverview).

# --- Kraj (ostaje poslednji): jednom pokrenuti Api ---
cd "$root/src/Api"
dotnet run
