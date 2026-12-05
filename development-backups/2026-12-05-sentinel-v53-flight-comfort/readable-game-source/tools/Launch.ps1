param([switch]$Editor, [switch]$Smoke, [switch]$FlightTest,[switch]$BeltTest,[switch]$PirateTest,[switch]$SkillsTest,[switch]$SentinelTest,[switch]$StationTest)
$ErrorActionPreference = 'Stop'
$projectRoot = Split-Path -Parent $PSScriptRoot
Set-Location -LiteralPath $projectRoot
$env:NUGET_PACKAGES = Join-Path $projectRoot '.cache\nuget'
$env:DOTNET_CLI_HOME = Join-Path $projectRoot '.cache\dotnet'
$env:TEMP = Join-Path $projectRoot '.cache\temp'
$env:TMP = $env:TEMP
New-Item -ItemType Directory -Path $env:TEMP -Force | Out-Null
$engine = Join-Path $PSScriptRoot 'engine\Godot_v4.5.2-stable_mono_win64\Godot_v4.5.2-stable_mono_win64_console.exe'
if (!(Test-Path -LiteralPath $engine)) { throw 'Engine missing. Run tools\Setup.ps1 first.' }
dotnet build src/Client/FracturedDominion.csproj --nologo
if ($LASTEXITCODE -ne 0) { throw 'Build failed.' }
$engineArgs = @('--path', 'src/Client')
if ($Editor) { $engineArgs += '--editor' }
if ($Smoke) { $engineArgs += @('--headless', '--', '--smoke-test') }
if ($FlightTest) { $engineArgs += @('--','--flight-playtest') }
if ($BeltTest) { $engineArgs += @('--','--belt-playtest') }
if ($PirateTest) { $engineArgs += @('--','--pirate-playtest') }
if ($SkillsTest) { $engineArgs += @('--','--skills-playtest') }
if ($SentinelTest) { $engineArgs += @('--','--sentinel-playtest') }
if ($StationTest) { $engineArgs += @('--','--station-playtest') }
& $engine @engineArgs
exit $LASTEXITCODE
