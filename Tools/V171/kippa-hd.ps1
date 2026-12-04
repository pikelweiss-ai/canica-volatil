# Kippà d'alta resolució (32 px d'ample per canica) a partir de la foto de Ferran: cuir blau, 8 panells cosits,
# vora de plata i estel de David de plata. Escriu les files d'art i una vista prèvia a Tools\V171\out\kippa-hd.png.
Add-Type -AssemblyName System.Drawing
$W = 32; $H = 16
$g = New-Object 'char[][]' $H
for ($y = 0; $y -lt $H; $y++) { $g[$y] = New-Object 'char[]' $W; for ($x = 0; $x -lt $W; $x++) { $g[$y][$x] = '.' } }

# Silueta de la cúpula: columna esquerra i dreta de cada fila (files 1-11) i de la vora (12-14)
$left  = @{ 1 = 11; 2 = 8; 3 = 6; 4 = 5; 5 = 4; 6 = 3; 7 = 3; 8 = 2; 9 = 2; 10 = 2; 11 = 2; 12 = 2; 13 = 3; 14 = 5 }
$right = @{ 1 = 20; 2 = 23; 3 = 25; 4 = 26; 5 = 27; 6 = 28; 7 = 28; 8 = 29; 9 = 29; 10 = 29; 11 = 29; 12 = 29; 13 = 28; 14 = 26 }

# Cuir blau: la llum ve de dalt a l'esquerra
foreach ($y in 1..11) {
    $a = $left[$y]; $b = $right[$y]
    for ($x = $a; $x -le $b; $x++) {
        $t = ($x - $a) / [double]($b - $a)
        $ch = if ($t -lt .13) { 'M' } elseif ($t -lt .42) { 'N' } elseif ($t -lt .8) { 'a' } else { 'n' }
        if ($y -le 2 -and $t -lt .5) { $ch = 'M' }
        $g[$y][$x] = $ch
    }
}

# Costures (8 panells): línies discontínues de dalt a la vora, corbades cap a fora
function Seam($x0, $x1) {
    for ($y = 1; $y -le 11; $y++) {
        $t = ($y - 1) / 10.0
        $x = [int][math]::Round($x0 + ($x1 - $x0) * [math]::Pow($t, 1.15))
        if ($g[$y][$x] -ne '.' -and (($y % 2) -eq 0)) { $g[$y][$x] = 'n' }
    }
}
Seam 13 6; Seam 17 25; Seam 14 11; Seam 18 21

# Vora de plata (ve de la foto): fila de llum, fila de costura i base blava fosca
foreach ($x in $left[12]..$right[12]) { $g[12][$x] = 'w' }
foreach ($x in $left[13]..$right[13]) { $g[13][$x] = if (($x % 2) -eq 0) { 's' } else { 'S' } }
foreach ($x in $left[14]..$right[14]) { $g[14][$x] = 'n' }

# Estel de David de plata, 9 x 8, al centre del davant (columnes 11-19, files 3-10)
$star = @(
    "....w....",
    "...w.s...",
    "wwwwwwsss",
    ".ww...sS.",
    ".ww...sS.",
    "wsssssSSS",
    "...s.S...",
    "....S...."
)
for ($r = 0; $r -lt $star.Count; $r++) { for ($c = 0; $c -lt 9; $c++) {
    $ch = $star[$r][$c]; if ($ch -ne '.') { $g[3 + $r][11 + $c] = $ch }
} }

# Contorn fosc
$out = New-Object 'char[][]' $H
for ($y = 0; $y -lt $H; $y++) { $out[$y] = $g[$y].Clone() }
for ($y = 0; $y -lt $H; $y++) { for ($x = 0; $x -lt $W; $x++) {
    if ($g[$y][$x] -ne '.') { continue }
    foreach ($d in @(@(1, 0), @(-1, 0), @(0, 1), @(0, -1))) {
        $nx = $x + $d[0]; $ny = $y + $d[1]
        if ($nx -ge 0 -and $nx -lt $W -and $ny -ge 0 -and $ny -lt $H -and $g[$ny][$nx] -ne '.') { $out[$y][$x] = 'z'; break }
    }
} }

$rows = for ($y = 0; $y -lt $H; $y++) { -join $out[$y] }
$rows | ForEach-Object { '            "' + $_ + '",' }

$pal = New-Object 'System.Collections.Generic.Dictionary[string,string]' ([StringComparer]::Ordinal)
foreach ($e in @(@('z','#0a1030'),@('n','#14246e'),@('N','#1f56c9'),@('M','#4a8af0'),@('a','#2a5cb8'),@('w','#f2f4f8'),@('s','#d0d4de'),@('S','#9ba1b4'))) { $pal[$e[0]] = $e[1] }
$scale = 14
$bmp = New-Object System.Drawing.Bitmap ($W * $scale), ($H * $scale)
$gfx = [System.Drawing.Graphics]::FromImage($bmp); $gfx.Clear([System.Drawing.Color]::FromArgb(70, 140, 70))
for ($y = 0; $y -lt $H; $y++) { for ($x = 0; $x -lt $W; $x++) {
    $c = [string]$out[$y][$x]; if ($c -eq '.') { continue }
    $brush = New-Object System.Drawing.SolidBrush ([System.Drawing.ColorTranslator]::FromHtml($pal[$c]))
    $gfx.FillRectangle($brush, $x * $scale, $y * $scale, $scale, $scale)
} }
$dir = Join-Path $PSScriptRoot 'out'; New-Item -ItemType Directory -Force $dir | Out-Null
$bmp.Save((Join-Path $dir 'kippa-hd.png')); $gfx.Dispose(); $bmp.Dispose()
