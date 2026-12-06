param([string]$OutputPath)
Add-Type -AssemblyName System.Drawing
$frames=@()
foreach($size in @(16,32,48,64,128,256)) {
    $bitmap=New-Object Drawing.Bitmap $size,$size
    $graphics=[Drawing.Graphics]::FromImage($bitmap)
    $graphics.SmoothingMode='AntiAlias'
    $graphics.Clear([Drawing.Color]::FromArgb(17,20,16))
    $graphics.ScaleTransform($size/64.0,$size/64.0)
    $brush=New-Object Drawing.Drawing2D.LinearGradientBrush (New-Object Drawing.Point 8,8),(New-Object Drawing.Point 56,56),([Drawing.Color]::FromArgb(184,233,134)),([Drawing.Color]::FromArgb(102,217,203))
    $pen=New-Object Drawing.Pen $brush,5
    $pen.StartCap=$pen.EndCap=[Drawing.Drawing2D.LineCap]::Round
    $pen.LineJoin=[Drawing.Drawing2D.LineJoin]::Round
    # Toolbox outline: rounded rectangle
    $path=New-Object Drawing.Drawing2D.GraphicsPath
    $r=10.0
    $path.AddArc(7,7,$r*2,$r*2,180,90)
    $path.AddArc(57-2*$r,7,$r*2,$r*2,270,90)
    $path.AddArc(57-2*$r,57-2*$r,$r*2,$r*2,0,90)
    $path.AddArc(7,57-2*$r,$r*2,$r*2,90,90)
    $path.CloseFigure()
    $graphics.DrawPath($pen,$path)
    # Stick circles inside the toolbox
    $fillbrush=New-Object Drawing.SolidBrush ([Drawing.Color]::FromArgb(184,233,134))
    $graphics.FillEllipse($fillbrush,20,22,10,10)
    $graphics.FillEllipse($fillbrush,34,32,10,10)
    # Connecting line
    $linePen=New-Object Drawing.Pen $brush,3
    $linePen.StartCap=$linePen.EndCap=[Drawing.Drawing2D.LineCap]::Round
    $graphics.DrawLine($linePen,25,27,39,37)
    $stream=New-Object IO.MemoryStream
    $bitmap.Save($stream,[Drawing.Imaging.ImageFormat]::Png)
    $frames+=,@{Size=$size;Bytes=$stream.ToArray()}
    $stream.Dispose();$path.Dispose();$pen.Dispose();$linePen.Dispose();$fillbrush.Dispose();$brush.Dispose();$graphics.Dispose();$bitmap.Dispose()
}
$file=[IO.File]::Create($OutputPath)
$writer=New-Object IO.BinaryWriter $file
try {
    $writer.Write([uint16]0);$writer.Write([uint16]1);$writer.Write([uint16]$frames.Count)
    $offset=6+16*$frames.Count
    foreach($frame in $frames) {
        $dimension=if($frame.Size -eq 256){0}else{$frame.Size}
        $writer.Write([byte]$dimension);$writer.Write([byte]$dimension);$writer.Write([byte]0);$writer.Write([byte]0)
        $writer.Write([uint16]1);$writer.Write([uint16]32)
        $writer.Write([uint32]$frame.Bytes.Length);$writer.Write([uint32]$offset)
        $offset+=$frame.Bytes.Length
    }
    foreach($frame in $frames) { $writer.Write($frame.Bytes) }
} finally { $writer.Dispose();$file.Dispose() }
Write-Output ("icon written: "+$OutputPath)
