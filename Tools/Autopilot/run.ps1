# Lance un scénario du pilote d'essais dans Unity déjà ouvert sur le projet, attend la fin et affiche le journal.
#   powershell -File Tools\Autopilot\run.ps1 -Scenario Tools\Autopilot\essai_rapide.txt -Out C:\chemin\sortie [-Device 2] [-Copy]
# -Copy recopie d'abord le dépôt dans le projet Unity (les deux robocopy de docs/REPRISE_SESSION.md).
param(
    [Parameter(Mandatory = $true)][string]$Scenario,
    [Parameter(Mandatory = $true)][string]$Out,
    [int]$Device = 2,
    [int]$TimeoutSeconds = 900,
    [switch]$Copy,
    [string]$ProfileBackup = "",
    [string]$Project = "$env:USERPROFILE\Downloads\Bascule_V20.5\Bascule"
)
$repo = Split-Path -Parent (Split-Path -Parent $PSScriptRoot)
if ($Copy) {
    robocopy "$repo\Assets" "$Project\Assets" /E /NFL /NDL /NJH /NJS /NP | Out-Null
    robocopy "$repo\Assets\Bascule\Resources" "$Project\Assets\Bascule\Resources" /MIR /XF *.meta /NFL /NDL /NJH /NJS /NP | Out-Null
}
if ($ProfileBackup) {
    # Remet le profil de test sauvegardé (mêmes pièces, mêmes lots à récupérer à chaque passage). Unity ne doit pas
    # être en train de jouer : le jeu écrase sinon le profil à sa prochaine sauvegarde.
    $save = "$env:USERPROFILE\AppData\LocalLow\Orphex\Bascule"
    foreach ($n in "profile.json", "profile.json.bak") { Copy-Item (Join-Path $ProfileBackup $n) (Join-Path $save $n) -Force }
    foreach ($n in "run.json", "run.json.bak") { if (-not (Test-Path (Join-Path $ProfileBackup $n))) { Remove-Item (Join-Path $save $n) -ErrorAction SilentlyContinue } else { Copy-Item (Join-Path $ProfileBackup $n) (Join-Path $save $n) -Force } }
}
$scenarioPath = (Resolve-Path $Scenario).Path
if (Test-Path $Out) { Remove-Item -Recurse -Force $Out }
New-Item -ItemType Directory -Force $Out | Out-Null
$reqDir = Join-Path $Project "Temp\Autopilot"
New-Item -ItemType Directory -Force $reqDir | Out-Null
Set-Content -Path (Join-Path $reqDir "request.txt") -Value @($scenarioPath, $Out, "$Device") -Encoding utf8
$done = Join-Path $Out "done.txt"
$t0 = Get-Date
while (-not (Test-Path $done)) {
    if (((Get-Date) - $t0).TotalSeconds -gt $TimeoutSeconds) { Write-Output "DÉLAI DÉPASSÉ"; break }
    Start-Sleep -Seconds 2
}
$journal = Join-Path $Out "journal.txt"
if (Test-Path $journal) { Get-Content $journal -Encoding utf8 }
