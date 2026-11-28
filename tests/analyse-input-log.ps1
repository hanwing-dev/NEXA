param([Parameter(Mandatory=$true)][string]$LogPath,[string]$ReportPath)
$ErrorActionPreference='Stop'
$rows=Get-Content -LiteralPath $LogPath
$frequencyRow=$rows | Where-Object {$_ -match '^# qpcFrequency='} | Select-Object -First 1
if($frequencyRow -notmatch 'qpcFrequency=(\d+)'){throw 'Missing QPC frequency header'}
$frequency=[double]$Matches[1]
$accepted=@{};$latencies=New-Object 'System.Collections.Generic.List[double]';$counts=@{};$gaps=0
foreach($row in $rows){if($row -match '^LOG_DROPPED,(\d+)'){$gaps+=[int]$Matches[1];continue};$parts=$row.Split(',');if($parts.Count -ne 4 -or $parts[0] -eq 'utc'){continue};[long]$ticks=0;if(-not [long]::TryParse($parts[1],[ref]$ticks)){continue};$generation=$parts[2];$kind=$parts[3];if(-not $counts.ContainsKey($kind)){$counts[$kind]=0};$counts[$kind]++;if($kind -eq 'native:3:held=1'){$accepted[$generation]=$ticks};if($kind -eq 'ui-shown-software' -and $accepted.ContainsKey($generation)){$elapsed=($ticks-$accepted[$generation])*1000/$frequency;if($elapsed -ge 0){$latencies.Add($elapsed)};$accepted.Remove($generation)}}
$sorted=@($latencies | Sort-Object)
$result=[ordered]@{Measurement='Native accepted gesture QPC to UI Show return; NOT physical input to DWM first-present';Samples=$sorted.Count;UnmatchedAccepted=$accepted.Count;UnmatchedExplanation='Includes short taps, cancelled or superseded gestures; not evidence of event loss by itself';DroppedQueueEntries=$gaps;Counts=$counts}
if($sorted.Count -gt 0){$result.P50Milliseconds=$sorted[([int][Math]::Ceiling($sorted.Count*0.5)-1)];$result.P95Milliseconds=$sorted[([int][Math]::Ceiling($sorted.Count*0.95)-1)];$result.SoftwareOnlyTargetMilliseconds=100;$result.SoftwareOnlyP95WithinTarget=$result.P95Milliseconds -le 100}
$json=$result | ConvertTo-Json -Depth 5
if($ReportPath){$json | Set-Content -LiteralPath $ReportPath -Encoding UTF8};$json
