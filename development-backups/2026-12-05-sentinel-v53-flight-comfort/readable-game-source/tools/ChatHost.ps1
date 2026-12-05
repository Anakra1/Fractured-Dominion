$ErrorActionPreference = 'Stop'
$projectRoot = Split-Path -Parent $PSScriptRoot
Set-Location -LiteralPath $projectRoot
$env:NUGET_PACKAGES = Join-Path $projectRoot '.cache\nuget'
$env:DOTNET_CLI_HOME = Join-Path $projectRoot '.cache\dotnet'
$env:DOTNET_SKIP_FIRST_TIME_EXPERIENCE = '1'
$env:TEMP = Join-Path $projectRoot '.cache\temp'
$env:TMP = $env:TEMP
New-Item -ItemType Directory -Path $env:TEMP -Force | Out-Null
Write-Host 'Fractured Dominion chat host - this PC only, port 5187.'
Write-Host 'Leave this running; click Connect in each game window. Ctrl+C stops the host.'
dotnet run --project src/Server/FracturedDominion.Server.csproj --no-launch-profile
exit $LASTEXITCODE
