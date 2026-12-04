# Compila el projecte amb Unity en mode batch i diu si hi ha errors de C#. Ús: compile.ps1 [-Log ruta]
param([string]$Log = (Join-Path $PSScriptRoot '..\..\Builds\V171-logs\compile.log'))
$ErrorActionPreference = 'Stop'
$project = (Resolve-Path (Join-Path $PSScriptRoot '..\..')).Path
$unity = 'C:\Program Files\Unity\Hub\Editor\6000.0.53f1\Editor\Unity.exe'
New-Item -ItemType Directory -Force (Split-Path $Log) | Out-Null
$Log = [IO.Path]::GetFullPath($Log)
if (Test-Path $Log) { Remove-Item $Log }
$p = Start-Process -FilePath $unity -ArgumentList @('-batchmode', '-nographics', '-quit', '-projectPath', "`"$project`"", '-logFile', "`"$Log`"") -PassThru -WindowStyle Hidden
$p.WaitForExit()
$errors = Select-String -Path $Log -Pattern 'error CS\d+' -Encoding UTF8 | Select-Object -ExpandProperty Line -Unique
if ($errors) { Write-Output "ERRORS ($($errors.Count))"; $errors | Select-Object -First 40 }
else { Write-Output "COMPILE OK (exit $($p.ExitCode))" }
