# ST-007 i ST-008 (tim 2): ponovo puni trajno skladiste pocetnim podacima.
# Brise postojece JSON fajlove; Api ih pri pokretanju sam napravi (migracija sa pocetnim podacima).
$root = Split-Path -Parent $PSScriptRoot
foreach ($folder in "st-007", "st-008") {
    $path = Join-Path $root "src/Api/App_Data/$folder"
    if (Test-Path $path) {
        Remove-Item -Recurse -Force $path
    }
}
Set-Location (Join-Path $root "src/Api")
dotnet run