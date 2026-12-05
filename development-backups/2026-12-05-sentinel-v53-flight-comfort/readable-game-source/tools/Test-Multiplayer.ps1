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
$testRun=[Guid]::NewGuid().ToString('N').Substring(0,8)
$testDirectory=Join-Path $projectRoot ('.cache/multiplayer-tests/'+$testRun)
New-Item -ItemType Directory -Path $testDirectory -Force | Out-Null
$hostProcess=$null
$clients=@()
try{
    $hostProcess=Start-Process -FilePath (Get-Command dotnet).Source -ArgumentList @('src/Server/bin/Debug/net8.0/FracturedDominion.Server.dll','--game','--port','5189','--data-root',('"'+$testDirectory+'"')) -WorkingDirectory $projectRoot -WindowStyle Hidden -PassThru -RedirectStandardOutput (Join-Path $testDirectory 'host.log') -RedirectStandardError (Join-Path $testDirectory 'host-error.log')
    $ready=$false
    for($attempt=0;$attempt -lt 30;$attempt++){try{$health=Invoke-RestMethod 'http://127.0.0.1:5189/health' -TimeoutSec 1;if($health.mode -eq 'local-gameplay-test'){$ready=$true;break}}catch{};Start-Sleep -Milliseconds 200}
    if(!$ready -or $hostProcess.HasExited){throw 'Isolated gameplay host did not start.'}
    $engine=Join-Path $projectRoot 'tools/engine/Godot_v4.5.2-stable_mono_win64/Godot_v4.5.2-stable_mono_win64_console.exe'
    foreach($role in @('alpha','beta')){
        $process=Start-Process -FilePath $engine -ArgumentList @('--path','src/Client','res://OnlineGame.tscn','--','--game-port','5189','--online-test-run',$testRun,'--online-test-role',$role) -WorkingDirectory $projectRoot -PassThru -RedirectStandardOutput (Join-Path $testDirectory ($role+'.log')) -RedirectStandardError (Join-Path $testDirectory ($role+'-error.log'))
        $null=$process.Handle
        $clients+=$process
    }
    foreach($process in $clients){if(!$process.WaitForExit(300000)){throw 'Two-window gameplay test timed out.'};$process.Refresh();if($process.ExitCode -ne 0){throw ('A gameplay client failed with exit '+$process.ExitCode+'. See the test logs.')}}
    foreach($role in @('alpha','beta')){if(!(Select-String -LiteralPath (Join-Path $testDirectory ($role+'.log')) -Pattern ('ONLINE '+$role.ToUpperInvariant()+' PASS') -Quiet)){throw ('Missing proof from '+$role)}}
    Write-Host ('MULTIPLAYER TWO-WINDOW PASS: '+$testDirectory)
}finally{
    foreach($process in $clients){if(!$process.HasExited){Stop-Process -Id $process.Id}}
    if($hostProcess -and !$hostProcess.HasExited){Stop-Process -Id $hostProcess.Id}
}
