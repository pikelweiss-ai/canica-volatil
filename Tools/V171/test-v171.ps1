# Proves de l'Alpha 1.7.1 amb bots, sense finestres. Ús: test-v171.ps1 -Exe <joc.exe> [-Only duel,mapsroyale,mapsnexus,mapsflag]
param(
    [Parameter(Mandatory)][string]$Exe,
    [string]$Out = (Join-Path $env:TEMP 'canica-v171-tests'),
    [string[]]$Only = @('duel', 'mapsroyale', 'mapsnexus', 'mapsflag')
)
$ErrorActionPreference = 'Stop'
$Exe = (Resolve-Path $Exe).Path
New-Item -ItemType Directory -Force $Out | Out-Null
$probe = [System.Net.Sockets.UdpClient]::new([System.Net.IPEndPoint]::new([System.Net.IPAddress]::Loopback, 0))
try { $port = $probe.Client.LocalEndPoint.Port } finally { $probe.Dispose() }
$common = @('-batchmode', '-nographics', '-canicaLoopback', '-canicaDiscoveryPort', $port, '-canicaNoCentre', '-canicaLang', $(if ($env:CANICA_TEST_LANG) { $env:CANICA_TEST_LANG } else { '0' })) + $(if ($env:CANICA_LOC_LOG) { @('-canicaLocLog', $env:CANICA_LOC_LOG) } else { @() })

function Invoke-Bot([string]$name, [string[]]$botArgs, [int]$seconds) {
    $log = Join-Path $Out "$name.log"
    if (Test-Path $log) { Remove-Item $log }
    $p = Start-Process $Exe -ArgumentList ($common + @('-logFile', "`"$log`"") + $botArgs) -PassThru -WindowStyle Hidden
    if (-not $p.WaitForExit($seconds * 1000)) { $p.Kill(); Write-Host "  [$name] TEMPS ESGOTAT"; return $false }
    Select-String -Path $log -Pattern 'NETBOT' -Encoding UTF8 | ForEach-Object { Write-Host "  [$name] $($_.Line)" }
    $errors = Select-String -Path $log -Pattern '^[\w.]*Exception[:]' | Select-Object -First 3
    if ($errors) { $errors | ForEach-Object { Write-Host "  [$name] EXCEPCIO: $($_.Line)" }; return $false }
    return [bool](Select-String -Path $log -Pattern 'NETBOT PASS' -Quiet)
}

$results = [ordered]@{}
if ($Only -contains 'duel') { Write-Output '== 1 CONTRA 1 =='; $results['duel'] = Invoke-Bot 'duel' @('-canicaBot', 'duel170') 120 }
# Mapes nous: royale 11-13, nexe i bandera 11
foreach ($mode in 'royale', 'nexus', 'flag') {
    if ($Only -notcontains "maps$mode") { continue }
    Write-Output "== MAPES NOUS · $mode =="
    $results["maps$mode"] = Invoke-Bot "maps-$mode" @('-canicaBot', 'maps170', '-botMode', $mode, '-botExpect', '11') 420
}
Write-Output ''
$results.GetEnumerator() | ForEach-Object { Write-Output ("{0,-12} {1}" -f $_.Key, $(if ($_.Value) { 'PASS' } else { 'FAIL' })) }
