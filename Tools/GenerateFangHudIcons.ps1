# Regenera los iconos de línea del HUD a partir de las formas de la maqueta.
$ErrorActionPreference = 'Stop'
Add-Type -AssemblyName System.Drawing
$root = Split-Path $PSScriptRoot -Parent
$directory = Join-Path $root 'Assets/Resources/UI/FangTheme/Icons'
New-Item -ItemType Directory -Force $directory | Out-Null
$template = Get-Content (Join-Path $root 'Assets/Resources/UI/FangTheme/Solid.png.meta') -Raw

function Add-HudLine($path, [single[]]$points) {
    for ($i = 0; $i -lt $points.Length - 2; $i += 2) {
        $path.AddLine($points[$i], $points[$i+1], $points[$i+2], $points[$i+3])
    }
    $path.StartFigure()
}

foreach ($name in @('sword','moon','spark','bag','shield')) {
    $bitmap = [System.Drawing.Bitmap]::new(96,96)
    $graphics = [System.Drawing.Graphics]::FromImage($bitmap)
    $graphics.SmoothingMode = [System.Drawing.Drawing2D.SmoothingMode]::AntiAlias
    $graphics.ScaleTransform(4,4)
    $path = [System.Drawing.Drawing2D.GraphicsPath]::new()
    $pen = [System.Drawing.Pen]::new([System.Drawing.Color]::White, 1.7)
    $pen.StartCap = $pen.EndCap = [System.Drawing.Drawing2D.LineCap]::Round
    $pen.LineJoin = [System.Drawing.Drawing2D.LineJoin]::Round
    switch ($name) {
        sword {
            Add-HudLine $path @(4,20,8,16)
            Add-HudLine $path @(5,12,12,19)
            Add-HudLine $path @(8,13,18,3,21,3,21,6,11,16)
        }
        moon {
            $path.AddBezier(17,3, 7,-1, 0,9, 5,17)
            $path.AddBezier(5,17, 9,24, 19,22, 21,17)
            $path.AddBezier(21,17, 13,19, 10,9, 17,3)
            $path.StartFigure()
            Add-HudLine $path @(19,3,19,9)
            Add-HudLine $path @(16,6,22,6)
        }
        spark { Add-HudLine $path @(12,2,14.5,9.5,22,12,14.5,14.5,12,22,9.5,14.5,2,12,9.5,9.5,12,2) }
        bag {
            Add-HudLine $path @(8,3,16,3,14,8,20,16,20,20,4,20,4,16,10,8,8,3)
            Add-HudLine $path @(9,8,15,8)
        }
        shield {
            $path.AddLines([System.Drawing.PointF[]]@([System.Drawing.PointF]::new(12,2),[System.Drawing.PointF]::new(21,6),[System.Drawing.PointF]::new(21,12)))
            $path.AddBezier(21,12,21,17,16,20,12,22)
            $path.AddBezier(12,22,7,20,3,17,3,12)
            $path.AddLine(3,12,3,6)
            $path.CloseFigure()
            $path.StartFigure()
            Add-HudLine $path @(12,5,12,19)
            Add-HudLine $path @(6,11,12,14,18,11)
        }
    }
    $graphics.DrawPath($pen, $path)
    $file = Join-Path $directory ($name + '.png')
    $bitmap.Save($file, [System.Drawing.Imaging.ImageFormat]::Png)
    $graphics.Dispose(); $path.Dispose(); $pen.Dispose(); $bitmap.Dispose()
    if (!(Test-Path ($file + '.meta'))) {
        $meta = $template -replace 'guid: [0-9a-f]+', ('guid: ' + [guid]::NewGuid().ToString('N'))
        $meta = $meta -replace 'Solid_0', ($name + '_0')
        $meta = $meta -replace 'spriteBorder: \{[^}]+\}', 'spriteBorder: {x: 0, y: 0, z: 0, w: 0}'
        [System.IO.File]::WriteAllText(($file + '.meta'), $meta)
    }
}
