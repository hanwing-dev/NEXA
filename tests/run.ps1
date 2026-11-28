param(
 [string]$Executable = (Join-Path (Split-Path $PSScriptRoot) 'portable\NEXA.exe'),
 [string]$ReportDirectory = (Join-Path (Split-Path $PSScriptRoot) 'docs')
)
$ErrorActionPreference = 'Stop'
New-Item -ItemType Directory -Force $ReportDirectory | Out-Null
foreach ($case in @(@('--test','test-results-stable.txt'),@('--recovery-check','recovery-stable.txt'),@('--stability-check','session-stable.txt'),@('--stress','stress-stable.txt'),@('--hover-bench','hover-stable.txt'),@('--appearance-check','appearance-stable.txt'),@('--animation-check','animation-stable.txt'),@('--idle-check','idle-stable.txt'))) {
 $report = Join-Path $ReportDirectory $case[1]
 $p = New-Object System.Diagnostics.Process
 $p.StartInfo.FileName = $Executable
 $p.StartInfo.Arguments = $case[0] + ' "' + $report + '"'
 $p.StartInfo.UseShellExecute = $false
 $p.StartInfo.CreateNoWindow = $true
 [void]$p.Start()
 if (-not $p.WaitForExit(180000)) { $p.Kill(); throw ('Test timed out: ' + $case[0]) }
 if ($p.ExitCode -ne 0 -or -not (Test-Path $report)) { throw ('Test failed: ' + $case[0] + '; exit ' + $p.ExitCode) }
 Get-Content $report
 $p.Dispose()
}
