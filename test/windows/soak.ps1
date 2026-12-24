# 在真的 Windows 上开 30 分钟，每分钟记一次内存和处理器。顺便量安装每一步用了几秒、右键点小人能不能出菜单
# 用法：./test/windows/soak.ps1 -Out soak -Minutes 30      结果：report.txt、soak.csv、每 5 分钟一张截图
param([string]$Out = 'soak', [int]$Minutes = 30)
$ErrorActionPreference = 'Stop'
New-Item -ItemType Directory -Force $Out | Out-Null; $Out = (Resolve-Path $Out).Path
$report = Join-Path $Out 'report.txt'; $csv = Join-Path $Out 'soak.csv'; $script:bad = 0; $script:n = 0
function Say($s) { Write-Host $s; Add-Content -Path $report -Value $s -Encoding utf8 }
function Check($name, $ok, $more = '') { if ($ok) { Say "  OK   $name $more" } else { $script:bad++; Say "  FAIL $name $more" } }
Add-Type -AssemblyName System.Windows.Forms, System.Drawing
Add-Type @'
using System; using System.Runtime.InteropServices; using System.Text;
public static class Q {
  public struct R { public int L, T, Rt, B; }
  public struct Pt { public int X, Y; }
  public delegate bool P(IntPtr h, IntPtr l);
  [DllImport("user32.dll")] public static extern bool SetProcessDpiAwarenessContext(IntPtr v);
  [DllImport("user32.dll")] public static extern bool SetCursorPos(int x, int y);
  [DllImport("user32.dll")] public static extern void mouse_event(uint f, int x, int y, uint d, UIntPtr e);
  [DllImport("user32.dll")] public static extern bool GetWindowRect(IntPtr h, out R r);
  [DllImport("user32.dll")] public static extern bool IsWindowVisible(IntPtr h);
  [DllImport("user32.dll")] public static extern uint GetWindowThreadProcessId(IntPtr h, out uint p);
  [DllImport("user32.dll")] public static extern int GetWindowLongW(IntPtr h, int i);
  [DllImport("user32.dll")] public static extern IntPtr WindowFromPoint(Pt p);
  [DllImport("user32.dll")] public static extern bool PostMessageW(IntPtr h, uint m, IntPtr w, IntPtr l);
  [DllImport("user32.dll")] public static extern bool EnumWindows(P p, IntPtr l);
  [DllImport("user32.dll")] public static extern uint GetGuiResources(IntPtr process, uint kind);
  [StructLayout(LayoutKind.Sequential)] public struct Bar { public int Size; public IntPtr H; public uint Msg, Edge; public R Rc; public IntPtr L; }
  [DllImport("shell32.dll")] public static extern IntPtr SHAppBarMessage(uint m, ref Bar b);
  [DllImport("user32.dll", CharSet = CharSet.Unicode)] public static extern IntPtr FindWindowW(string c, string t);
  // 开、关“自动隐藏任务栏”，跟在设置里打勾一样
  public static void AutoHide(bool on) { var b = new Bar(); b.Size = Marshal.SizeOf(typeof(Bar)); b.H = FindWindowW("Shell_TrayWnd", null); b.L = (IntPtr)(on ? 1 : 0); SHAppBarMessage(10, ref b); }
  public static uint Owner(int x, int y) { var p = new Pt(); p.X = x; p.Y = y; uint q; GetWindowThreadProcessId(WindowFromPoint(p), out q); return q; }
  // 这个程序现在看得见的窗口，一行一个：句柄|是不是透明层|左|上|宽|高
  public static string Seen(uint pid) { var o = new StringBuilder(); EnumWindows(delegate(IntPtr h, IntPtr l) { uint q; GetWindowThreadProcessId(h, out q); if (q != pid || !IsWindowVisible(h)) return true; R r; GetWindowRect(h, out r); o.Append(h.ToInt64()).Append('|').Append((GetWindowLongW(h, -20) & 0x80000) != 0 ? 1 : 0).Append('|').Append(r.L).Append('|').Append(r.T).Append('|').Append(r.Rt - r.L).Append('|').Append(r.B - r.T).Append('\n'); return true; }, IntPtr.Zero); return o.ToString(); }
}
'@
[Q]::SetProcessDpiAwarenessContext([IntPtr](-4)) | Out-Null
function Shot($name) {
  $script:n++; $b = [System.Windows.Forms.SystemInformation]::VirtualScreen; $im = New-Object System.Drawing.Bitmap $b.Width, $b.Height; $g = [System.Drawing.Graphics]::FromImage($im)
  try { $g.CopyFromScreen($b.X, $b.Y, 0, 0, $im.Size); $im.Save((Join-Path $Out ('{0:00}-{1}.png' -f $script:n, $name)), [System.Drawing.Imaging.ImageFormat]::Png) } catch { Say "  截图失败 $name $_" }
  $g.Dispose(); $im.Dispose()
}
function App { Get-Process CnyDesk -ErrorAction SilentlyContinue | Sort-Object StartTime | Select-Object -First 1 }      # 装的时候会多开一个自己画壁纸，早的那个才是
function Seen { $a = App; if (-not $a) { return @() }; @([Q]::Seen([uint32]$a.Id).Trim() -split "`n" | Where-Object { $_ } | ForEach-Object { $q = $_ -split '\|'; [pscustomobject]@{ H = [IntPtr][int64]$q[0]; Layer = $q[1] -eq '1'; X = [int]$q[2]; Y = [int]$q[3]; W = [int]$q[4]; B = [int]$q[5] } }) }
function Panel { Seen | Where-Object { -not $_.Layer -and $_.W -gt 300 -and $_.W -lt 900 -and $_.B -gt 400 } | Select-Object -First 1 }
function Wall { (Get-ItemProperty 'HKCU:\Control Panel\Desktop').WallPaper }
function Press($x, $y, $down, $up) { [Q]::SetCursorPos($x, $y) | Out-Null; Start-Sleep -Milliseconds 300; [Q]::mouse_event($down, 0, 0, 0, [UIntPtr]::Zero); Start-Sleep -Milliseconds 80; [Q]::mouse_event($up, 0, 0, 0, [UIntPtr]::Zero) }
function Calm { Get-Process wsl -ErrorAction SilentlyContinue | Stop-Process -Force -ErrorAction SilentlyContinue }

$os = Get-CimInstance Win32_OperatingSystem; Say "$($os.Caption) $($os.Version) $env:PROCESSOR_ARCHITECTURE  $([Environment]::ProcessorCount) 个核  屏幕 $([System.Windows.Forms.SystemInformation]::VirtualScreen)"
$tmp = if ($env:RUNNER_TEMP) { $env:RUNNER_TEMP } else { $env:TEMP }
$zip = Get-ChildItem '发布包' -Filter '*Windows*.zip' | Select-Object -First 1; $dir = Join-Path $tmp 'cny-soak'; & 7z x -y "-o$dir" $zip.FullName | Out-Null; $top = (Get-ChildItem $dir -Directory | Select-Object -First 1).FullName
$inst = (Get-ChildItem -LiteralPath $top -Filter '一键安装*.bat' | Select-Object -First 1).FullName
Get-Process msedge, ServerManager, WWAHost, UserOOBEBroker, CloudExperienceHostBroker -ErrorAction SilentlyContinue | Stop-Process -Force; (New-Object -ComObject Shell.Application).MinimizeAll(); Start-Sleep 2

Say '== 安装，从双击开始算'
$dest = "$env:LOCALAPPDATA\CnyDesk"; $res = "$dest\install_result.txt"; $wall0 = Wall; $sw = [System.Diagnostics.Stopwatch]::StartNew(); $at = [ordered]@{}
function Mark($k, $v) { if ($v -and -not $at.Contains($k)) { $at[$k] = [math]::Round($sw.Elapsed.TotalSeconds, 1) } }
$bat = Start-Process cmd.exe -ArgumentList '/c', "`"$inst`"" -WorkingDirectory $top -PassThru; $shots = 1, 3, 6, 10, 15, 20, 30
while ($sw.Elapsed.TotalSeconds -lt 120) {
  Mark '开始编译' ([bool](Get-Process csc -ErrorAction SilentlyContinue)); $a = App; Mark '编译好、程序启动' ([bool]$a)
  if ($a) { Mark '灯笼小人出来' (@(Seen | Where-Object Layer).Count -gt 0); Mark '控制窗口出来' ([bool](Panel)) }
  Mark '壁纸换好' ((Wall) -ne $wall0); Mark '安装窗口说装好了' (Test-Path $res)
  if ($at.Contains('灯笼小人出来') -and $shots.Count -and $sw.Elapsed.TotalSeconds - $at['灯笼小人出来'] -ge $shots[0]) { Shot "出来后-$($shots[0])秒"; $shots = @($shots | Select-Object -Skip 1) }
  if (-not $shots.Count -and (Test-Path $res)) { break }
  Start-Sleep -Milliseconds 100
}
foreach ($k in $at.Keys) { Say ("     {0,6:0.0} 秒  {1}" -f $at[$k], $k) }
if (Test-Path $res) { Get-Content $res | ForEach-Object { Say "     $_" } }
foreach ($k in 'app', 'wallpaper', 'startup', 'shortcut') { Check "安装结果 $k" ((Test-Path $res) -and [bool]((Get-Content $res) -match "^$k=ok")) }
if (-not $bat.HasExited) { Stop-Process -Id $bat.Id -Force }
$a = App; if (-not $a) { Say '程序没起来，后面不测了'; exit 1 }; $id = $a.Id

# 贴着这条横线扫一遍，找第一个能点到我们东西的地方（小人、地上的烟花、饭桌）
function Ground($y) {
  for ($try = 0; $try -lt 4; $try++) {
    for ($x = 40; $x -lt $wa.Right - 40; $x += 14) { [Q]::SetCursorPos($x, $y) | Out-Null; Start-Sleep -Milliseconds 70; if ([Q]::Owner($x, $y) -eq $id) { $p = Panel; if (-not $p -or $x -lt $p.X -or $x -gt $p.X + $p.W -or $y -gt $p.Y + $p.B) { return $x } } }
  }
  return $null
}

Say '== 右键点小人'
$wa = [System.Windows.Forms.Screen]::PrimaryScreen.WorkingArea; $full = [System.Windows.Forms.Screen]::PrimaryScreen.Bounds; $hit = Ground ($wa.Bottom - 28)
Check '地上找到能点的' ([bool]$hit) "x=$hit"
if ($hit) {
  $old = @(Seen).H; Press $hit ($wa.Bottom - 28) 0x0008 0x0010; Start-Sleep 1; $menu = Seen | Where-Object { $old -notcontains $_.H } | Select-Object -First 1; Check '右键出菜单' ([bool]$menu) "$($menu.X),$($menu.Y) $($menu.W)x$($menu.B)"; Shot '右键菜单'
  if ($menu) { Start-Sleep 5; Shot '右键菜单-6秒后'; Check '菜单没有自己没掉' ([bool](Seen | Where-Object { $_.H -eq $menu.H })); [System.Windows.Forms.SendKeys]::SendWait('{ESC}'); Start-Sleep 1; Check '按 Esc 菜单收起' (-not (Seen | Where-Object { $_.H -eq $menu.H })) }
}
$p = Panel; if ($p) { [Q]::PostMessageW($p.H, 0x10, [IntPtr]::Zero, [IntPtr]::Zero) | Out-Null }; Start-Sleep 2      # 关掉控制窗口，跟平时挂着一样

Say '== 任务栏自动隐藏'
if ($wa.Bottom -lt $full.Bottom) {
  [Q]::AutoHide($true); [Q]::SetCursorPos(420, 300) | Out-Null; Start-Sleep 8; Shot '任务栏自动隐藏'; $low = Ground ($full.Bottom - 20); Check '小人、烟花都落到屏幕最底下' ([bool]$low) "x=$low"
  [Q]::SetCursorPos(500, $full.Bottom - 1) | Out-Null; Start-Sleep 2; Shot '任务栏弹出来'; $bar = [Q]::Owner(500, $full.Bottom - 12); Check '弹出来的任务栏点得到' ($bar -ne $id)
  [Q]::AutoHide($false); [Q]::SetCursorPos(420, 300) | Out-Null; Start-Sleep 8; Shot '任务栏放回来'; $up = Ground ($wa.Bottom - 20); Check '又回到任务栏上面站好' ([bool]$up) "x=$up"
} else { Say '     这台没有任务栏，跳过' }

Say "== 开 $Minutes 分钟"
Set-Content -Path $csv -Value '分钟,处理器%(一个核算100),桌面合成dwm%,私有内存MB,占用内存MB,句柄,GDI,USER,线程,看得见的透明层' -Encoding utf8BOM
function Cpu($name) { $s = 0.0; Get-Process $name -ErrorAction SilentlyContinue | ForEach-Object { try { $s += $_.TotalProcessorTime.TotalSeconds } catch { } }; $s }
$rows = @(); $clock = [System.Diagnostics.Stopwatch]::StartNew(); $c0 = Cpu CnyDesk; $d0 = Cpu dwm; $t0 = 0.0
for ($m = 1; $m -le $Minutes; $m++) {
  if ($m % 2 -eq 0) { for ($x = 60; $x -lt $wa.Right - 60; $x += 120) { Press $x ($wa.Bottom - 9) 0x0002 0x0004 }; [Q]::SetCursorPos(420, 300) | Out-Null }      # 隔一分钟去地上点一遍，跟有人在玩一样
  while ($clock.Elapsed.TotalSeconds -lt $m * 60) { Start-Sleep -Milliseconds 200 }
  Calm; $a = Get-Process -Id $id -ErrorAction SilentlyContinue; if (-not $a) { Check "第 $m 分钟程序还在" $false; break }
  $t1 = $clock.Elapsed.TotalSeconds; $c1 = Cpu CnyDesk; $d1 = Cpu dwm; $w = $t1 - $t0
  $r = [pscustomobject]@{ M = $m; Cpu = ($c1 - $c0) / $w * 100; Dwm = ($d1 - $d0) / $w * 100; Mem = $a.PrivateMemorySize64 / 1MB; Ws = $a.WorkingSet64 / 1MB; Hnd = $a.HandleCount; Gdi = [Q]::GetGuiResources($a.Handle, 0); Usr = [Q]::GetGuiResources($a.Handle, 1); Thr = $a.Threads.Count; Lay = @(Seen | Where-Object Layer).Count }
  $rows += $r; $line = '{0},{1:0.0},{2:0.0},{3:0.0},{4:0.0},{5},{6},{7},{8},{9}' -f $r.M, $r.Cpu, $r.Dwm, $r.Mem, $r.Ws, $r.Hnd, $r.Gdi, $r.Usr, $r.Thr, $r.Lay; Add-Content -Path $csv -Value $line -Encoding utf8; Say "     $line"
  $c0 = $c1; $d0 = $d1; $t0 = $t1; if ($m % 5 -eq 0) { Shot "第$($m)分钟" }
}

Say '== 前后比'
if ($rows.Count -ge 15) {
  function Avg($set, $k) { ($set | Measure-Object $k -Average).Average }
  $x = $rows | Select-Object -Skip 4 -First 5; $y = $rows | Select-Object -Last 5      # 头几分钟在热身，从第 5 分钟开始比
  foreach ($q in @(@('Mem', '私有内存', 40, 'MB'), @('Hnd', '句柄', 80, '个'), @('Gdi', 'GDI 对象', 30, '个'), @('Usr', 'USER 对象', 20, '个'), @('Thr', '线程', 8, '个'))) { $u = Avg $x $q[0]; $v = Avg $y $q[0]; Check "$($q[1])没越涨越多" ($v - $u -lt $q[2]) ('{0:0.0} → {1:0.0} {2}' -f $u, $v, $q[3]) }
  $u = Avg $x 'Cpu'; $v = Avg $y 'Cpu'; Check '处理器占用没越来越高' ($v -lt $u * 1.6 + 5) ('{0:0.0}% → {1:0.0}%，平均 {2:0.0}%' -f $u, $v, (Avg $rows 'Cpu'))
  Check '画面一直在，没自己藏起来' (@($rows | Where-Object Lay -eq 0).Count -eq 0)
} else { Check '跑够 15 分钟' $false }
Check '还是同一个程序在跑' ([bool](Get-Process -Id $id -ErrorAction SilentlyContinue))
$f = "$env:APPDATA\CnyDesk\error.log"; Check '没有出错记录' (-not (Test-Path $f)); if (Test-Path $f) { Get-Content $f -Encoding utf8 -TotalCount 60 | ForEach-Object { Say "     $_" }; Copy-Item $f (Join-Path $Out 'error.log') }
Get-Process CnyDesk -ErrorAction SilentlyContinue | Stop-Process -Force
Say "== 完：$script:bad 项不对"
if ($script:bad) { exit 1 }
