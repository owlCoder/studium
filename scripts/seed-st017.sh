#!/usr/bin/env sh
# ST-017 (tim 6): ponovo puni skladiste obavestenja pocetnim (demo) podacima.
# Brise postojeci JSON fajl; Api ga pri pokretanju sam napravi sa demo obavestenjima.
set -e
root="$(cd "$(dirname "$0")/.." && pwd)"
rm -rf "$root/src/Api/App_Data/st-017"
cd "$root/src/Api"
dotnet run
