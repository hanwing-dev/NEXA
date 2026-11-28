param(
 [Parameter(Mandatory=$true)][string]$ApplicationName,
 [Parameter(Mandatory=$true)][ValidateSet('apps','image','text','folder')][string]$Expected,
 [string]$Executable=(Join-Path (Split-Path $PSScriptRoot) 'portable\NEXA.exe'),
 [string]$OutputDirectory=(Join-Path $env:LOCALAPPDATA 'NEXA\validation')
)
$ErrorActionPreference='Stop'
Write-Output '5秒后开始采集50次。请切到目标应用，将光标停在待测对象/选中文本之内，并保持不动。apps表示桌面空白或安全回退。'
$p=New-Object System.Diagnostics.Process
$p.StartInfo.FileName=$Executable
$p.StartInfo.Arguments='--context-measure "'+$ApplicationName.Replace('"','')+'" '+$Expected+' "'+$OutputDirectory+'"'
$p.StartInfo.UseShellExecute=$false
[void]$p.Start()
if(-not $p.WaitForExit(180000)){$p.Kill();throw 'Measurement timed out'}
if($p.ExitCode -ne 0){throw 'Measurement failed; check output error file'}
Write-Output ('结果保存至 '+$OutputDirectory)
