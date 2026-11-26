# Prova de les sales LAN visibles entre aules (directori del centre, V3).
# Amfitrio i jugador NOMES es troben pel directori ntfy (la descoberta UDP LAN esta desactivada amb -canicaNoLan).
# Usa un tema de proves aillat (-canicaCloudTag) i una IP publica falsa (-canicaPublicIp) perque no es mescle amb res real.
# Us:  powershell -ExecutionPolicy Bypass -File Tools\Net\test-centre.ps1 -Exe <CanicaAlphaReview.exe>
param(
    [Parameter(Mandatory = $true)][string]$Exe,
    [string]$Out = (Join-Path $env:TEMP 'canica-centre-test')
)
$ErrorActionPreference = 'Stop'
$Exe = (Resolve-Path $Exe).Path
New-Item -ItemType Directory -Force $Out | Out-Null
$tag = 'centre' + ([guid]::NewGuid().ToString('N').Substring(0, 10))
$fakeIp = '203.0.113.77'
$common = @('-batchmode', '-nographics', '-canicaNoLan', '-botCentre', '-canicaCloudTag', $tag, '-canicaPublicIp', $fakeIp)
$code = Join-Path $Out 'codi-centre.txt'; Remove-Item $code -ErrorAction SilentlyContinue

function Run([string]$name, [string[]]$extra) {
    $log = Join-Path $Out "$name.log"; Remove-Item $log -ErrorAction SilentlyContinue
    Start-Process $Exe -ArgumentList ($common + @('-logFile', "`"$log`"") + $extra) -PassThru -WindowStyle Hidden
}

$results = @()
foreach ($case in @(@{ n = 'llista'; join = 'lan-list' }, @{ n = 'codi'; join = "code-file:$code" })) {
    Remove-Item $code -ErrorAction SilentlyContinue
    $h = Run "centre-$($case.n)-host" @('-canicaBot', 'host', '-botNet', 'lan', '-botMode', 'free', '-botCodeFile', "`"$code`"")
    Start-Sleep 6   # temps de resoldre el tema i publicar
    $j = Run "centre-$($case.n)-join" @('-canicaBot', 'join', '-botJoin', "`"$($case.join)`"")
    foreach ($p in $h, $j) { if (-not $p.WaitForExit(120000)) { $p.Kill() } }
    $ok = ($h.ExitCode -eq 0 -and $j.ExitCode -eq 0)
    $results += [pscustomobject]@{ Cas = "Centre $($case.n)"; Resultat = $(if ($ok) { 'PASSA' } else { 'FALLA' }) }
}
$results | Format-Table -AutoSize | Out-String | Write-Host
Write-Host "Logs: $Out   (tema: canica-volatil-v*-$tag-centre-...)"
if ($results.Resultat -contains 'FALLA') { exit 1 }
