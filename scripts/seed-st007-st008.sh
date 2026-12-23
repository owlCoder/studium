#!/usr/bin/env sh
# ST-007 i ST-008 (tim 2): ponovo puni trajno skladiste pocetnim podacima.
# Brise postojece JSON fajlove; Api ih pri pokretanju sam napravi (migracija sa pocetnim podacima).
set -e
root="$(cd "$(dirname "$0")/.." && pwd)"
rm -rf "$root/src/Api/App_Data/st-007" "$root/src/Api/App_Data/st-008"
cd "$root/src/Api"
dotnet run