# Proves de l'Alpha 1.7 amb bots, sense finestres. Us: test-v170.ps1 -Exe <joc.exe> [-Only solo,royale,nexus,flag,late]
param(
    [Parameter(Mandatory)][string]$Exe,
    [string]$Out = (Join-Path $env:TEMP 'canica-v170-tests'),
    [string]$Shots,
    [switch]$Direct,
    [string[]]$Only = @('solo','royale','nexus','flag','late')
)
$ErrorActionPreference = 'Stop'
$Exe = (Resolve-Path $Exe).Path
New-Item -ItemType Directory -Force $Out | Out-Null
$probe = [System.Net.Sockets.UdpClient]::new([System.Net.IPEndPoint]::new([System.Net.IPAddress]::Loopback, 0))
try { $port = $probe.Client.LocalEndPoint.Port } finally { $probe.Dispose() }
$common = @('-batchmode','-nographics','-canicaLoopback','-canicaDiscoveryPort', $port, '-canicaNoCentre', '-canicaLang', $(if ($env:CANICA_TEST_LANG) { $env:CANICA_TEST_LANG } else { '0' })) + $(if ($env:CANICA_LOC_LOG) { @('-canicaLocLog', $env:CANICA_LOC_LOG) } else { @() })

function Start-Bot([string]$name, [string[]]$botArgs) {
    $log = Join-Path $Out "$name.log"
    if (Test-Path $log) { Remove-Item $log }
    $extra = @(); if ($Shots) { $extra = @("-botShots", "`"$Shots$name`"") }
    $all = $common + $extra + @('-logFile', "`"$log`"") + $botArgs
    [pscustomobject]@{ Name = $name; Log = $log; Proc = (Start-Process $Exe -ArgumentList $all -PassThru -WindowStyle $(if ($Shots) { "Normal" } else { "Hidden" })) }
}
function Wait-Bots($bots, [int]$seconds) {
    $ok = $true
    foreach ($b in $bots) {
        if (-not $b.Proc.WaitForExit($seconds * 1000)) { $b.Proc.Kill(); Write-Output "  [$($b.Name)] TEMPS ESGOTAT"; $ok = $false }
        Select-String -Path $b.Log -Pattern 'NETBOT' -Encoding UTF8 | ForEach-Object { Write-Output "  [$($b.Name)] $($_.Line)" }
        if (-not (Select-String -Path $b.Log -Pattern 'NETBOT PASS' -Quiet)) { $ok = $false }
        $errors = Select-String -Path $b.Log -Pattern '^[\w.]*Exception[:]' | Select-Object -First 3
        if ($errors) { $ok = $false; $errors | ForEach-Object { Write-Output "  [$($b.Name)] EXCEPCIO: $($_.Line)" } }
    }
    $script:last = $ok
}
if ($Shots) { $common = @("-screen-fullscreen","0","-screen-width","1280","-screen-height","720","-canicaLoopback","-canicaDiscoveryPort",$port,"-canicaNoCentre","-canicaLang","0") }
if ($Direct) { $common += "-botDirect170" }
$results = [ordered]@{}
if ($Only -contains 'solo') {
    Write-Output '== SOLO: menu, idiomes, torreta, escut, fantasma, boti =='
    Wait-Bots @(Start-Bot 'solo' @('-canicaBot','solo170')) 200
    $results['solo'] = $script:last
}
foreach ($mode in 'royale','nexus','flag') {
    if ($Only -notcontains $mode) { continue }
    Write-Output "== PVP $mode =="
    $code = Join-Path $Out "codi-$mode.txt"; if (Test-Path $code) { Remove-Item $code }
    $h = Start-Bot "$mode-host" @('-canicaBot','pvphost170','-botMode',$mode,'-botCodeFile',"`"$code`"",'-botName','Amfitrio','-canicaClientId','pc-a')
    $until = [DateTime]::UtcNow.AddSeconds(60)
    while (-not (Test-Path $code) -and -not $h.Proc.HasExited -and [DateTime]::UtcNow -lt $until) { Start-Sleep -Milliseconds 300 }
    $j = Start-Bot "$mode-join" @('-canicaBot','pvpjoin170','-botJoin',"`"code-file:$code`"",'-botName','Rival','-canicaClientId','pc-b')
    Wait-Bots @($h, $j) 200
    $results[$mode] = $script:last
}
if ($Only -contains 'late') {
    Write-Output '== ENTRAR AMB LA PARTIDA COMENCADA =='
    $code = Join-Path $Out 'codi-late.txt'; Remove-Item $code, "$code.go" -ErrorAction SilentlyContinue
    $h = Start-Bot 'late-host' @('-canicaBot','latehost170','-botCodeFile',"`"$code`"",'-botName','Amfitrio','-canicaClientId','pc-a')
    $until = [DateTime]::UtcNow.AddSeconds(90)
    while (-not (Test-Path "$code.go") -and -not $h.Proc.HasExited -and [DateTime]::UtcNow -lt $until) { Start-Sleep -Milliseconds 300 }
    $j = Start-Bot 'late-join' @('-canicaBot','latejoin170','-botJoin',"`"code-file:$code`"",'-botName','Tarda','-canicaClientId','pc-b')
    Wait-Bots @($h, $j) 230
    $results['late'] = $script:last
}
Write-Output ''
$results.GetEnumerator() | ForEach-Object { Write-Output ("{0,-8} {1}" -f $_.Key, $(if ($_.Value) { 'PASS' } else { 'FAIL' })) }
