param([string]$Executable=(Join-Path (Split-Path $PSScriptRoot) 'portable\NEXA.exe'),[string]$ReportDirectory=(Join-Path (Split-Path $PSScriptRoot) 'verification'))
$ErrorActionPreference='Stop'
New-Item -ItemType Directory -Force $ReportDirectory | Out-Null
foreach($case in @(@('--native-input-check','native.txt'),@('--hook-health-check','hook-health.txt'),@('--lifecycle-check','lifecycle.txt'),@('--exit-check','exit.txt'),@('--burst-ui-check','burst-ui.txt'),@('--phase3-check','.'),@('--low-load-check','low-load.txt'))) {
 $target=if($case[1] -eq '.'){$ReportDirectory}else{Join-Path $ReportDirectory $case[1]}
 $p=Start-Process -FilePath $Executable -ArgumentList @($case[0],('"'+$target+'"')) -PassThru -WindowStyle Hidden
 if(-not $p.WaitForExit(60000)){$p.Kill();throw ('Timeout '+$case[0])};if($p.ExitCode -ne 0){throw ('Failed '+$case[0])};Write-Output ($case[0]+' PASS');$p.Dispose()
}
& "$PSScriptRoot\run-phase2.ps1" -Executable $Executable -ReportDirectory (Join-Path $ReportDirectory 'phase2')
# --tray-check must be run separately in an interactive Explorer session.
