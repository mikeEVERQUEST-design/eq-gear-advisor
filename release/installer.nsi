; Per-user installer: no administrator rights, and the app can still replace its own exe when it updates.
; makensis -DVERSION=1.0 -DSRC=<unzipped release folder> -DICON=<app.ico> -DOUTFILE=<setup.exe> installer.nsi
Unicode true
!include "MUI2.nsh"
Name "EQ Gear Advisor"
OutFile "${OUTFILE}"
InstallDir "$LOCALAPPDATA\Programs\EQGearAdvisor"
RequestExecutionLevel user
SetCompressor /SOLID lzma
!define UNKEY "Software\Microsoft\Windows\CurrentVersion\Uninstall\EQGearAdvisor"
!define MUI_ICON "${ICON}"
!define MUI_UNICON "${ICON}"
!define MUI_FINISHPAGE_RUN "$INSTDIR\EQGearAdvisor.exe"
!insertmacro MUI_PAGE_INSTFILES
!insertmacro MUI_PAGE_FINISH
!insertmacro MUI_UNPAGE_CONFIRM
!insertmacro MUI_UNPAGE_INSTFILES
!insertmacro MUI_LANGUAGE "English"

Section
  SetOutPath "$INSTDIR"
  ; a running copy can't be overwritten but can be renamed; the app deletes .old files when it next starts
  Delete "$INSTDIR\EQGearAdvisor.exe.old-setup"
  Rename "$INSTDIR\EQGearAdvisor.exe" "$INSTDIR\EQGearAdvisor.exe.old-setup"
  File "${SRC}\EQGearAdvisor.exe"
  File "${SRC}\README.txt"
  File "${SRC}\CHANGELOG.txt"
  File "${SRC}\Cinzel-font-license.txt"
  WriteUninstaller "$INSTDIR\Uninstall.exe"
  CreateShortcut "$DESKTOP\EQ Gear Advisor.lnk" "$INSTDIR\EQGearAdvisor.exe"
  CreateShortcut "$SMPROGRAMS\EQ Gear Advisor.lnk" "$INSTDIR\EQGearAdvisor.exe"
  WriteRegStr HKCU "${UNKEY}" "DisplayName" "EQ Gear Advisor"
  WriteRegStr HKCU "${UNKEY}" "DisplayVersion" "${VERSION}"
  WriteRegStr HKCU "${UNKEY}" "DisplayIcon" "$INSTDIR\EQGearAdvisor.exe"
  WriteRegStr HKCU "${UNKEY}" "InstallLocation" "$INSTDIR"
  WriteRegStr HKCU "${UNKEY}" "UninstallString" '"$INSTDIR\Uninstall.exe"'
  WriteRegDWORD HKCU "${UNKEY}" "NoModify" 1
  WriteRegDWORD HKCU "${UNKEY}" "NoRepair" 1
SectionEnd

; settings and gear history in %APPDATA%\EQGearAdvisor are left alone
Section "Uninstall"
  Delete "$INSTDIR\EQGearAdvisor.exe"
  Delete "$INSTDIR\EQGearAdvisor.exe.old*"
  Delete "$INSTDIR\EQGearAdvisor.exe.new"
  Delete "$INSTDIR\README.txt"
  Delete "$INSTDIR\CHANGELOG.txt"
  Delete "$INSTDIR\Cinzel-font-license.txt"
  Delete "$INSTDIR\Uninstall.exe"
  RMDir "$INSTDIR"
  Delete "$DESKTOP\EQ Gear Advisor.lnk"
  Delete "$SMPROGRAMS\EQ Gear Advisor.lnk"
  DeleteRegKey HKCU "${UNKEY}"
SectionEnd
