$ErrorActionPreference = 'Stop'
$engineDir = Join-Path $PSScriptRoot 'engine'
New-Item -ItemType Directory -Path $engineDir -Force | Out-Null
$archive = Join-Path $engineDir 'godot.zip'
$uri = 'https://github.com/godotengine/godot-builds/releases/download/4.5.2-stable/Godot_v4.5.2-stable_mono_win64.zip'
Invoke-WebRequest -Uri $uri -OutFile $archive
Expand-Archive -LiteralPath $archive -DestinationPath $engineDir -Force
Write-Host 'Godot .NET installed locally. Run Launch.cmd.'
