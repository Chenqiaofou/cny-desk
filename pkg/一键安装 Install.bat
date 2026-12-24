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
if defined ZH title 除夕桌面 - 一键安装
if not defined ZH title CnyDesk - Install
echo.
if defined ZH echo   ==== 除夕桌面 一键安装 ====
if not defined ZH echo   ==== CnyDesk: Chinese New Year's Eve on your desktop ====
echo.
set "DEST=%LOCALAPPDATA%\CnyDesk"
set "CSC=%WINDIR%\Microsoft.NET\Framework64\v4.0.30319\csc.exe"
if not exist "%CSC%" set "CSC=%WINDIR%\Microsoft.NET\Framework\v4.0.30319\csc.exe"
if not exist "%CSC%" goto nonet
if not exist "files\src\Panel.cs" goto nofiles
if not exist "files\cny.ico" goto nofiles
tasklist /fi "imagename eq CnyDesk.exe" 2>nul | find /i "CnyDesk.exe" >nul
if not errorlevel 1 if exist "%DEST%\CnyDesk.exe" start "" /wait "%DEST%\CnyDesk.exe" --quit
taskkill /im CnyDesk.exe /f >nul 2>&1
if not exist "%DEST%" mkdir "%DEST%"
if not exist "%DEST%" goto nodest
if defined ZH echo   [1/3] 正在生成程序，一般十来秒，老电脑可能要半分钟……
if not defined ZH echo   [1/3] Building the app. Usually ten seconds or so, up to half a minute on older PCs...
del /f /q "%DEST%\CnyDesk.exe" >nul 2>&1
"%CSC%" /nologo /codepage:65001 /target:winexe /optimize+ /unsafe /out:"%DEST%\CnyDesk.exe" /r:System.dll /r:System.Core.dll /r:System.Windows.Forms.dll /r:System.Drawing.dll /win32icon:"files\cny.ico" "files\src\Lang.cs" "files\src\Px.cs" "files\src\Sim.cs" "files\src\Fire.cs" "files\src\Pets.cs" "files\src\Fest.cs" "files\src\Goods.cs" "files\src\Decor.cs" "files\src\Draw.cs" "files\src\DrawPets.cs" "files\src\Wall.cs" "files\src\Sound.cs" "files\src\Pace.cs" "files\src\PanelUI.cs" "files\src\Card.cs" "files\src\Panel.cs" "files\src\Win.cs" > "%DEST%\build.log" 2>&1
if errorlevel 1 goto buildfail
if not exist "%DEST%\CnyDesk.exe" goto buildfail
if defined ZH echo   [2/3] 启动，灯笼和小人马上出来……
if not defined ZH echo   [2/3] Starting. The lanterns and little friends are on their way...
del /f /q "%DEST%\install_result.txt" >nul 2>&1
start "" "%DEST%\CnyDesk.exe" --install
if defined ZH echo   [3/3] 按你的屏幕大小画一张除夕夜壁纸，换上……
if not defined ZH echo   [3/3] Painting a wallpaper to fit your screen...
set /a WAITED=0
:waitres
if exist "%DEST%\install_result.txt" goto gotres
if %WAITED% GEQ 40 goto appfail
timeout /t 1 /nobreak >nul
set /a WAITED+=1
goto waitres

:gotres
set "R=%DEST%\install_result.txt"
findstr /c:"app=ok" "%R%" >nul || goto appfail
set "BAD_WP=" & set "BAD_ST=" & set "BAD_SC="
findstr /c:"wallpaper=ok" "%R%" >nul || set "BAD_WP=1"
findstr /c:"startup=ok" "%R%" >nul || set "BAD_ST=1"
findstr /c:"shortcut=ok" "%R%" >nul || set "BAD_SC=1"
echo.
if not defined BAD_WP if not defined BAD_ST if not defined BAD_SC goto allok
if defined ZH echo   程序已经装好、正在运行，小人已经出来了，只是下面几项没做成：
if not defined ZH echo   CnyDesk is installed and running, but these steps did not work:
if defined BAD_WP if defined ZH echo     × 换除夕夜壁纸（不影响别的；可以在控制窗口“布置”里点“换成除夕夜壁纸”再试）
if defined BAD_WP if not defined ZH echo     x Changing the wallpaper. Try "Use New Year wallpaper" under Decorate in the control window.
if defined BAD_ST if defined ZH echo     × 开机自动启动（可以在控制窗口“其他”里再勾一次）
if defined BAD_ST if not defined ZH echo     x Starting with Windows. Turn it on again under Settings in the control window.
if defined BAD_SC if defined ZH echo     × 桌面上的“除夕桌面”图标（双击右下角托盘的小灯笼图标也能打开控制窗口）
if defined BAD_SC if not defined ZH echo     x The desktop icon. Double-click the little lantern in the tray to open the control window.
if defined ZH echo   常见原因是安全软件拦住了，点“允许”后再双击一次“一键安装 Install.bat”就行。
if not defined ZH echo   Security software often blocks this. Allow it, then run Install.bat again.
if defined ZH echo   还不行的话，把 %APPDATA%\CnyDesk\error.log 发到 https://github.com/chen256843-arch/cny-desk/issues
if not defined ZH echo   Still stuck? Open an issue on GitHub with %APPDATA%\CnyDesk\error.log.
echo.
pause
exit /b 2

:allok
if defined ZH echo   装好啦，过年好！
if not defined ZH echo   All set. Happy New Year!
if defined ZH echo   在“控制窗口”里点一下就能放烟花、请财神；关掉它会藏到右下角托盘。
if not defined ZH echo   Use the control window to start fireworks and more. Close it and it stays in the tray, bottom right.
if defined ZH echo   桌面上多了个“除夕桌面”图标，双击就能再打开控制窗口。
if not defined ZH echo   The CnyDesk icon on your desktop opens it again.
if defined ZH echo   原来的壁纸已备份到“图片\除夕桌面-原壁纸备份”。
if not defined ZH echo   Your old wallpaper is backed up in your Pictures folder.
if defined ZH echo   地上的烟花、窗口边上的鞭炮，点一下就响。想清静一会儿，右键点小人。
if not defined ZH echo   Click the fireworks on the ground to light them. Need some quiet? Right-click one of the little friends.
if defined ZH echo   想卸载就双击“卸载 Uninstall.bat”。
if not defined ZH echo   To remove it, run Uninstall.bat.
echo.
pause
exit /b 0

:appfail
echo.
if defined ZH echo   [出错] 程序生成好了，但是没能启动，多半是安全软件拦住了。
if not defined ZH echo   [Error] The app was built but did not start. Security software is probably blocking it.
if defined ZH echo   在安全软件里点“允许”，再双击一次“一键安装 Install.bat”。
if not defined ZH echo   Allow it there, then run Install.bat again.
if defined ZH echo   还不行的话，把下面这个文件发到 https://github.com/chen256843-arch/cny-desk/issues
if not defined ZH echo   Still stuck? Send this file to https://github.com/chen256843-arch/cny-desk/issues
if exist "%APPDATA%\CnyDesk\error.log" echo     %APPDATA%\CnyDesk\error.log
if not exist "%APPDATA%\CnyDesk\error.log" echo     %DEST%\build.log
echo.
pause
exit /b 1

:nonet
if defined ZH echo   [出错] 这台电脑找不到 .NET Framework 4，没法安装。
if not defined ZH echo   [Error] .NET Framework 4 is missing, so CnyDesk can't be installed.
if defined ZH echo   Windows 10/11 一般自带。可以在“控制面板 - 程序 - 启用或关闭 Windows 功能”里勾上 .NET Framework 4.8 再试。
if not defined ZH echo   Windows 10 and 11 normally include it. Turn on .NET Framework 4.8 in Control Panel - Programs - Turn Windows features on or off, then try again.
echo.
pause
exit /b 1

:nofiles
if defined ZH echo   [出错] 找不到 files 文件夹里的东西。请先把整个压缩包解压出来，再双击“一键安装 Install.bat”，不要在压缩软件里直接打开。
if not defined ZH echo   [Error] The "files" folder is missing. Unzip the whole download first (right-click, Extract All), then run Install.bat from the unzipped folder.
echo.
pause
exit /b 1

:nodest
if defined ZH echo   [出错] 没法创建安装文件夹，多半是安全软件拦住了。点“允许”，再双击一次“一键安装 Install.bat”。
if not defined ZH echo   [Error] Could not create the install folder. Security software is probably blocking it. Allow it, then run Install.bat again.
echo     %DEST%
echo.
pause
exit /b 1

:buildfail
if defined ZH echo   [出错] 程序没生成出来，多半是安全软件拦住了。
if not defined ZH echo   [Error] The app could not be built. Security software is probably blocking it.
if defined ZH echo   在安全软件里点“允许”，再双击一次“一键安装 Install.bat”。
if not defined ZH echo   Allow it there, then run Install.bat again.
if defined ZH echo   还不行的话，把这个窗口截图发到 https://github.com/chen256843-arch/cny-desk/issues
if not defined ZH echo   Still stuck? Send a screenshot of this window to https://github.com/chen256843-arch/cny-desk/issues
echo.
if defined ZH echo   下面几行是给修的人看的：
if not defined ZH echo   For whoever fixes it:
type "%DEST%\build.log"
echo.
pause
exit /b 1
