param([int]$Port=5188,[string]$DataRoot='')
$ErrorActionPreference='Stop'
$projectRoot=Split-Path -Parent $PSScriptRoot
Set-Location -LiteralPath $projectRoot
$env:DOTNET_CLI_HOME=Join-Path $projectRoot '.cache/dotnet'
$env:NUGET_PACKAGES=Join-Path $projectRoot '.cache/nuget'
$env:TEMP=Join-Path $projectRoot '.cache/temp'
$env:TMP=$env:TEMP
New-Item -ItemType Directory -Path $env:TEMP -Force | Out-Null
dotnet build src/Server/FracturedDominion.Server.csproj --nologo
if($LASTEXITCODE -ne 0){throw 'Gameplay host build failed.'}
Write-Host 'Fractured Dominion gameplay host. This PC only. Ctrl+C stops it.'
New-Item -ItemType Directory -Path builds/multiplayer -Force | Out-Null
$stopFile=Join-Path $projectRoot 'builds/multiplayer/stop.request'
if(Test-Path -LiteralPath $stopFile){Remove-Item -LiteralPath $stopFile}
$hostArgs=@('src/Server/bin/Debug/net8.0/FracturedDominion.Server.dll','--game','--port',"$Port",'--stop-file',$stopFile)
if($DataRoot){$hostArgs+=@('--data-root',$DataRoot)}
& dotnet @hostArgs
exit $LASTEXITCODE
