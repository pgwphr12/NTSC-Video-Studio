$ErrorActionPreference='Stop'
$csc='C:\Program Files\Microsoft Visual Studio\2022\Community\MSBuild\Current\Bin\Roslyn\csc.exe'
$testDirectory=Join-Path $env:TEMP ('ntsc-settings-test-'+[guid]::NewGuid().ToString('N'))
New-Item -ItemType Directory -Path $testDirectory | Out-Null
$testExe=Join-Path $testDirectory 'SettingsTests.exe'
try {
 & $csc /nologo /target:exe /platform:x64 /main:NtscStudio.SettingsTests /out:$testExe /reference:System.Windows.Forms.dll /reference:System.Drawing.dll /reference:System.Web.Extensions.dll (Join-Path $PSScriptRoot 'Studio.cs') (Join-Path $PSScriptRoot 'Preferences.cs') (Join-Path $PSScriptRoot 'SettingsTests.cs') (Join-Path $PSScriptRoot 'TapeEffect.cs') (Join-Path $PSScriptRoot 'UpdateChecker.cs') (Join-Path $PSScriptRoot 'StudioTheme.cs') (Join-Path $PSScriptRoot 'TapeTemplates.cs')
 if($LASTEXITCODE -ne 0){throw 'Settings test compilation failed'}
 & $testExe
 if($LASTEXITCODE -ne 0){throw 'Settings test failed'}
} finally {
 if(Test-Path -LiteralPath $testExe){Remove-Item -LiteralPath $testExe}
 [System.IO.Directory]::Delete($testDirectory)
}
