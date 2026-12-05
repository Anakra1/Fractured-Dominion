param([switch]$Smoke,[switch]$Capture)
$ErrorActionPreference='Stop'
$projectRoot=Split-Path -Parent $PSScriptRoot
Set-Location -LiteralPath $projectRoot
$env:NUGET_PACKAGES=Join-Path $projectRoot '.cache/nuget'
$env:DOTNET_CLI_HOME=Join-Path $projectRoot '.cache/dotnet'
$env:TEMP=Join-Path $projectRoot '.cache/temp'
$env:TMP=$env:TEMP
dotnet build src/Client/FracturedDominion.csproj --nologo
if($LASTEXITCODE -ne 0){throw 'Build failed.'}
$engine=Join-Path $PSScriptRoot 'engine/Godot_v4.5.2-stable_mono_win64/Godot_v4.5.2-stable_mono_win64_console.exe'
& $engine --headless --path src/Client --editor --import --quit
if($LASTEXITCODE -ne 0){throw 'Asset import failed.'}
$engineArgs=@('--path','src/Client','res://ArtworkReview.tscn')
if($Smoke){$engineArgs=@('--headless')+$engineArgs+@('--','--artwork-smoke')}
if($Capture){$engineArgs+=@('--','--artwork-capture')}
& $engine @engineArgs
exit $LASTEXITCODE
