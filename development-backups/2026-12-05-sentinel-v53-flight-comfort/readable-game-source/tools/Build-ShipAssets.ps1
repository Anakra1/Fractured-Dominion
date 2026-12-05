param([ValidateSet('TCD_Sentinel','priority','all')][string]$Ships='TCD_Sentinel',[string]$Blender='G:\Blender\blender.exe')
$ErrorActionPreference='Stop'
$projectRoot=Split-Path -Parent $PSScriptRoot
Set-Location -LiteralPath $projectRoot
if(!(Test-Path -LiteralPath $Blender)){throw "Blender not found: $Blender"}
$env:TEMP=Join-Path $projectRoot '.cache/temp';$env:TMP=$env:TEMP
New-Item -ItemType Directory -Force -Path $env:TEMP | Out-Null
& $Blender -b --threads 6 --python-exit-code 1 --python tools/blender/ship_generator.py -- --ships $Ships
if($LASTEXITCODE -ne 0){throw 'Ship generation failed'}
$componentSelection=if($Ships -eq 'TCD_Sentinel'){'TCD_Sentinel'}else{'priority'}
& $Blender -b --threads 4 --python-exit-code 1 --python tools/blender/finish_priority_assets.py -- --ships $componentSelection
if($LASTEXITCODE -ne 0){throw 'Component preparation failed'}
# Surface refresh handles all existing fleet sources, including previously authored drafts.
& $Blender -b --threads 6 --python-exit-code 1 --python tools/blender/refresh_surfaces.py
if($LASTEXITCODE -ne 0){throw 'Surface refresh failed'}
$python=Join-Path (Split-Path -Parent $Blender) '5.2/python/bin/python.exe'
& $python tools/blender/validate_assets.py
if($LASTEXITCODE -ne 0){throw 'Validation failed'}
& $python tools/blender/export_ships.py
if($LASTEXITCODE -ne 0){throw 'Publishing failed'}
& (Join-Path $PSScriptRoot 'Create-ShipReviewSheets.ps1')
& (Join-Path $PSScriptRoot 'Inspect-Ships.ps1') -Smoke
exit $LASTEXITCODE
