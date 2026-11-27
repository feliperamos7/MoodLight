<#
.SYNOPSIS
  Generates src\MoodLight.App\Assets\MoodLight.ico (multi-size app icon) using WPF vector drawing.
.EXAMPLE
  .\tools\make-icon.ps1
#>
$ErrorActionPreference = 'Stop'
Add-Type -AssemblyName PresentationCore, WindowsBase

$root = Split-Path $PSScriptRoot -Parent
$outDir = Join-Path $root 'src\MoodLight.App\Assets'
$outFile = Join-Path $outDir 'MoodLight.ico'
New-Item -ItemType Directory -Force $outDir | Out-Null

function New-Color([string]$hex, [byte]$alpha = 255) {
    $c = [System.Windows.Media.ColorConverter]::ConvertFromString($hex)
    return [System.Windows.Media.Color]::FromArgb($alpha, $c.R, $c.G, $c.B)
}

# Same palette as src\MoodLight.App\Resources\Palette.cs
$lamps = @(
    @{ Base = '#EF4444'; Light = '#FCA5A5' },  # red
    @{ Base = '#EAB308'; Light = '#FDE68A' },  # yellow
    @{ Base = '#22C55E'; Light = '#86EFAC' }   # green
)

function Render-Frame([int]$size) {
    $s = [double]$size
    $detailed = $size -ge 48
    $visual = New-Object System.Windows.Media.DrawingVisual
    $dc = $visual.RenderOpen()

    # Body: tall rounded rectangle, centered.
    $bodyW = [Math]::Round($s * 0.60)
    $bodyH = $s - [Math]::Max(1, [Math]::Round($s * 0.04)) * 2
    $rect = New-Object System.Windows.Rect((($s - $bodyW) / 2), (($s - $bodyH) / 2), $bodyW, $bodyH)
    $radius = $bodyW * 0.32

    if ($detailed) {
        $bodyBrush = New-Object System.Windows.Media.LinearGradientBrush((New-Color '#3F3F46'), (New-Color '#18181B'), 90.0)
    } else {
        $bodyBrush = New-Object System.Windows.Media.SolidColorBrush((New-Color '#1F1F23'))
    }
    $penWidth = [Math]::Max(1.0, $s / 40)
    $pen = New-Object System.Windows.Media.Pen((New-Object System.Windows.Media.SolidColorBrush((New-Color '#71717A'))), $penWidth)
    $inner = $rect
    $inner.Inflate(-$penWidth / 2, -$penWidth / 2)
    $dc.DrawRoundedRectangle($bodyBrush, $pen, $inner, $radius, $radius)

    # Lamps
    $lampR = $bodyW * ($(if ($detailed) { 0.235 } else { 0.22 }))
    $cx = $s / 2
    $step = ($rect.Height - $lampR * 2) / 2 * $(if ($detailed) { 0.86 } else { 0.95 })
    $top = $rect.Top + $rect.Height / 2 - $step

    for ($i = 0; $i -lt 3; $i++) {
        $center = New-Object System.Windows.Point($cx, ($top + $i * $step))
        $base = New-Color $lamps[$i].Base
        if ($detailed) {
            # Soft glow behind the lamp
            $glow = New-Object System.Windows.Media.RadialGradientBrush
            $glow.GradientStops.Add((New-Object System.Windows.Media.GradientStop((New-Color $lamps[$i].Base 110), 0.0)))
            $glow.GradientStops.Add((New-Object System.Windows.Media.GradientStop((New-Color $lamps[$i].Base 0), 1.0)))
            $dc.DrawEllipse($glow, $null, $center, $lampR * 1.45, $lampR * 1.45)

            # Lamp with a lighter highlight toward the top-left
            $fill = New-Object System.Windows.Media.RadialGradientBrush
            $fill.GradientOrigin = New-Object System.Windows.Point(0.35, 0.3)
            $fill.Center = New-Object System.Windows.Point(0.4, 0.38)
            $fill.RadiusX = 0.75; $fill.RadiusY = 0.75
            $fill.GradientStops.Add((New-Object System.Windows.Media.GradientStop((New-Color $lamps[$i].Light), 0.0)))
            $fill.GradientStops.Add((New-Object System.Windows.Media.GradientStop($base, 0.6)))
            $dc.DrawEllipse($fill, $null, $center, $lampR, $lampR)
        } else {
            $dc.DrawEllipse((New-Object System.Windows.Media.SolidColorBrush($base)), $null, $center, $lampR, $lampR)
        }
    }
    $dc.Close()

    $bmp = New-Object System.Windows.Media.Imaging.RenderTargetBitmap($size, $size, 96, 96, [System.Windows.Media.PixelFormats]::Pbgra32)
    $bmp.Render($visual)
    $encoder = New-Object System.Windows.Media.Imaging.PngBitmapEncoder
    $encoder.Frames.Add([System.Windows.Media.Imaging.BitmapFrame]::Create($bmp))
    $ms = New-Object System.IO.MemoryStream
    $encoder.Save($ms)
    return , $ms.ToArray()
}

# ICO container with PNG-compressed frames (supported since Windows Vista).
$sizes = 16, 20, 24, 32, 40, 48, 64, 128, 256
$frames = foreach ($sz in $sizes) { , (Render-Frame $sz) }

$out = New-Object System.IO.MemoryStream
$w = New-Object System.IO.BinaryWriter($out)
$w.Write([UInt16]0); $w.Write([UInt16]1); $w.Write([UInt16]$sizes.Count)
$offset = 6 + 16 * $sizes.Count
for ($i = 0; $i -lt $sizes.Count; $i++) {
    $dim = if ($sizes[$i] -ge 256) { 0 } else { $sizes[$i] }
    $w.Write([byte]$dim); $w.Write([byte]$dim); $w.Write([byte]0); $w.Write([byte]0)
    $w.Write([UInt16]1); $w.Write([UInt16]32)
    $w.Write([UInt32]$frames[$i].Length); $w.Write([UInt32]$offset)
    $offset += $frames[$i].Length
}
foreach ($f in $frames) { $w.Write($f) }
$w.Flush()
[System.IO.File]::WriteAllBytes($outFile, $out.ToArray())

# Also save the 256 px frame as PNG for the README / release page.
[System.IO.File]::WriteAllBytes((Join-Path $root 'docs\icon.png'), $frames[-1])
Write-Host "OK: $outFile ($([Math]::Round($out.Length / 1KB, 1)) KB)"
