# Zajednicka seed skripta za ceo repozitorijum: vraca sacuvane podatke na pocetak i pokrece Api.
# Svaki tim iznad poslednjeg dela dopisuje brisanje SAMO svojih podataka.
# Api pri pokretanju sam upise pocetne podatke svakog tima.
$root = Split-Path -Parent $PSScriptRoot

# --- Tim 2 (ST-007, ST-008): JSON fajlovi u src/Api/App_Data ---
foreach ($folder in "st-007", "st-008") {
    $path = Join-Path $root "src/Api/App_Data/$folder"
    if (Test-Path $path) {
        Remove-Item -Recurse -Force $path
    }
}

# --- Tim 5 (ST-004, ST-005): SQLite baza App_Data/studium.db i njeni pomocni fajlovi (-journal, -wal, -shm) ---
$tim5 = Join-Path $root "App_Data"
if (Test-Path $tim5) {
    Get-ChildItem -Path $tim5 -Filter "studium.db*" | Remove-Item -Force
}

# --- Tim 16 (ST-034 Pregled prisustva): nema sacuvanih podataka za brisanje ---
# Demo podaci se pri svakom pokretanju Api-ja prave iznova u memoriji
# (AttendanceOverviewDemoData.Create u src/Infrastructure/AttendanceOverview).

# --- Kraj (ostaje poslednji): jednom pokrenuti Api ---
Set-Location (Join-Path $root "src/Api")
dotnet run
