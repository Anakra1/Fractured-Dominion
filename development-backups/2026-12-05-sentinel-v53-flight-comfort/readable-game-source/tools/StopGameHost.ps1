$ErrorActionPreference='Stop'
$projectRoot=Split-Path -Parent $PSScriptRoot
$directory=Join-Path $projectRoot 'builds/multiplayer'
New-Item -ItemType Directory -Path $directory -Force | Out-Null
[IO.File]::WriteAllText((Join-Path $directory 'stop.request'),'Stop the project gameplay host after saving its pilots.')
Write-Host 'Gameplay host stop requested. It will save all online pilots before closing.'
