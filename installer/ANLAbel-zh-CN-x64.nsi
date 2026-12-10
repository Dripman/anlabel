Unicode True
!include "MUI2.nsh"
!include "x64.nsh"

!define APP_NAME "ANLAbel - 工业标签设计器"
!define SHORT_NAME "ANLAbel"
!define APP_VERSION "0.266"
!define APP_PUBLISHER "Duc An (简体中文汉化版)"
!define APP_URL "https://github.com/ducancdt/anlabel"
!define UNINST_KEY "Software\Microsoft\Windows\CurrentVersion\Uninstall\ANLAbel"

Name "${APP_NAME} v${APP_VERSION}"
OutFile "..\releases\ANLAbel-v${APP_VERSION}\ANLAbel-v${APP_VERSION}-Setup-zh-CN-x64.exe"
InstallDir "$LOCALAPPDATA\Programs\ANLAbel"
InstallDirRegKey HKCU "Software\ANLAbel" "InstallDir"
RequestExecutionLevel user
SetCompressor /SOLID lzma
ShowInstDetails show
ShowUninstDetails show

VIProductVersion "0.266.0.0"
VIAddVersionKey /LANG=2052 "ProductName" "ANLAbel 工业标签设计器"
VIAddVersionKey /LANG=2052 "CompanyName" "Duc An"
VIAddVersionKey /LANG=2052 "FileDescription" "ANLAbel 工业标签设计器 (64位 简体中文版)"
VIAddVersionKey /LANG=2052 "FileVersion" "0.266.0.0"
VIAddVersionKey /LANG=2052 "ProductVersion" "0.266"
VIAddVersionKey /LANG=2052 "LegalCopyright" "GPL-3.0-only"

!define MUI_ICON "..\src\ANLAbel.App\anlabel.ico"
!define MUI_UNICON "..\src\ANLAbel.App\anlabel.ico"
!define MUI_ABORTWARNING
!define MUI_FINISHPAGE_RUN "$INSTDIR\ANLAbel.App.exe"
!define MUI_FINISHPAGE_RUN_TEXT "立即运行 ANLAbel 工业标签设计器"

!insertmacro MUI_PAGE_WELCOME
!insertmacro MUI_PAGE_LICENSE "..\LICENSE"
!insertmacro MUI_PAGE_DIRECTORY
!insertmacro MUI_PAGE_INSTFILES
!insertmacro MUI_PAGE_FINISH

!insertmacro MUI_UNPAGE_CONFIRM
!insertmacro MUI_UNPAGE_INSTFILES

!insertmacro MUI_LANGUAGE "SimpChinese"

Function .onInit
    ${IfNot} ${RunningX64}
        MessageBox MB_OK|MB_ICONSTOP "本安装包仅支持 64 位 Windows (x64 / AMD64) 系统。"
        Abort
    ${EndIf}
FunctionEnd

Section "主程序" SecMain
    SectionIn RO
    SetOutPath "$INSTDIR"

    File /r "..\publish_out\release-x64\*.*"
    File "..\LICENSE"

    SetOutPath "$INSTDIR\docs"
    File "..\docs\ANLAbel-使用说明-简体中文.txt"
    File "..\docs\license-notices.md"

    SetOutPath "$INSTDIR"
    WriteUninstaller "$INSTDIR\Uninstall.exe"

    ; 开始菜单快捷方式
    CreateDirectory "$SMPROGRAMS\${SHORT_NAME}"
    CreateShortcut "$SMPROGRAMS\${SHORT_NAME}\ANLAbel 工业标签设计器.lnk" "$INSTDIR\ANLAbel.App.exe" "" "$INSTDIR\ANLAbel.App.exe" 0
    CreateShortcut "$SMPROGRAMS\${SHORT_NAME}\使用说明.lnk" "$INSTDIR\docs\ANLAbel-使用说明-简体中文.txt"
    CreateShortcut "$SMPROGRAMS\${SHORT_NAME}\卸载 ANLAbel.lnk" "$INSTDIR\Uninstall.exe"

    ; 桌面快捷方式
    CreateShortcut "$DESKTOP\ANLAbel.lnk" "$INSTDIR\ANLAbel.App.exe" "" "$INSTDIR\ANLAbel.App.exe" 0

    ; .anlabel 文件关联
    WriteRegStr HKCU "Software\Classes\.anlabel" "" "ANLAbel.Template"
    WriteRegStr HKCU "Software\Classes\ANLAbel.Template" "" "ANLAbel 标签模板"
    WriteRegStr HKCU "Software\Classes\ANLAbel.Template\DefaultIcon" "" "$INSTDIR\ANLAbel.App.exe,0"
    WriteRegStr HKCU "Software\Classes\ANLAbel.Template\shell\open\command" "" '"$INSTDIR\ANLAbel.App.exe" "%1"'

    ; 卸载注册表信息
    WriteRegStr HKCU "Software\ANLAbel" "InstallDir" "$INSTDIR"
    WriteRegStr HKCU "${UNINST_KEY}" "DisplayName" "${APP_NAME} v${APP_VERSION}"
    WriteRegStr HKCU "${UNINST_KEY}" "DisplayVersion" "${APP_VERSION}"
    WriteRegStr HKCU "${UNINST_KEY}" "Publisher" "${APP_PUBLISHER}"
    WriteRegStr HKCU "${UNINST_KEY}" "URLInfoAbout" "${APP_URL}"
    WriteRegStr HKCU "${UNINST_KEY}" "DisplayIcon" "$INSTDIR\ANLAbel.App.exe"
    WriteRegStr HKCU "${UNINST_KEY}" "UninstallString" '"$INSTDIR\Uninstall.exe"'
    WriteRegDWORD HKCU "${UNINST_KEY}" "NoModify" 1
    WriteRegDWORD HKCU "${UNINST_KEY}" "NoRepair" 1
SectionEnd

Section "Uninstall"
    Delete "$DESKTOP\ANLAbel.lnk"
    RMDir /r "$SMPROGRAMS\${SHORT_NAME}"

    DeleteRegKey HKCU "Software\Classes\.anlabel"
    DeleteRegKey HKCU "Software\Classes\ANLAbel.Template"
    DeleteRegKey HKCU "${UNINST_KEY}"
    DeleteRegKey HKCU "Software\ANLAbel"

    RMDir /r "$INSTDIR"
SectionEnd
