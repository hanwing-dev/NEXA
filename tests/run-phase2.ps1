param(
 [string]$Executable=(Join-Path (Split-Path $PSScriptRoot) 'portable\NEXA.exe'),
 [string]$ReportDirectory=(Join-Path (Split-Path $PSScriptRoot) 'docs\phase2-verification')
)
$ErrorActionPreference='Stop'
New-Item -ItemType Directory -Force $ReportDirectory | Out-Null
$cases=@(@('--test','baseline-tests.txt'),@('--context-check','.'),@('--context-broker-check','broker.txt'),@('--context-lifetime-check','lifetime.txt'),@('--context-fixture','.'),@('--context-stress','context-stress.txt'),@('--appearance-check','appearance.txt'),@('--animation-check','animation.txt'),@('--stability-check','session.txt'),@('--idle-check','idle.txt'))
foreach($case in $cases){
 $report=if($case[1] -eq '.'){$ReportDirectory}else{Join-Path $ReportDirectory $case[1]}
 $p=New-Object System.Diagnostics.Process
 $p.StartInfo.FileName=$Executable
 $p.StartInfo.Arguments=$case[0]+' "'+$report+'"'
 $p.StartInfo.UseShellExecute=$false
 $p.StartInfo.CreateNoWindow=$true
 $began=[DateTime]::UtcNow
 [void]$p.Start()
 if(-not $p.WaitForExit(180000)){$p.Kill();throw ('Timeout: '+$case[0])}
 if($p.ExitCode -ne 0){throw ('Failed: '+$case[0]+'; exit '+$p.ExitCode)}
 if($case[1] -ne '.'){
  if(-not (Test-Path $report) -or (Get-Item $report).LastWriteTimeUtc -lt $began.AddSeconds(-1)){throw ('Missing fresh report: '+$case[0])}
 }
 Write-Output ($case[0]+' PASS')
 if($case[1] -ne '.'){Get-Content $report}
 $p.Dispose()
}
Get-Content (Join-Path $ReportDirectory 'phase2-tests.txt'),(Join-Path $ReportDirectory 'uia-winforms-50.txt')
