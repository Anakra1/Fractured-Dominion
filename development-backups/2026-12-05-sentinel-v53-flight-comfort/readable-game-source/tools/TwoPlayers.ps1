$ErrorActionPreference='Stop'
$projectRoot=Split-Path -Parent $PSScriptRoot
Set-Location -LiteralPath $projectRoot
$env:DOTNET_CLI_HOME=Join-Path $projectRoot '.cache/dotnet'
$env:NUGET_PACKAGES=Join-Path $projectRoot '.cache/nuget'
$env:TEMP=Join-Path $projectRoot '.cache/temp'
$env:TMP=$env:TEMP
New-Item -ItemType Directory -Path $env:TEMP -Force | Out-Null
dotnet build FracturedDominion.sln --nologo
if($LASTEXITCODE -ne 0){throw 'Build failed.'}
New-Item -ItemType Directory -Path builds/multiplayer -Force | Out-Null
$health=$null
try{$health=Invoke-RestMethod 'http://127.0.0.1:5188/health' -TimeoutSec 1}catch{}
if($health -and $health.mode -ne 'local-gameplay-test'){throw 'Port 5188 is being used by another program.'}
if($health -and $health.protocol -ne 5){throw 'An older gameplay host is running. Use Stop-GameHost.cmd, then run Two-Players.cmd again.'}
if(!$health){
    $stopFile=Join-Path $projectRoot 'builds/multiplayer/stop.request'
    if(Test-Path -LiteralPath $stopFile){Remove-Item -LiteralPath $stopFile}
    Start-Process -FilePath (Get-Command dotnet).Source -ArgumentList @('src/Server/bin/Debug/net8.0/FracturedDominion.Server.dll','--game','--stop-file',('"'+$stopFile+'"')) -WorkingDirectory $projectRoot -WindowStyle Hidden -RedirectStandardOutput (Join-Path $projectRoot 'builds/multiplayer/host.log') -RedirectStandardError (Join-Path $projectRoot 'builds/multiplayer/host-error.log') | Out-Null
    for($attempt=0;$attempt -lt 30;$attempt++){
        try{$health=Invoke-RestMethod 'http://127.0.0.1:5188/health' -TimeoutSec 1;break}catch{Start-Sleep -Milliseconds 200}
    }
    if(!$health){throw 'Gameplay host did not start. See builds/multiplayer/host-error.log.'}
}
$engine=Join-Path $projectRoot 'tools/engine/Godot_v4.5.2-stable_mono_win64/Godot_v4.5.2-stable_mono_win64.exe'
foreach($pilot in @('PilotOne','PilotTwo')){
    Start-Process -FilePath $engine -ArgumentList @('--path','src/Client','res://OnlineGame.tscn','--','--login-name',$pilot) -WorkingDirectory $projectRoot | Out-Null
}
Write-Host 'Two game windows opened. Create a different test account in each. Undock both, select the other pilot, T to lock and 2 to fire.'
