param([string]$Destination = "$PSScriptRoot\portable")
$ErrorActionPreference = 'Stop'
$compiler = "$env:WINDIR\Microsoft.NET\Framework64\v4.0.30319\csc.exe"
New-Item -ItemType Directory -Force $Destination | Out-Null
$nativeFolder = Join-Path $PSScriptRoot 'native-build'
New-Item -ItemType Directory -Force $nativeFolder | Out-Null
$vswhere = "${env:ProgramFiles(x86)}\Microsoft Visual Studio\Installer\vswhere.exe"
$vcvars = & $vswhere -latest -products '*' -find 'VC/Auxiliary/Build/vcvars64.bat' | Select-Object -First 1
if (-not $vcvars) { throw 'Install Visual Studio C++ Build Tools with Windows SDK first.' }
$nativeScript = Join-Path $nativeFolder 'compile.cmd'
@"
@echo off
call "$vcvars" >nul
if errorlevel 1 exit /b 1
cl /nologo /LD /O2 /MT /W4 /GS /DUNICODE /D_UNICODE /Fo"$nativeFolder\NexaInput.obj" /Fe"$nativeFolder\NexaInput.dll" "$PSScriptRoot\src\Native\NexaInput.cpp" /link user32.lib kernel32.lib /OUT:"$nativeFolder\NexaInput.dll" /IMPLIB:"$nativeFolder\NexaInput.lib" /DYNAMICBASE /NXCOMPAT
"@ | Set-Content -LiteralPath $nativeScript -Encoding Default
& $env:ComSpec /d /c $nativeScript
if ($LASTEXITCODE) { throw 'Native input build failed' }
$iconResources = @()
$extensionSources = @(Get-ChildItem "$PSScriptRoot\src\Extensions\*.cs" | ForEach-Object { $_.FullName })
$phase3Sources = @(Get-ChildItem "$PSScriptRoot\src\Phase3\*.cs" | ForEach-Object { $_.FullName })
$phase2Sources = @(Get-ChildItem "$PSScriptRoot\src\Phase2\*.cs" | ForEach-Object { $_.FullName })
& $compiler /nologo /target:winexe /platform:x64 /optimize+ "/win32icon:$PSScriptRoot\assets\brand\NEXA.ico" "/resource:$PSScriptRoot\assets\brand\NEXA.ico,NEXA.Brand.ico" "/resource:$nativeFolder\NexaInput.dll,NEXA.NativeInput.dll" "/resource:$PSScriptRoot\assets\icons\catalog.json,NEXA.IconCatalog.json" "/out:$Destination\NEXA.exe" /r:System.Windows.Forms.dll /r:System.Drawing.dll /r:System.Web.Extensions.dll /r:System.Xaml.dll /r:System.IO.Compression.dll /r:System.IO.Compression.FileSystem.dll "/r:$env:WINDIR\Microsoft.NET\Framework64\v4.0.30319\WPF\UIAutomationClient.dll" "/r:$env:WINDIR\Microsoft.NET\Framework64\v4.0.30319\WPF\UIAutomationTypes.dll" "/r:$env:WINDIR\Microsoft.NET\Framework64\v4.0.30319\WPF\WindowsBase.dll" "/r:$env:WINDIR\Microsoft.NET\Framework64\v4.0.30319\WPF\PresentationCore.dll" @phase2Sources @phase3Sources @extensionSources "$PSScriptRoot\src\NativeTrayIcon.cs" "$PSScriptRoot\src\DiagnosticJournal.cs" "$PSScriptRoot\src\NativeInputEngine.cs" "$PSScriptRoot\src\Brand.cs" "$PSScriptRoot\src\Core.cs" "$PSScriptRoot\src\InputSession.cs" "$PSScriptRoot\src\Recovery.cs" "$PSScriptRoot\src\Desktop.cs" "$PSScriptRoot\src\LayeredSurface.cs" "$PSScriptRoot\src\AppleIcons.cs" "$PSScriptRoot\src\IconCatalog.cs" "$PSScriptRoot\src\IconLayout.cs" "$PSScriptRoot\src\NativeArtwork.cs" "$PSScriptRoot\src\Actions.cs" "$PSScriptRoot\src\BuiltinFunctions.cs" "$PSScriptRoot\src\Hotkeys.cs" "$PSScriptRoot\src\Settings.cs" "$PSScriptRoot\src\InstalledApps.cs" "$PSScriptRoot\src\ForegroundPolicy.cs" "$PSScriptRoot\src\Appearance.cs" "$PSScriptRoot\src\Animation.cs" "$PSScriptRoot\src\GlassMaterial.cs" "$PSScriptRoot\src\FrostedBackdrop.cs" @iconResources "$PSScriptRoot\tests\Tests.cs"
if ($LASTEXITCODE) { throw 'Core build failed' }
& $compiler /nologo /target:winexe /platform:x64 /optimize+ "/out:$PSScriptRoot\NEXA-Setup-x64.exe" /r:System.Windows.Forms.dll /r:System.Drawing.dll /r:Microsoft.CSharp.dll "/win32icon:$PSScriptRoot\assets\brand\NEXA.ico" "/resource:$Destination\NEXA.exe,NEXA.exe" "$PSScriptRoot\src\Setup.cs"
if ($LASTEXITCODE) { throw 'Setup build failed' }
