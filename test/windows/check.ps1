# 在真的 Windows 上走一遍用户会做的事：解压、双击安装、玩、全屏、卸载。每一步截图，最后写 report.txt
param([string]$Out = 'shots')
$ErrorActionPreference = 'Stop'
New-Item -ItemType Directory -Force $Out | Out-Null; $Out = (Resolve-Path $Out).Path
$report = Join-Path $Out 'report.txt'; $script:bad = 0
function Say($s) { Write-Host $s; Add-Content -Path $report -Value $s -Encoding utf8 }
function Check($name, $ok, $more = '') { if ($ok) { Say "  OK   $name $more" } else { $script:bad++; Say "  FAIL $name $more" } }
Add-Type -AssemblyName System.Windows.Forms, System.Drawing
Add-Type @'
using System; using System.Runtime.InteropServices; using System.Text;
public static class W {
  public struct R { public int L, T, Rt, B; }
  [DllImport("user32.dll")] public static extern bool SetProcessDpiAwarenessContext(IntPtr v);
  [DllImport("user32.dll")] public static extern bool SetCursorPos(int x, int y);
  [DllImport("user32.dll")] public static extern void mouse_event(uint f, int x, int y, uint d, UIntPtr e);
  [DllImport("user32.dll")] public static extern bool GetWindowRect(IntPtr h, out R r);
  [DllImport("user32.dll")] public static extern bool SetForegroundWindow(IntPtr h);
  [DllImport("user32.dll")] public static extern bool MoveWindow(IntPtr h, int x, int y, int w, int b, bool p);
  [DllImport("user32.dll")] public static extern bool ShowWindow(IntPtr h, int c);
  [DllImport("user32.dll")] public static extern bool IsWindowVisible(IntPtr h);
  [DllImport("user32.dll")] public static extern int GetWindowTextW(IntPtr h, [MarshalAs(UnmanagedType.LPWStr)] StringBuilder s, int n);
  [DllImport("user32.dll")] public static extern int GetClassNameW(IntPtr h, [MarshalAs(UnmanagedType.LPWStr)] StringBuilder s, int n);
  [DllImport("user32.dll")] public static extern uint GetWindowThreadProcessId(IntPtr h, out uint p);
  [DllImport("user32.dll")] public static extern int GetWindowLongW(IntPtr h, int i);
  public struct Pt { public int X, Y; }
  [DllImport("user32.dll")] public static extern IntPtr WindowFromPoint(Pt p);
  [DllImport("user32.dll")] public static extern bool PostMessageW(IntPtr h, uint m, IntPtr w, IntPtr l);
  [DllImport("user32.dll")] public static extern IntPtr GetAncestor(IntPtr h, uint f);
  [DllImport("user32.dll")] public static extern bool SetWindowPos(IntPtr h, IntPtr a, int x, int y, int w, int b, uint f);
  public static bool On(IntPtr h, int x, int y) { var p = new Pt(); p.X = x; p.Y = y; return GetAncestor(WindowFromPoint(p), 2) == h; }
  [DllImport("user32.dll")] public static extern bool GetClientRect(IntPtr h, out R r);
  [DllImport("user32.dll")] public static extern bool ClientToScreen(IntPtr h, ref Pt p);
  public static int[] Client(IntPtr h) { R r; GetClientRect(h, out r); var p = new Pt(); ClientToScreen(h, ref p); return new[] { p.X, p.Y, r.Rt, r.B }; }
  public delegate bool P(IntPtr h, IntPtr l);
  [DllImport("user32.dll")] public static extern bool EnumWindows(P p, IntPtr l);
  public static string All(uint pid) { var o = new StringBuilder(); EnumWindows(delegate(IntPtr h, IntPtr l) { uint q; GetWindowThreadProcessId(h, out q); if (q != pid) return true; var t = new StringBuilder(200); GetWindowTextW(h, t, 200); R r; GetWindowRect(h, out r); o.Append(h.ToInt64() + "|" + (IsWindowVisible(h) ? 1 : 0) + "|" + t + "|" + r.L + "," + r.T + "," + (r.Rt - r.L) + "," + (r.B - r.T) + "|" + GetWindowLongW(h, -20).ToString("X") + "\n"); return true; }, IntPtr.Zero); return o.ToString(); }
}
'@
[W]::SetProcessDpiAwarenessContext([IntPtr](-4)) | Out-Null
$n = 0
function Shot($name) {
  $script:n++; $b = [System.Windows.Forms.SystemInformation]::VirtualScreen; $im = New-Object System.Drawing.Bitmap $b.Width, $b.Height; $g = [System.Drawing.Graphics]::FromImage($im)
  try { $g.CopyFromScreen($b.X, $b.Y, 0, 0, $im.Size); $im.Save((Join-Path $Out ('{0:00}-{1}.png' -f $script:n, $name)), [System.Drawing.Imaging.ImageFormat]::Png) } catch { Say "  截图失败 $name $_" }
  $g.Dispose(); $im.Dispose()
}
function Click($x, $y) { [W]::SetCursorPos($x, $y) | Out-Null; Start-Sleep -Milliseconds 250; [W]::mouse_event(2, 0, 0, 0, [UIntPtr]::Zero); Start-Sleep -Milliseconds 80; [W]::mouse_event(4, 0, 0, 0, [UIntPtr]::Zero) }
function Calm { Get-Process wsl -ErrorAction SilentlyContinue | Stop-Process -Force -ErrorAction SilentlyContinue; Start-Sleep -Milliseconds 400 }      # Win11 测试机老弹 WSL 更新窗口，会盖住要点的地方、抢走回车
function App { Get-Process CnyDesk -ErrorAction SilentlyContinue | Select-Object -First 1 }
function Wins { $a = App; if (-not $a) { return @() }; [W]::All($a.Id).Trim() -split "`n" | ForEach-Object { $q = $_.Trim() -split '\|'; $r = $q[3] -split ','; [pscustomobject]@{ H = [IntPtr][int64]$q[0]; Vis = $q[1] -eq '1'; Title = $q[2]; X = [int]$r[0]; Y = [int]$r[1]; W = [int]$r[2]; B = [int]$r[3]; Ex = $q[4] } } }
function ErrLog($when) { $f = "$env:APPDATA\CnyDesk\error.log"; if (Test-Path $f) { Say "  !! error.log（$when）"; Get-Content $f -Encoding utf8 | ForEach-Object { Say "     $_" }; Copy-Item $f (Join-Path $Out "error-$when.log"); $script:bad++; Remove-Item $f } }
# 双击 bat 会开一个黑窗口，最后停在“按任意键”。这里也开真的窗口：等到要的结果出来，截图，再关掉
function RunBat($bat, $name, $done, $max) {
  $p = Start-Process cmd.exe -ArgumentList '/c', "`"$bat`"" -WorkingDirectory (Split-Path $bat) -PassThru; $t = 0
  while ($t -lt $max -and -not (& $done) -and -not $p.HasExited) { Start-Sleep 1; $t++ }
  Start-Sleep 5; Shot $name; Say "  $name 用了约 $t 秒"; if (-not $p.HasExited) { Stop-Process -Id $p.Id -Force }      # 只关黑窗口，别把它启动的程序一起带走
}
# 控制窗口：中文系统叫“除夕桌面”，其他叫 CnyDesk。桌面上那几层透明窗口也叫 CnyDesk，靠大小分开
function Panels { Wins | Where-Object { $_.Vis -and $_.Title -match '除夕|CnyDesk' -and $_.W -gt 300 -and $_.W -lt 900 -and $_.B -gt 400 } }
function Icons { @('除夕桌面.lnk', 'CnyDesk.lnk' | Where-Object { Test-Path -LiteralPath (Join-Path $desk $_) }) }
function Wall { (Get-ItemProperty 'HKCU:\Control Panel\Desktop').WallPaper }
function RunKey { (Get-ItemProperty 'HKCU:\Software\Microsoft\Windows\CurrentVersion\Run' -ErrorAction SilentlyContinue).CnyDesk }

$os = Get-CimInstance Win32_OperatingSystem; Say "$($os.Caption) $($os.Version) $env:PROCESSOR_ARCHITECTURE  屏幕 $([System.Windows.Forms.SystemInformation]::VirtualScreen)"
Say "字体：$((New-Object System.Drawing.Text.InstalledFontCollection).Families.Name -match 'YaHei|SimSun|KaiTi|SimHei|DengXian|Segoe UI Emoji' -join ', ')"
$zip = Get-ChildItem '发布包' -Filter *.zip | Select-Object -First 1; $dir = Join-Path $env:RUNNER_TEMP 'cny'; & 7z x -y "-o$dir" $zip.FullName | Out-Null; $top = (Get-ChildItem $dir -Directory | Select-Object -First 1).FullName
$inst = (Get-ChildItem -LiteralPath $top -Filter '一键安装*.bat' | Select-Object -First 1).FullName; $unin = (Get-ChildItem -LiteralPath $top -Filter '卸载*.bat' | Select-Object -First 1).FullName
Say "解压出来：$((Get-ChildItem $top).Name -join ', ')"
$desk = [Environment]::GetFolderPath('Desktop'); $wall0 = Wall; Say "原来的壁纸：$wall0"
Get-Process msedge, ServerManager, WWAHost, UserOOBEBroker, CloudExperienceHostBroker -ErrorAction SilentlyContinue | Stop-Process -Force; (New-Object -ComObject Shell.Application).MinimizeAll(); Start-Sleep 2; Shot '安装前'

Say '== 安装'
$res = "$env:LOCALAPPDATA\CnyDesk\install_result.txt"
RunBat $inst '安装完' { Test-Path $res } 90
if (Test-Path "$env:LOCALAPPDATA\CnyDesk\build.log") { $log = Get-Content "$env:LOCALAPPDATA\CnyDesk\build.log" -Encoding utf8; Check '自带的编译器编译通过' (-not ($log -match 'error CS')) ''; $log | Select-Object -First 30 | ForEach-Object { Say "     $_" } }
if (Test-Path $res) { Get-Content $res | ForEach-Object { Say "     $_" } }
foreach ($k in 'app', 'wallpaper', 'startup', 'shortcut') { Check "安装结果 $k" ((Test-Path $res) -and ((Get-Content $res) -match "^$k=ok")) }
Check '程序在跑' ([bool](App)); Check '开机自启写进去了' ([bool](RunKey)) (RunKey); Check '桌面图标在，只有一个' (@(Icons).Count -eq 1) "$(Icons)"; Check '壁纸换了' ((Wall) -ne $wall0) (Wall)
ErrLog '安装后'
Start-Sleep 6; Wins | ForEach-Object { Say "     窗口 [$($_.Title)] 可见=$($_.Vis) $($_.X),$($_.Y) $($_.W)x$($_.B) 样式=$($_.Ex)" }; Shot '刚装好'

Say '== 控制窗口'
$panel = Panels | Select-Object -First 1
Check '控制窗口开着' ([bool]$panel)
if ($panel) {
  $wa = [System.Windows.Forms.Screen]::PrimaryScreen.WorkingArea; Check '控制窗口整个在屏幕里' ($panel.Y -ge 0 -and $panel.Y + $panel.B -le $wa.Bottom + 8) "底边 $($panel.Y + $panel.B)，工作区到 $($wa.Bottom)"
  [W]::MoveWindow($panel.H, $wa.Right - $panel.W, 0, $panel.W, $panel.B, $true) | Out-Null; Start-Sleep 1
  [W]::SetForegroundWindow($panel.H) | Out-Null; $cl = [W]::Client($panel.H); $k = $cl[2] / 440.0; Say "     里面 $($cl -join ',')  放大 $k"
  $names = '放烟花', '推车送货', '年兽来了', '请财神', '叫舞狮', '奶奶扫地', '重看零点', '开饭啦'
  foreach ($i in 0, 7, 2, 3, 4, 5, 6, 1) {
    $x = $cl[0] + [int]((64 + 104 * ($i % 4)) * $k); $y = $cl[1] + [int]((320 + 100 * [math]::Floor($i / 4)) * $k)
    if (-not [W]::On($panel.H, $x, $y)) { Say "     $($names[$i]) 被别的窗口挡住了，先关掉再点"; [System.Windows.Forms.SendKeys]::SendWait('{ESC}'); Start-Sleep 1; [W]::SetWindowPos($panel.H, [IntPtr](-1), 0, 0, 0, 0, 3) | Out-Null; Start-Sleep 1 }
    Check "点得到$($names[$i])" ([W]::On($panel.H, $x, $y)); Click $x $y; [W]::SetCursorPos(420, 300) | Out-Null
    Start-Sleep 5; Shot "$($names[$i])-5秒"; Start-Sleep 6; Shot "$($names[$i])-11秒"; if ($i -eq 6) { Start-Sleep 7; Shot '零点-18秒'; Start-Sleep 7; Shot '零点-25秒'; Start-Sleep 13; Shot '零点-40秒'; Start-Sleep 18; Shot '零点-60秒' }; Start-Sleep 12; ErrLog $names[$i]; if (-not (App)) { Check "点了$($names[$i])以后还在跑" $false; break }
  }
  [W]::SetWindowPos($panel.H, [IntPtr](-2), 0, 0, 0, 0, 3) | Out-Null      # 上面可能置顶过，放回去，别压住贺年图
}

Say '== 另外两页'
if ($panel) {
  foreach ($q in @(@(220, '布置'), @(356, '其他'))) { Click ($cl[0] + [int]($q[0] * $k)) ($cl[1] + [int](228 * $k)); Start-Sleep 2; Shot "控制窗口-$($q[1])" }
  [W]::SetCursorPos($cl[0] + [int](220 * $k), $cl[1] + [int](400 * $k)) | Out-Null; 1..5 | ForEach-Object { [W]::mouse_event(0x800, 0, 0, [uint32]4294967176, [UIntPtr]::Zero); Start-Sleep -Milliseconds 120 }; Start-Sleep 1; Shot '控制窗口-其他-滚到底'
  1..5 | ForEach-Object { [W]::mouse_event(0x800, 0, 0, 120, [UIntPtr]::Zero); Start-Sleep -Milliseconds 120 }; Start-Sleep 1
  Click ($cl[0] + [int](84 * $k)) ($cl[1] + [int](228 * $k)); Start-Sleep 2
}

Say '== 贺年图'
Calm
if ($panel) {
  $x = $cl[0] + [int](220 * $k); $y = $cl[1] + [int](665 * $k); Check '「存一张贺年图」点得到' ([W]::On($panel.H, $x, $y)); Click $x $y; Start-Sleep 5
  $card = Wins | Where-Object { $_.Vis -and $_.Title -match '贺年图|New Year card' } | Select-Object -First 1; Check '贺年图窗口开了' ([bool]$card) "$($card.X),$($card.Y) $($card.W)x$($card.B)"
  if ($card) {
    Check '贺年图窗口整个在屏幕里' ($card.Y -ge -8 -and $card.Y + $card.B -le $wa.Bottom + 8) "底边 $($card.Y + $card.B)，工作区到 $($wa.Bottom)"; Shot '贺年图'
    $pics = [Environment]::GetFolderPath('MyPictures'); $had = @(Get-ChildItem $pics -Filter *.png -ErrorAction SilentlyContinue).FullName
    [W]::SetForegroundWindow($card.H) | Out-Null; $cc = [W]::Client($card.H); Click ($cc[0] + [int](90 * $k)) ($cc[1] + $cc[3] - [int](58 * $k)); Start-Sleep 1; [System.Windows.Forms.SendKeys]::SendWait('Hello from Windows'); Start-Sleep 2; Shot '贺年图-写了字'
    Calm; [W]::SetForegroundWindow($card.H) | Out-Null; Start-Sleep -Milliseconds 300; Click ($cc[0] + [int](90 * $k)) ($cc[1] + $cc[3] - [int](58 * $k)); [System.Windows.Forms.SendKeys]::SendWait('{END}')
    Set-Clipboard -Value " $([char]::ConvertFromUtf32(0x1F386))$([char]::ConvertFromUtf32(0x1F411))$([char]0x2764)$([char]0xFE0F)"; [System.Windows.Forms.SendKeys]::SendWait('^v'); Start-Sleep 2; Shot '贺年图-表情符号'
    Calm; [W]::SetForegroundWindow($card.H) | Out-Null; [System.Windows.Forms.SendKeys]::SendWait('{ENTER}'); Start-Sleep 5; Shot '贺年图-保存窗口'; Calm; [System.Windows.Forms.SendKeys]::SendWait('{ENTER}'); Start-Sleep 4; Shot '贺年图-存好了'
    $new = Get-ChildItem $pics -Filter *.png -ErrorAction SilentlyContinue | Where-Object { $had -notcontains $_.FullName } | Select-Object -First 1; Check '贺年图存进了“图片”文件夹' ([bool]$new) "$($new.Name)"
    if ($new) { $im = [System.Drawing.Image]::FromFile($new.FullName); Check '图是 1080x1440' ($im.Width -eq 1080 -and $im.Height -eq 1440) "$($im.Width)x$($im.Height)"; $im.Dispose(); Copy-Item $new.FullName (Join-Path $Out 'card.png') }
    [W]::PostMessageW($card.H, 0x10, [IntPtr]::Zero, [IntPtr]::Zero) | Out-Null; Start-Sleep 2; ErrLog '贺年图'; Check '关掉贺年图后程序还在' ([bool](App))
    $mb = { [int]((Get-Process CnyDesk | Measure-Object WorkingSet64 -Sum).Sum / 1MB) }; $m0 = & $mb
    1..10 | ForEach-Object { Click $x $y; Start-Sleep 2; $c = Wins | Where-Object { $_.Vis -and $_.Title -match '贺年图|New Year card' } | Select-Object -First 1; if ($c) { [W]::PostMessageW($c.H, 0x10, [IntPtr]::Zero, [IntPtr]::Zero) | Out-Null }; Start-Sleep 1 }
    Start-Sleep 4; $m1 = & $mb; Check '贺年图开关 10 次，内存没多占' ($m1 - $m0 -lt 40) "$m0 MB → $m1 MB"
  }
}

Say '== 改设置、桌面图标'
Calm
function Goods { $q = Get-ChildItem "$env:APPDATA\CnyDesk" -File -ErrorAction SilentlyContinue | Where-Object Name -notmatch 'log|tmp' | ForEach-Object { Get-Content $_.FullName } | Where-Object { $_ -match '^goods=' } | Select-Object -First 1; "$q" }
if ($panel) {
  $x = $cl[0] + [int](373 * $k); $y = $cl[1] + [int](612 * $k); Check '「地上的烟花」那行点得到' ([W]::On($panel.H, $x, $y)); Click $x $y; Start-Sleep 3; Shot '烟花改成多'; Check '设置存下来了' ((Goods) -eq 'goods=3') (Goods)
  [W]::PostMessageW($panel.H, 0x10, [IntPtr]::Zero, [IntPtr]::Zero) | Out-Null; Start-Sleep 2      # 点右上角的叉
  $open = { @(Panels).Count -gt 0 }
  Check '关掉控制窗口后程序还在' ((App) -and -not (& $open)); $lnk = Join-Path $desk "$(@(Icons)[0])"
  if (@(Icons).Count) { Start-Process -FilePath $lnk; Start-Sleep 5; Check '双击桌面图标能打开控制窗口' (& $open); Shot '双击桌面图标' }
}

Say '== 开一个记事本，看灯笼和春联'
$np = Start-Process notepad -PassThru; Start-Sleep 4; $np = Get-Process notepad -ErrorAction SilentlyContinue | Where-Object MainWindowHandle -ne 0 | Select-Object -First 1
if ($np) { [W]::MoveWindow($np.MainWindowHandle, 260, 170, 520, 380, $true) | Out-Null; [W]::SetForegroundWindow($np.MainWindowHandle) | Out-Null; Panels | ForEach-Object { [W]::ShowWindow($_.H, 6) | Out-Null }; Start-Sleep 6; Shot '记事本'; [W]::MoveWindow($np.MainWindowHandle, 330, 230, 520, 380, $true) | Out-Null; Start-Sleep 1; Shot '拖动记事本' }

Say '== 地上的烟花，逐个点'
for ($x = 60; $x -lt 760; $x += 46) { Click $x ([System.Windows.Forms.Screen]::PrimaryScreen.WorkingArea.Bottom - 9) }; Start-Sleep -Milliseconds 1500; Shot '地上点一遍'; Start-Sleep 3; Shot '地上点一遍-后'; ErrLog '点地上'

Say '== 全屏时藏起来'
$f = New-Object System.Windows.Forms.Form; $f.FormBorderStyle = 'None'; $f.BackColor = 'SeaGreen'; $f.Bounds = [System.Windows.Forms.Screen]::PrimaryScreen.Bounds; $f.StartPosition = 'Manual'; $f.Show(); $f.Activate(); [W]::SetForegroundWindow($f.Handle) | Out-Null
1..60 | ForEach-Object { [System.Windows.Forms.Application]::DoEvents(); Start-Sleep -Milliseconds 100 }; Shot '全屏中'
$b = [System.Windows.Forms.Screen]::PrimaryScreen.Bounds; $im = New-Object System.Drawing.Bitmap $b.Width, $b.Height; $g = [System.Drawing.Graphics]::FromImage($im); $g.CopyFromScreen(0, 0, 0, 0, $im.Size); $dirty = 0; for ($x = 5; $x -lt $b.Width; $x += 9) { for ($y = 5; $y -lt $b.Height; $y += 9) { $c = $im.GetPixel($x, $y); if ([math]::Abs($c.R - 46) + [math]::Abs($c.G - 139) + [math]::Abs($c.B - 87) -gt 30) { $dirty++ } } }; Check '全屏画面上没有小人' ($dirty -lt 12) "露出来 $dirty 个点"
$f.Close(); [System.Windows.Forms.Application]::DoEvents(); Start-Sleep 5; Shot '退出全屏后'

Say '== 占用（跑 60 秒）'
$a = App; if ($a) { $c0 = $a.TotalProcessorTime.TotalSeconds; Start-Sleep 60; $a.Refresh(); $cpu = ($a.TotalProcessorTime.TotalSeconds - $c0) / 60 * 100; Say ("     CPU {0:0.0}%（一个核算 100%，这台有 {1} 个核） 内存 {2:0} MB  句柄 {3}" -f $cpu, [Environment]::ProcessorCount, ($a.PrivateMemorySize64 / 1MB), $a.HandleCount) }
ErrLog '跑了一阵'
Say '== 再装一遍（覆盖安装），这次当成中文系统'
$env:CNY_LANG = 'zh'; Remove-Item $res -ErrorAction SilentlyContinue; RunBat $inst '再装一遍' { Test-Path $res } 90; Check '覆盖安装成功' ((Test-Path $res) -and ((Get-Content $res) -match '^app=ok')); $cnt = @(Get-Process CnyDesk -ErrorAction SilentlyContinue).Count; Check '只有一个在跑' ($cnt -eq 1) "$cnt 个"; Start-Sleep 3; Check '重装后设置还在' ((Goods) -eq 'goods=3') (Goods); Check '换成中文图标，旧的不留' (@(Icons).Count -eq 1 -and @(Icons)[0] -eq '除夕桌面.lnk') "$(Icons)"; Shot '中文界面'; ErrLog '中文'; $env:CNY_LANG = $null

Say '== 卸载'
if ($np) { Stop-Process -Id $np.Id -Force -ErrorAction SilentlyContinue }
RunBat $unin '卸载完' { -not (Test-Path "$env:LOCALAPPDATA\CnyDesk") } 60
Check '程序停了' (-not (App)); Check '自启取消了' (-not (RunKey)); Check '桌面图标删了' (@(Icons).Count -eq 0) "$(Icons)"; Check '程序文件夹删了' (-not (Test-Path "$env:LOCALAPPDATA\CnyDesk")); Check '设置文件夹删了' (-not (Test-Path "$env:APPDATA\CnyDesk")); Check '壁纸换回来了' ((Wall) -eq $wall0) "现在 $(Wall)"
Start-Sleep 2; Shot '卸载后'
Say "== 完：$script:bad 项不对"
if ($script:bad) { exit 1 }
