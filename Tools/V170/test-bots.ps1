# Partides només amb bots, un mapa darrere l'altre. Amb -Shots obri finestra i fa captures.
param([Parameter(Mandatory)][string]$Exe, [string]$Out, [string]$Shots, [string]$Role = "bots170", [string[]]$Cases = @('nexus:1','nexus:2','flag:1','flag:2','royale:1','royale:2'))
New-Item -ItemType Directory -Force $Out | Out-Null
foreach ($case in $Cases) {
    $mode, $map = $case.Split(':')
    $log = Join-Path $Out "bots-$mode$map.log"; if (Test-Path $log) { Remove-Item $log }
    $base = if ($Shots) { @('-screen-fullscreen','0','-screen-width','1280','-screen-height','720','-botShots',"`"$Shots`"") } else { @('-batchmode','-nographics') }
    $all = $base + @("-canicaBot",$Role,'-botMode',$mode,'-botExpect',$map,'-canicaLoopback','-canicaNoCentre','-canicaDiscoveryPort','47911','-canicaLang','0','-botName','Amfitrio','-logFile',"`"$log`"")
    $p = Start-Process $Exe -ArgumentList $all -PassThru -WindowStyle $(if ($Shots) { 'Normal' } else { 'Hidden' })
    if (-not $p.WaitForExit(440000)) { $p.Kill(); "  temps esgotat" }
    "== $mode mapa $map"
    Select-String -Path $log -Pattern 'NETBOT (FAIL|PASS|OK|AVÍS)|PROBLEMA' -Encoding UTF8 | ForEach-Object { "  " + ($_.Line -replace 'NETBOT ', '') }
    Select-String -Path $log -Pattern '^[\w.]*Exception[:]' | Select-Object -First 3 | ForEach-Object { "  EXCEPCIO: $($_.Line)" }
}
