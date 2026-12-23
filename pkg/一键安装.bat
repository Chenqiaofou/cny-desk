@echo off
chcp 936 >nul
rem 上面这行要放在最前面：系统开了“UTF-8 支持”的电脑也按中文编码读这个文件，不会乱码
setlocal
title 除夕桌面 - 一键安装
cd /d "%~dp0"
echo.
echo   ==== 除夕桌面 一键安装 ====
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
echo   [1/3] 正在生成程序，大约 10 秒……
del /f /q "%DEST%\CnyDesk.exe" >nul 2>&1
"%CSC%" /nologo /codepage:65001 /target:winexe /optimize+ /unsafe /out:"%DEST%\CnyDesk.exe" /r:System.dll /r:System.Core.dll /r:System.Windows.Forms.dll /r:System.Drawing.dll /win32icon:"files\cny.ico" "files\src\Px.cs" "files\src\Sim.cs" "files\src\Fire.cs" "files\src\Pets.cs" "files\src\Fest.cs" "files\src\Goods.cs" "files\src\Decor.cs" "files\src\Draw.cs" "files\src\DrawPets.cs" "files\src\Wall.cs" "files\src\Sound.cs" "files\src\PanelUI.cs" "files\src\Panel.cs" "files\src\Win.cs" > "%DEST%\build.log" 2>&1
if errorlevel 1 goto buildfail
if not exist "%DEST%\CnyDesk.exe" goto buildfail
echo   [2/3] 画除夕夜壁纸、换上、设置开机自启……
del /f /q "%DEST%\install_result.txt" >nul 2>&1
start "" "%DEST%\CnyDesk.exe" --install
echo   [3/3] 启动……
set /a WAITED=0
:waitres
if exist "%DEST%\install_result.txt" goto gotres
if %WAITED% GEQ 30 goto appfail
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
echo   程序已经装好、正在运行，小人已经出来了，但下面几项没做成：
if defined BAD_WP echo     × 换除夕夜壁纸（不影响别的；可以在控制窗口“布置”里点“换成除夕夜壁纸”再试）
if defined BAD_ST echo     × 开机自动启动（可以在控制窗口“其他”里再勾一次）
if defined BAD_SC echo     × 桌面上的“除夕桌面”图标（双击右下角托盘的小灯笼图标也能打开控制窗口）
echo   常见原因是安全软件拦住了，点“允许”后再双击一次“一键安装.bat”就行。
echo   还不行的话，把 %APPDATA%\CnyDesk\error.log 发过来。
echo.
pause
exit /b 2

:allok
echo   装好啦，过年好！灯笼挂上了，小人马上就到。
echo   会弹出“控制窗口”，点一下就能放烟花、请财神；关掉它会藏到右下角托盘。
echo   桌面上多了个“除夕桌面”图标，双击就能再打开控制窗口。
echo   原来的壁纸已备份到“图片\除夕桌面-原壁纸备份”。
echo   窗口边上挂着的鞭炮，点一下就响。声音默认是关的，在“其他”里打开。
echo   想卸载就双击“卸载.bat”。
echo.
pause
exit /b 0

:appfail
echo.
echo   [出错] 程序没能启动起来。请把这个窗口截图发过来。
if exist "%APPDATA%\CnyDesk\error.log" echo   错误记录：& type "%APPDATA%\CnyDesk\error.log"
echo.
pause
exit /b 1

:nonet
echo   [出错] 这台电脑找不到 .NET Framework 4，没法安装。
echo   Windows 10/11 一般自带。可以在“控制面板 - 程序 - 启用或关闭 Windows 功能”里勾上 .NET Framework 4.8 再试。
echo.
pause
exit /b 1

:nofiles
echo   [出错] 找不到 files 文件夹里的东西。请先把整个压缩包解压出来，再双击“一键安装.bat”，不要在压缩软件里直接打开。
echo.
pause
exit /b 1

:nodest
echo   [出错] 没法创建安装文件夹 %DEST%，可能被安全软件拦住了。
echo.
pause
exit /b 1

:buildfail
echo   [出错] 生成程序失败，详细信息如下，请截图发给我：
echo.
type "%DEST%\build.log"
echo.
pause
exit /b 1
