# Canica Volatil 1.6.2 V3 - relay d'un clic (Windows).
# Alca el servidor de sales, el pont WebSocket i un tunel temporal de Cloudflare, i publica l'adreca
# en un tema de ntfy.sh perque el joc la trobe SOL (sense escriure res). Deixa aquesta finestra oberta
# mentre es juga. En tancar-la (Ctrl+C), avisa que el relay s'ha tancat i atura els tres processos.
#
# Requisits (una sola vegada): Node.js LTS i cloudflared.
#   winget install OpenJS.NodeJS.LTS
#   winget install Cloudflare.cloudflared
# Us: doble clic a Iniciar-relay.bat, o  powershell -ExecutionPolicy Bypass -File start-relay.ps1
param(
    [string]$Game = '',
    [string]$Topic = 'canica-volatil-v3-relay',
    [int]$HeartbeatSeconds = 60
)
$ErrorActionPreference = 'Stop'
$here = $PSScriptRoot
$env:Path = [Environment]::GetEnvironmentVariable('Path', 'Machine') + ';' + [Environment]::GetEnvironmentVariable('Path', 'User')

function Say([string]$text, [string]$color = 'Gray') { Write-Host ("[{0}] {1}" -f (Get-Date -Format 'HH:mm:ss'), $text) -ForegroundColor $color }
function Fail([string]$text) { Say $text 'Red'; Read-Host 'Prem Intro per a tancar'; exit 1 }

if (-not $Game) {
    $candidates = @()
    $candidates += Get-ChildItem -Path (Join-Path $here '..') -Filter 'CanicaAlphaReview.exe' -Recurse -Depth 2 -ErrorAction SilentlyContinue
    $candidates += Get-ChildItem -Path $here -Filter 'CanicaAlphaReview.exe' -ErrorAction SilentlyContinue
    if ($candidates.Count -eq 0) { Fail "No trobe CanicaAlphaReview.exe. Descomprimeix el joc de Windows al costat d'esta carpeta o passa -Game <ruta>." }
    $Game = $candidates[0].FullName
}
if (-not (Test-Path $Game)) { Fail "No existeix el joc: $Game" }
if (-not (Get-Command node -ErrorAction SilentlyContinue)) { Fail "Falta Node.js. Instal-la: winget install OpenJS.NodeJS.LTS  (i torna a obrir aquesta finestra)" }
if (-not (Get-Command cloudflared -ErrorAction SilentlyContinue)) { Fail "Falta cloudflared. Instal-la: winget install Cloudflare.cloudflared  (i torna a obrir aquesta finestra)" }
foreach ($port in 7780, 8080) {
    if (Get-NetTCPConnection -State Listen -LocalPort $port -ErrorAction SilentlyContinue) { Fail "El port $port ja esta ocupat (un altre relay obert?). Tanca'l i torna-ho a provar." }
}
if (-not (Test-Path (Join-Path $here 'node_modules'))) { Say 'Instal-lant el pont (npm ci)...'; Push-Location $here; npm ci | Out-Null; Pop-Location }

$procs = @()
function Publish([string]$wss, [bool]$closed) {
    $body = (@{ relay = $wss; closed = $closed } | ConvertTo-Json -Compress)
    try { Invoke-RestMethod -Uri "https://ntfy.sh/$Topic" -Method Post -Body $body -ContentType 'application/json' -TimeoutSec 10 | Out-Null; return $true }
    catch { Say "No s'ha pogut publicar a ntfy.sh: $($_.Exception.Message)" 'Yellow'; return $false }
}

$wss = ''
try {
    Say 'Arrancant el servidor de sales...'
    $server = Start-Process $Game -ArgumentList @('-batchmode', '-nographics', '-canicaLoopback', '-canicaServer', '7780', '-logFile', "`"$here\relay-server.log`"") -PassThru -WindowStyle Hidden
    $procs += $server
    Say 'Arrancant el pont WebSocket...'
    $gateway = Start-Process node -ArgumentList 'gateway.mjs' -WorkingDirectory $here -PassThru -WindowStyle Hidden -RedirectStandardOutput "$here\relay-gateway.out" -RedirectStandardError "$here\relay-gateway.err"
    $procs += $gateway
    Say 'Obrint el tunel public (Cloudflare)...'
    Remove-Item "$here\relay-tunnel.err" -ErrorAction SilentlyContinue
    $tunnel = Start-Process cloudflared -ArgumentList @('tunnel', '--url', 'http://127.0.0.1:8080', '--protocol', 'http2') -PassThru -WindowStyle Hidden -RedirectStandardError "$here\relay-tunnel.err" -RedirectStandardOutput "$here\relay-tunnel.out"
    $procs += $tunnel

    $url = ''
    for ($i = 0; $i -lt 40 -and -not $url; $i++) {
        Start-Sleep 1
        if (Test-Path "$here\relay-tunnel.err") {
            $m = [regex]::Match((Get-Content "$here\relay-tunnel.err" -Raw -ErrorAction SilentlyContinue), 'https://[a-z0-9-]+\.trycloudflare\.com')
            if ($m.Success) { $url = $m.Value }
        }
    }
    if (-not $url) { throw "Cloudflare no ha donat cap adreca (comprova Internet i el tallafoc; cloudflared necessita el port TCP 7844)." }
    $wss = ($url -replace '^https://', 'wss://') + '/canica'

    # La primera connexio just despres de crear l'adreca sol fallar: esperem fins que conteste
    $ready = $false
    for ($i = 0; $i -lt 30 -and -not $ready; $i++) {
        $head = & curl.exe -s -i -m 8 --http1.1 -H 'Connection: Upgrade' -H 'Upgrade: websocket' -H 'Sec-WebSocket-Version: 13' -H 'Sec-WebSocket-Key: dGhlIHNhbXBsZSBub25jZQ==' ($url + '/canica') -o - 2>$null | Select-Object -First 1
        if ($head -match '101') { $ready = $true } else { Start-Sleep 2 }
    }
    if (-not $ready) { throw "L'adreca publica no respon (no dona 101 Switching Protocols)." }

    Say "RELAY EN MARXA: $wss" 'Green'
    Say "Els jocs el troben sols (mode AUTOMATIC o RELAY). Deixa esta finestra oberta; Ctrl+C per a aturar-lo." 'Green'
    $last = [DateTime]::MinValue
    while ($true) {
        foreach ($p in $procs) { if ($p.HasExited) { throw "S'ha aturat un proces del relay (PID $($p.Id)). Mira els fitxers relay-*.log/err/out." } }
        if (([DateTime]::UtcNow - $last).TotalSeconds -ge $HeartbeatSeconds) {
            if (Publish $wss $false) { Say 'Adreca publicada a ntfy.sh.' }
            $last = [DateTime]::UtcNow
        }
        Start-Sleep 5
    }
}
catch { Say $_.Exception.Message 'Red' }
finally {
    if ($wss) { Say "Avisant que el relay es tanca..."; Publish $wss $true | Out-Null }
    foreach ($p in $procs) { if ($p -and -not $p.HasExited) { Stop-Process -Id $p.Id -Force -ErrorAction SilentlyContinue } }
    Say 'Relay aturat.' 'Yellow'
}
