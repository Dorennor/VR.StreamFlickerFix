# Draws app.ico, tray-on.ico and tray-off.ico: a monitor with a play sign, coloured = on, grey = off.
Add-Type -AssemblyName System.Drawing
function New-IconFile([string]$Path, [string]$Screen, [string]$Sign) {
    $images = foreach ($size in 16, 20, 24, 32, 40, 48, 64, 256) {
        $bitmap = New-Object System.Drawing.Bitmap $size, $size
        $g = [System.Drawing.Graphics]::FromImage($bitmap)
        $g.SmoothingMode = 'AntiAlias'
        $g.ScaleTransform($size / 32, $size / 32)
        $brush = New-Object System.Drawing.SolidBrush ([System.Drawing.ColorTranslator]::FromHtml($Screen))
        $signBrush = New-Object System.Drawing.SolidBrush ([System.Drawing.ColorTranslator]::FromHtml($Sign))
        $body = New-Object System.Drawing.Drawing2D.GraphicsPath
        $body.AddArc(1, 3, 6, 6, 180, 90); $body.AddArc(25, 3, 6, 6, 270, 90)
        $body.AddArc(25, 18, 6, 6, 0, 90); $body.AddArc(1, 18, 6, 6, 90, 90); $body.CloseFigure()
        $g.FillPath($brush, $body)
        $g.FillRectangle($brush, 13, 24, 6, 3)
        $g.FillRectangle($brush, 8, 27, 16, 3)
        $points = [System.Drawing.PointF[]]@((New-Object System.Drawing.PointF 12, 7.5), (New-Object System.Drawing.PointF 22, 13.5), (New-Object System.Drawing.PointF 12, 19.5))
        $g.FillPolygon($signBrush, $points)
        $g.Dispose()
        $stream = New-Object System.IO.MemoryStream
        $bitmap.Save($stream, [System.Drawing.Imaging.ImageFormat]::Png)
        [pscustomobject]@{ Size = $size; Data = $stream.ToArray() }
    }
    $writer = New-Object System.IO.BinaryWriter ([System.IO.File]::Create($Path))
    $writer.Write([uint16]0); $writer.Write([uint16]1); $writer.Write([uint16]$images.Count)
    $offset = 6 + 16 * $images.Count
    foreach ($image in $images) {
        $writer.Write([byte]($image.Size % 256)); $writer.Write([byte]($image.Size % 256)); $writer.Write([uint16]0)
        $writer.Write([uint16]1); $writer.Write([uint16]32); $writer.Write([uint32]$image.Data.Length); $writer.Write([uint32]$offset)
        $offset += $image.Data.Length
    }
    foreach ($image in $images) { $writer.Write([byte[]]$image.Data) }
    $writer.Close()
}
New-IconFile "$PSScriptRoot\app.ico" '#7C5CFF' '#FFFFFF'
New-IconFile "$PSScriptRoot\tray-on.ico" '#7C5CFF' '#FFFFFF'
New-IconFile "$PSScriptRoot\tray-off.ico" '#8A8A8A' '#3A3A3A'
