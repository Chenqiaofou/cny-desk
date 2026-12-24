@echo off
chcp 936 >nul
rem 上面这行要放在最前面：系统开了“UTF-8 支持”的电脑也按中文编码读这个文件，不会乱码
setlocal
title CnyDesk
cd /d "%~dp0"
rem 系统是中文就说中文，其他一律说英文（和程序里的规则一样）
set "ZH="
set "UIL=%CNY_LANG%"
rem 先查注册表（一眨眼的事），查不到再请 PowerShell（要等一两秒）
if not defined UIL for /f "tokens=3" %%l in ('reg query "HKCU\Control Panel\Desktop" /v PreferredUILanguages 2^>nul ^| find "REG_MULTI_SZ"') do set "UIL=%%l"
if not defined UIL for /f "usebackq delims=" %%l in (`powershell -NoProfile -Command "(Get-UICulture).Name" 2^>nul`) do set "UIL=%%l"
if not defined UIL reg query "HKLM\SYSTEM\CurrentControlSet\Control\Nls\Language" /v InstallLanguage 2>nul | findstr /i "0804 0404 0c04 1004 1404" >nul && set "UIL=zh"
if /i "%UIL:~0,2%"=="zh" set "ZH=1"
if defined ZH title 除夕桌面 - 卸载
if not defined ZH title CnyDesk - Uninstall
set "DEST=%LOCALAPPDATA%\CnyDesk"
set "EXE=%DEST%\CnyDesk.exe"
set "TMPEXE="
set "NOEXE="
echo.
if defined ZH echo   正在关闭除夕桌面……
if not defined ZH echo   Closing CnyDesk...
tasklist /fi "imagename eq CnyDesk.exe" 2>nul | find /i "CnyDesk.exe" >nul
if not errorlevel 1 if exist "%EXE%" start "" /wait "%EXE%" --quit
taskkill /im CnyDesk.exe /f >nul 2>&1
if exist "%EXE%" goto haveexe

rem 程序文件不见了（被删或被安全软件隔离）：用安装包里的源码临时生成一个，专门用来换回壁纸
if defined ZH echo   程序文件已经不在了，用安装包里的源码临时生成一个来做清理……
if not defined ZH echo   The app is already gone. Building a temporary copy to clean up...
set "CSC=%WINDIR%\Microsoft.NET\Framework64\v4.0.30319\csc.exe"
if not exist "%CSC%" set "CSC=%WINDIR%\Microsoft.NET\Framework\v4.0.30319\csc.exe"
if not exist "%CSC%" goto noexe
if not exist "files\src\Win.cs" goto noexe
set "EXE=%TEMP%\CnyDesk_uninst.exe"
"%CSC%" /nologo /codepage:65001 /target:winexe /optimize+ /unsafe /out:"%EXE%" /r:System.dll /r:System.Core.dll /r:System.Windows.Forms.dll /r:System.Drawing.dll /win32icon:"files\cny.ico" "files\src\Lang.cs" "files\src\Px.cs" "files\src\Sim.cs" "files\src\Fire.cs" "files\src\Pets.cs" "files\src\Fest.cs" "files\src\Goods.cs" "files\src\Decor.cs" "files\src\Draw.cs" "files\src\DrawPets.cs" "files\src\Wall.cs" "files\src\Sound.cs" "files\src\Pace.cs" "files\src\PanelUI.cs" "files\src\Card.cs" "files\src\Panel.cs" "files\src\Win.cs" >nul 2>&1
if not exist "%EXE%" goto noexe
set "TMPEXE=1"

:haveexe
if defined ZH echo   正在恢复原来的壁纸、取消开机自启、删除桌面图标……
if not defined ZH echo   Putting your old wallpaper back and removing the desktop icon...
start "" /wait "%EXE%" --uninstall
set "RC=%errorlevel%"
goto cleanup

:noexe
set "NOEXE=1"
set "RC=1"

:cleanup
rem 不靠程序也能做的：取消开机自启、删桌面图标（程序做过了再做一遍也没关系）。图标有中文和英文两种名字
reg delete "HKCU\Software\Microsoft\Windows\CurrentVersion\Run" /v CnyDesk /f >nul 2>&1
set "DESK="
for /f "usebackq delims=" %%d in (`powershell -NoProfile -Command "[Environment]::GetFolderPath('Desktop')" 2^>nul`) do set "DESK=%%d"
if not defined DESK set "DESK=%USERPROFILE%\Desktop"
for %%n in ("除夕桌面.lnk" "CnyDesk.lnk") do for %%f in ("%DESK%\%%~n" "%USERPROFILE%\Desktop\%%~n") do if exist "%%~f" del /f /q "%%~f" >nul 2>&1
if defined TMPEXE del /f /q "%EXE%" >nul 2>&1
timeout /t 1 /nobreak >nul
rmdir /s /q "%DEST%" 2>nul
rmdir /s /q "%APPDATA%\CnyDesk" 2>nul

rem 逐项核对，如实报告
set "LEFT_ST=" & set "LEFT_SC=" & set "LEFT_DIR="
reg query "HKCU\Software\Microsoft\Windows\CurrentVersion\Run" /v CnyDesk >nul 2>&1 && set "LEFT_ST=1"
for %%n in ("除夕桌面.lnk" "CnyDesk.lnk") do for %%f in ("%DESK%\%%~n" "%USERPROFILE%\Desktop\%%~n") do if exist "%%~f" set "LEFT_SC=1"
if exist "%DEST%" set "LEFT_DIR=1"
set /a "WPBAD=RC & 1"
echo.
if "%WPBAD%"=="0" if not defined LEFT_ST if not defined LEFT_SC if not defined LEFT_DIR goto allclean
if defined ZH echo   卸载做完了，但下面几项没做成：
if not defined ZH echo   CnyDesk was removed, but these steps did not work:
if defined NOEXE if defined ZH echo     × 程序文件不见了、也没法临时生成，壁纸没法自动换回。如果桌面还是除夕壁纸，原来的壁纸备份在“图片\除夕桌面-原壁纸备份”，右键那张图选“设置为桌面背景”就行
if defined NOEXE if not defined ZH echo     x Your wallpaper could not be put back, because the app was missing. A backup is in your Pictures folder: right-click it and choose "Set as desktop background".
if not defined NOEXE if not "%WPBAD%"=="0" if defined ZH echo     × 壁纸没有自动换回（原来的图片可能被删掉或挪走了，所以没乱改）。原来的壁纸备份在“图片\除夕桌面-原壁纸备份”，右键那张图选“设置为桌面背景”就行
if not defined NOEXE if not "%WPBAD%"=="0" if not defined ZH echo     x Your wallpaper could not be put back. A backup is in your Pictures folder: right-click it and choose "Set as desktop background".
if defined LEFT_ST if defined ZH echo     × 开机自启没取消：任务管理器 → 启动，把 CnyDesk 禁用
if defined LEFT_ST if not defined ZH echo     x It may still start with Windows. Turn off CnyDesk in Task Manager - Startup.
if defined LEFT_SC if defined ZH echo     × 桌面上的“除夕桌面”图标没删掉，可以手动删
if defined LEFT_SC if not defined ZH echo     x The desktop icon is still there. You can delete it.
if defined LEFT_DIR if defined ZH echo     × 程序文件夹没删干净，可以手动删：%DEST%
if defined LEFT_DIR if not defined ZH echo     x Some files are left. You can delete this folder: %DEST%
echo.
pause
exit /b 1

:allclean
if defined ZH echo   已卸载干净：开机自启已取消、桌面图标和程序文件已删除。
if not defined ZH echo   CnyDesk is gone: the app, its desktop icon and its startup entry.
if defined ZH echo   如果桌面还是除夕壁纸，已经换回原来的；你自己换过的壁纸不会动。
if not defined ZH echo   If you still had the New Year wallpaper, your old one is back.
if defined ZH echo   原壁纸的备份还留在“图片\除夕桌面-原壁纸备份”，不需要的话可以自己删掉。
if not defined ZH echo   The backup of your old wallpaper is still in your Pictures folder. Delete it if you like.
echo.
pause
exit /b 0
