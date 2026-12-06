; GPL-3.0-or-later. makensis /DAPP_DIR=... /DOUTPUT_FILE=... installer.nsi
Unicode true
!include "MUI2.nsh"
!include "x64.nsh"
!ifndef APP_DIR
  !define APP_DIR "dist"
!endif
!ifndef OUTPUT_FILE
  !define OUTPUT_FILE "NTSC-Video-Studio-0.0.6.1-Setup-Windows-x64.exe"
!endif
Name "NTSC Video Studio 0.0.6.1"
OutFile "${OUTPUT_FILE}"
InstallDir "$LOCALAPPDATA\Programs\NTSC Video Studio"
InstallDirRegKey HKCU "Software\NTSC Video Studio" "InstallDir"
RequestExecutionLevel user
SetCompressor /SOLID lzma
SetCompressorDictSize 32
VIProductVersion "0.0.6.1"
VIAddVersionKey "ProductName" "NTSC Video Studio"
VIAddVersionKey "FileDescription" "NTSC Video Studio Setup"
VIAddVersionKey "FileVersion" "0.0.6.1"
VIAddVersionKey "LegalCopyright" "GPL-3.0-or-later"
!define MUI_ABORTWARNING
!define MUI_FINISHPAGE_RUN "$INSTDIR\NTSC Video Studio.exe"
!define MUI_FINISHPAGE_RUN_NOTCHECKED
!insertmacro MUI_PAGE_WELCOME
!insertmacro MUI_PAGE_LICENSE "${APP_DIR}\licenses\Mesen-GPL-3.0.txt"
!insertmacro MUI_PAGE_DIRECTORY
!insertmacro MUI_PAGE_INSTFILES
!insertmacro MUI_PAGE_FINISH
!insertmacro MUI_UNPAGE_CONFIRM
!insertmacro MUI_UNPAGE_INSTFILES
!insertmacro MUI_LANGUAGE "Korean"
!insertmacro MUI_LANGUAGE "English"
Function .onInit
  ${IfNot} ${RunningX64}
    MessageBox MB_ICONSTOP "Windows x64 is required."
    Abort
  ${EndIf}
FunctionEnd
Section "NTSC Video Studio"
  SetShellVarContext current
  SetOutPath "$INSTDIR"
  File "${APP_DIR}\NTSC Video Studio.exe"
  File "${APP_DIR}\NTSC Video Studio.exe.config"
  File "${APP_DIR}\README.md"
  File "${APP_DIR}\README.en.md"
  File "${APP_DIR}\VALIDATION.txt"
  SetOutPath "$INSTDIR\assets"
  File "${APP_DIR}\assets\ffmpeg.exe"
  File "${APP_DIR}\assets\ffprobe.exe"
  File "${APP_DIR}\assets\ntsc.dll"
  File "${APP_DIR}\assets\ntsc.hlsl"
  SetOutPath "$INSTDIR\licenses"
  File "${APP_DIR}\licenses\*.txt"
  SetOutPath "$INSTDIR"
  WriteUninstaller "$INSTDIR\Uninstall.exe"
  CreateShortcut "$DESKTOP\NTSC Video Studio.lnk" "$INSTDIR\NTSC Video Studio.exe"
  CreateDirectory "$SMPROGRAMS\NTSC Video Studio"
  CreateShortcut "$SMPROGRAMS\NTSC Video Studio\NTSC Video Studio.lnk" "$INSTDIR\NTSC Video Studio.exe"
  CreateShortcut "$SMPROGRAMS\NTSC Video Studio\Uninstall.lnk" "$INSTDIR\Uninstall.exe"
  WriteRegStr HKCU "Software\NTSC Video Studio" "InstallDir" "$INSTDIR"
  WriteRegStr HKCU "Software\Microsoft\Windows\CurrentVersion\Uninstall\NTSC Video Studio" "DisplayName" "NTSC Video Studio"
  WriteRegStr HKCU "Software\Microsoft\Windows\CurrentVersion\Uninstall\NTSC Video Studio" "DisplayVersion" "0.0.6.1"
  WriteRegStr HKCU "Software\Microsoft\Windows\CurrentVersion\Uninstall\NTSC Video Studio" "UninstallString" '$\"$INSTDIR\Uninstall.exe$\"'
  WriteRegStr HKCU "Software\Microsoft\Windows\CurrentVersion\Uninstall\NTSC Video Studio" "DisplayIcon" "$INSTDIR\NTSC Video Studio.exe"
  WriteRegStr HKCU "Software\Microsoft\Windows\CurrentVersion\Uninstall\NTSC Video Studio" "URLInfoAbout" "https://github.com/pgwphr12/NTSC-Video-Studio"
  WriteRegDWORD HKCU "Software\Microsoft\Windows\CurrentVersion\Uninstall\NTSC Video Studio" "NoModify" 1
  WriteRegDWORD HKCU "Software\Microsoft\Windows\CurrentVersion\Uninstall\NTSC Video Studio" "NoRepair" 1
SectionEnd
Section "Uninstall"
  SetShellVarContext current
  Delete "$DESKTOP\NTSC Video Studio.lnk"
  Delete "$SMPROGRAMS\NTSC Video Studio\NTSC Video Studio.lnk"
  Delete "$SMPROGRAMS\NTSC Video Studio\Uninstall.lnk"
  RMDir "$SMPROGRAMS\NTSC Video Studio"
  Delete "$INSTDIR\NTSC Video Studio.exe"
  Delete "$INSTDIR\NTSC Video Studio.exe.config"
  Delete "$INSTDIR\README.md"
  Delete "$INSTDIR\README.en.md"
  Delete "$INSTDIR\VALIDATION.txt"
  Delete "$INSTDIR\assets\ffmpeg.exe"
  Delete "$INSTDIR\assets\ffprobe.exe"
  Delete "$INSTDIR\assets\ntsc.dll"
  Delete "$INSTDIR\assets\ntsc.hlsl"
  RMDir "$INSTDIR\assets"
  Delete "$INSTDIR\licenses\Blargg-LGPL-2.1.txt"
  Delete "$INSTDIR\licenses\FFmpeg-build-info.txt"
  Delete "$INSTDIR\licenses\FFmpeg-GPL-3.0.txt"
  Delete "$INSTDIR\licenses\Mesen-GPL-3.0.txt"
  RMDir "$INSTDIR\licenses"
  Delete "$INSTDIR\Uninstall.exe"
  RMDir "$INSTDIR"
  DeleteRegKey HKCU "Software\NTSC Video Studio"
  DeleteRegKey HKCU "Software\Microsoft\Windows\CurrentVersion\Uninstall\NTSC Video Studio"
SectionEnd
