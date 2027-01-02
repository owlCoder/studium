# Demonstracija ST-031 (termini nastave) i ST-032 (evidencija prisustva) kroz HTTP API.
# Celo uputstvo: docs/st-031-032/pokretanje.md
# Pre pokretanja, u prvom prozoru iz korena repozitorijuma:
#   dotnet run --project src/Api --urls http://localhost:49701
# i sačekati "Application started". Tokeni se kopiraju iz tog prozora.
# Pokretanje ove skripte u drugom prozoru, iz korena repozitorijuma:
#   powershell -ExecutionPolicy Bypass -File docs\st-031-032\demo-st-031-032.ps1

$B = "http://localhost:49701"
$Izvodjenje = "33333333-0000-0000-0000-000000000001"   # ERS 2026/27 (demo)
$GrupaV1    = "77777777-0000-0000-0000-000000000001"
$Student1   = "aaaaaaaa-0000-0000-0000-000000000001"   # demo student, član grupe V1

$Nastavnik = (Read-Host "Nalepi 'Demo token sesije nastavnika'").Trim()
$Student   = (Read-Host "Nalepi 'Demo token sesije studenta'").Trim()

function Posalji($Metod, $Putanja, $Token, $Telo) {
  $p = @{ UseBasicParsing = $true; Method = $Metod; Uri = "$B$Putanja"; Headers = @{ Authorization = "Bearer $Token" } }
  if ($Telo) { $p.ContentType = "application/json; charset=utf-8"; $p.Body = [Text.Encoding]::UTF8.GetBytes($Telo) }
  try { $r = Invoke-WebRequest @p; $kod = [int]$r.StatusCode; $sadrzaj = $r.Content }
  catch {
    $o = $_.Exception.Response
    if (-not $o) { Write-Host "Aplikacija ne odgovara. Da li je pokrenuta (dotnet run --project src/Api --urls http://localhost:49701)?" -ForegroundColor Red; exit 1 }
    $kod = [int]$o.StatusCode
    $sadrzaj = (New-Object IO.StreamReader($o.GetResponseStream(), [Text.Encoding]::UTF8)).ReadToEnd()
  }
  $boja = if ($kod -lt 300) { "Green" } else { "Yellow" }
  Write-Host "  $Metod $Putanja  ->  $kod" -ForegroundColor $boja
  if ($sadrzaj) { try { $sadrzaj | ConvertFrom-Json | ConvertTo-Json -Depth 5 | Write-Host } catch { Write-Host $sadrzaj } }
  return $sadrzaj
}

function Korak($Naslov) { Write-Host ""; Read-Host "[Enter] $Naslov" | Out-Null }

$termin = '{"kind":"Vežbe","offeringId":"' + $Izvodjenje + '","groupId":"' + $GrupaV1 + '","startsAt":"2026-12-07T10:00:00","endsAt":"2026-12-07T11:30:00","location":"Učionica 101"}'

Korak "1. Nastavnik unosi termin vežbi (ST-031) - očekuje se 201, stanje Planiran"
$id = (Posalji POST "/sessions" $Nastavnik $termin | ConvertFrom-Json).id

Korak "2. Student pokušava da unese termin - očekuje se 403"
Posalji POST "/sessions" $Student $termin | Out-Null

Korak "3. Neispravan termin (završetak pre početka) - očekuje se 400 sa porukom"
Posalji POST "/sessions" $Nastavnik ($termin -replace '11:30:00', '09:00:00') | Out-Null

Korak "4. Spisak za prisustvo pre nego što je termin održan - očekuje se 409"
Posalji GET "/sessions/$id/attendance" $Nastavnik | Out-Null

Korak "5. Nastavnik označava termin kao održan - očekuje se 200, stanje Odrzan"
Posalji POST "/sessions/$id/held" $Nastavnik | Out-Null

Korak "6. Spisak za prisustvo (ST-032) - svi su Neevidentirano"
Posalji GET "/sessions/$id/attendance" $Nastavnik | Out-Null

Korak "7. Nastavnik upisuje prisustvo studentu - očekuje se 200"
Posalji PUT "/sessions/$id/attendance/$Student1" $Nastavnik '{"state":"Prisutan","note":"Došao na vreme"}' | Out-Null

Korak "8. Student pokušava sam sebi da upiše prisustvo - očekuje se 403"
Posalji PUT "/sessions/$id/attendance/$Student1" $Student '{"state":"Prisutan"}' | Out-Null

Korak "9. Spisak posle unosa - 1 unet, ostali Neevidentirano"
Posalji GET "/sessions/$id/attendance" $Nastavnik | Out-Null

Korak "10. Održan termin ne može da se otkaže - očekuje se 409"
Posalji POST "/sessions/$id/cancel" $Nastavnik | Out-Null

Korak "11. Termini izabranog dana"
Posalji GET "/offerings/$Izvodjenje/sessions?date=2026-12-07" $Nastavnik | Out-Null

Korak "12. Zahtev bez prijave - očekuje se 401"
Posalji POST "/sessions" "" $termin | Out-Null

Write-Host ""
Write-Host "Kraj. Da pokažeš trajno čuvanje: ugasi aplikaciju (Ctrl+C), pokreni je ponovo," -ForegroundColor Cyan
Write-Host "pokreni skriptu sa novim tokenima i u koraku 11 vide se i termini iz prethodnog pokretanja." -ForegroundColor Cyan
Write-Host "Podaci su u src\Api\App_Data\st-031-032\termini.json i prisustvo.json." -ForegroundColor Cyan
