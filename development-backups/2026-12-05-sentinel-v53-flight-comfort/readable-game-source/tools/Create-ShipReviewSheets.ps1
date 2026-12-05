$ErrorActionPreference='Stop'
Add-Type -AssemblyName System.Drawing
$projectRoot=Split-Path -Parent $PSScriptRoot
$priority=@('TCD_Sentinel','TCD_Excavator','AF_Spectre','AF_Horizon','VI_Reaper','VI_Obliterator','OSC_Harvester','OSC_Wayfarer')
function Write-Sheet($ids,$path,$columns,$heading){
    $rows=[int][Math]::Ceiling($ids.Count/$columns);$tileWidth=420;$tileHeight=340
    $bitmap=[Drawing.Bitmap]::new($columns*$tileWidth,70+$rows*$tileHeight)
    $graphics=[Drawing.Graphics]::FromImage($bitmap);$graphics.Clear([Drawing.Color]::FromArgb(16,22,29))
    $font=[Drawing.Font]::new('Segoe UI',12);$headingFont=[Drawing.Font]::new('Segoe UI',18)
    $brush=[Drawing.SolidBrush]::new([Drawing.Color]::FromArgb(201,211,214))
    $graphics.DrawString($heading,$headingFont,$brush,18,12)
    for($i=0;$i -lt $ids.Count;$i++){
        $id=$ids[$i];$x=($i%$columns)*$tileWidth;$y=70+[int][Math]::Floor($i/$columns)*$tileHeight
        $imagePath=Join-Path $projectRoot "assets/previews/$id/perspective.png"
        $image=[Drawing.Image]::FromFile($imagePath)
        $graphics.DrawImage($image,[Drawing.Rectangle]::new($x,$y,$tileWidth,302));$image.Dispose()
        $graphics.DrawString($id.Replace('_',' '),$font,$brush,$x+12,$y+305)
    }
    [IO.Directory]::CreateDirectory([IO.Path]::GetDirectoryName($path)) | Out-Null
    $bitmap.Save($path,[Drawing.Imaging.ImageFormat]::Png)
    $graphics.Dispose();$bitmap.Dispose();$font.Dispose();$headingFont.Dispose();$brush.Dispose()
}
Write-Sheet $priority (Join-Path $projectRoot 'assets/previews/priority-review.png') 4 'FRACTURED DOMINION / Sentinel revision + first-pass fleet drafts / artistic review pending'
$catalog=Get-Content (Join-Path $projectRoot 'assets/ships/fleet_specifications.json') -Raw | ConvertFrom-Json
foreach($faction in @('TCD','AF','VI','OSC')){
    $ids=@($catalog.ships | Where-Object faction -eq $faction | ForEach-Object id)
    if(@($ids | Where-Object {!(Test-Path (Join-Path $projectRoot "assets/previews/$_/perspective.png"))}).Count -eq 0){
        Write-Sheet $ids (Join-Path $projectRoot "assets/concepts/$faction/fleet-review.png") 3 "$faction / faction silhouette and palette review / candidates and drafts"
    }
}
foreach($id in $priority){
    $silhouette=Join-Path $projectRoot "assets/previews/$id/silhouette.png"
    if(!(Test-Path -LiteralPath $silhouette)){continue}
    $spec=$catalog.ships | Where-Object id -eq $id
    $bitmap=[Drawing.Bitmap]::new(1260,774);$graphics=[Drawing.Graphics]::FromImage($bitmap)
    $graphics.Clear([Drawing.Color]::FromArgb(16,22,29));$font=[Drawing.Font]::new('Segoe UI',13)
    $brush=[Drawing.SolidBrush]::new([Drawing.Color]::FromArgb(201,211,214))
    $graphics.DrawString("$($id.Replace('_',' ')) / $($spec.role) / $($spec.length_m) m / draft: creative approval pending",$font,$brush,16,15)
    $views=@('front','rear','side','top','perspective','silhouette')
    for($i=0;$i -lt $views.Count;$i++){
        $x=($i%3)*420;$y=55+[int][Math]::Floor($i/3)*340
        if($views[$i] -eq 'silhouette'){$graphics.FillRectangle([Drawing.Brushes]::LightGray,$x,$y,420,302)}
        $img=[Drawing.Image]::FromFile((Join-Path $projectRoot "assets/previews/$id/$($views[$i]).png"))
        $graphics.DrawImage($img,[Drawing.Rectangle]::new($x,$y,420,302));$img.Dispose()
        $graphics.DrawString($views[$i],$font,$brush,$x+12,$y+306)
    }
    $palette=$catalog.factions.($spec.faction)
    for($i=0;$i -lt $palette.Count;$i++){
        $swatch=[Drawing.SolidBrush]::new([Drawing.ColorTranslator]::FromHtml('#'+$palette[$i]));$graphics.FillRectangle($swatch,16+$i*244,742,225,20);$swatch.Dispose()
    }
    $out=Join-Path $projectRoot "assets/concepts/$($spec.faction)/${id}_review.png"
    [IO.Directory]::CreateDirectory([IO.Path]::GetDirectoryName($out)) | Out-Null
    $bitmap.Save($out,[Drawing.Imaging.ImageFormat]::Png)
    $graphics.Dispose();$bitmap.Dispose();$font.Dispose();$brush.Dispose()
}
