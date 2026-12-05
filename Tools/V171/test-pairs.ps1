# Proves de l'Alpha 1.7.1 amb DOS jocs al mateix PC (amfitrió + client). Ús: test-pairs.ps1 -Exe <joc.exe> [-Only turret,shield,freepvp,freeamulets,hit]
param([Parameter(Mandatory)][string]$Exe, [string[]]$Only = @('turret','shield','freepvp','freeamulets','hit'),
      [string]$Out = (Join-Path $env:TEMP 'canica-pairs171'))
$Exe = (Resolve-Path $Exe).Path
New-Item -ItemType Directory -Force $Out | Out-Null
function Run-Pair($name, $hostArgs, $joinArgs) {
  $code = Join-Path $Out "$name.txt"; Remove-Item $code -ErrorAction SilentlyContinue
  $probe = [System.Net.Sockets.UdpClient]::new([System.Net.IPEndPoint]::new([System.Net.IPAddress]::Loopback, 0)); $port = $probe.Client.LocalEndPoint.Port; $probe.Dispose()
  $common = @('-batchmode','-nographics','-canicaLoopback','-canicaDiscoveryPort',$port,'-canicaNoCentre','-canicaLang',$(if ($env:CANICA_TEST_LANG) { $env:CANICA_TEST_LANG } else { '0' })) + $(if ($env:CANICA_LOC_LOG) { @('-canicaLocLog', $env:CANICA_LOC_LOG) } else { @() })
  $hl = Join-Path $Out "$name-h.log"; $jl = Join-Path $Out "$name-j.log"
  $h = Start-Process $Exe -ArgumentList ($common + $hostArgs + @('-botCodeFile',"`"$code`"",'-botName','Amfitrio','-canicaClientId','pc-a','-logFile',"`"$hl`"")) -PassThru -WindowStyle Hidden
  $until = [DateTime]::UtcNow.AddSeconds(60)
  while (-not (Test-Path $code) -and -not $h.HasExited -and [DateTime]::UtcNow -lt $until) { Start-Sleep -Milliseconds 300 }
  $j = Start-Process $Exe -ArgumentList ($common + $joinArgs + @('-botJoin',"`"code-file:$code`"",'-botName','Client','-canicaClientId','pc-b','-logFile',"`"$jl`"")) -PassThru -WindowStyle Hidden
  foreach ($q in $h,$j) { if (-not $q.WaitForExit(240000)) { $q.Kill(); "  TEMPS ESGOTAT" } }
  "== $name"
  Select-String -Path $hl,$jl -Pattern 'NETBOT (OK|FAIL|PASS)|Exception' -Encoding UTF8 | ForEach-Object { "  " + $_.Line -replace 'NETBOT ','' } | Where-Object { $_ -match 'FAIL|PASS|Exception|escut|torreta|PVP|amulet|mina|client|colp' }
}
if ($Only -contains 'turret')      { Run-Pair 'turret' @('-canicaBot','turrethost170') @('-canicaBot','turretjoin170') }
if ($Only -contains 'shield')      { Run-Pair 'shield' @('-canicaBot','shieldhost170') @('-canicaBot','shieldjoin170') }
if ($Only -contains 'freepvp')     { Run-Pair 'freepvp' @('-canicaBot','host','-botMode','free','-botFreePvp171') @('-canicaBot','join','-botFreePvp171') }
if ($Only -contains 'freeamulets') { Run-Pair 'freeamulets' @('-canicaBot','host','-botMode','free','-botFreeAmulets171') @('-canicaBot','join','-botFreeAmulets171') }
if ($Only -contains 'hit')         { Run-Pair 'hit' @('-canicaBot','host','-botMode','dungeon','-botAmuletsHit171') @('-canicaBot','join','-botAmuletsHit171') }
