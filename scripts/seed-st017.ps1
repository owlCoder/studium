# ST-017 (tim 6): ponovo puni skladiste obavestenja pocetnim (demo) podacima.
# Brise postojeci JSON fajl; Api ga pri pokretanju sam napravi sa demo obavestenjima.
$root = Split-Path -Parent $PSScriptRoot
$path = Join-Path $root "src/Api/App_Data/st-017"
if (Test-Path $path) {
    Remove-Item -Recurse -Force $path
}
Set-Location (Join-Path $root "src/Api")
dotnet run
