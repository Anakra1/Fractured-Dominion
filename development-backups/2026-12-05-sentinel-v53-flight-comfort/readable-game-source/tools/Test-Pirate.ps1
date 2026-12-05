$ErrorActionPreference='Stop'
$projectRoot=Split-Path -Parent $PSScriptRoot
Set-Location -LiteralPath $projectRoot
$env:DOTNET_CLI_HOME=Join-Path $projectRoot '.cache/dotnet'
$env:NUGET_PACKAGES=Join-Path $projectRoot '.cache/nuget'
$env:TEMP=Join-Path $projectRoot '.cache/temp'
$env:TMP=$env:TEMP
New-Item -ItemType Directory -Path $env:TEMP -Force | Out-Null
dotnet build src/Client/FracturedDominion.csproj --nologo
if($LASTEXITCODE -ne 0){throw 'Build failed.'}
& (Join-Path $PSScriptRoot 'engine/Godot_v4.5.2-stable_mono_win64/Godot_v4.5.2-stable_mono_win64_console.exe') --headless --path src/Client -- --pirate-smoke
if($LASTEXITCODE -ne 0){throw 'Pirate encounter failed.'}
