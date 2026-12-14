param([Parameter(Mandatory=$true)][string]$OutputFile)
$ErrorActionPreference='Stop'
Add-Type -AssemblyName System.Drawing
$canvas=[System.Drawing.Bitmap]::new(128,128)
$g=[System.Drawing.Graphics]::FromImage($canvas)
$stream=[IO.MemoryStream]::new()
$bg=[System.Drawing.SolidBrush]::new([System.Drawing.Color]::FromArgb(15,32,46))
$logo=[System.Drawing.SolidBrush]::new([System.Drawing.Color]::FromArgb(102,229,194))
$facet=[System.Drawing.SolidBrush]::new([System.Drawing.Color]::FromArgb(192,255,234))
try {
    $g.SmoothingMode=[Drawing.Drawing2D.SmoothingMode]::AntiAlias
    $g.FillRectangle($bg,24,2,80,124)
    $g.FillRectangle($bg,2,24,124,80)
    foreach ($x in @(2,78)){foreach($y in @(2,78)){$g.FillEllipse($bg,$x,$y,48,48)}}
    function ConvertTo-IconPointList([int[]]$xy){
        for($i=0;$i -lt $xy.Count;$i+=2){[Drawing.Point]::new($xy[$i],$xy[$i+1])}
    }
    $g.FillPolygon($logo,[Drawing.Point[]](ConvertTo-IconPointList @(19,103,19,25,40,25,88,77,88,25,109,25,109,103,88,103,40,51,40,103)))
    $g.FillPolygon($facet,[Drawing.Point[]](ConvertTo-IconPointList @(19,25,40,25,88,77,88,103)))
    $canvas.Save($stream,[Drawing.Imaging.ImageFormat]::Png)
    $writer=[IO.BinaryWriter]::new([IO.File]::Create($OutputFile))
    try{
        $writer.Write([byte[]]@(0,0,1,0,1,0,128,128,0,0,1,0,32,0))
        $writer.Write([int]$stream.Length)
        $writer.Write([int]22)
        $writer.Write($stream.ToArray())
    }finally{$writer.Dispose()}
}finally{$g.Dispose();$canvas.Dispose();$stream.Dispose();$bg.Dispose();$logo.Dispose();$facet.Dispose()}
