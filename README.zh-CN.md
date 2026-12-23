# 🏮 除夕桌面（CnyDesk）

[English](README.md) | 简体中文

**把除夕夜搬到你的电脑桌面上，Windows 和 Mac 都能用。**

<p><img src="docs/hero-zh.svg" width="100%" alt="一镜到底看除夕夜的桌面：小男孩点烟花，鼠标点响鞭炮、甩摔炮吓跑年兽、点开财神撒的红包，零点满屏烟花，新年快乐。"></p>

窗口上挂灯笼、两边贴春联，小人自己跑出来放烟花。除夕零点一到，满屏烟花给你拜年。2027 年是羊年，除夕是 **2 月 5 日**。

## 下载安装

到 [Releases](https://github.com/chen256843-arch/cny-desk/releases/latest) 下载对应的文件。

**Windows 10 / 11** · `CnyDesk-Windows.zip`

**先解压**（右键 → 全部解压缩），再双击 `一键安装.bat`，等十几秒。弹出蓝色“Windows 已保护你的电脑”时，点“更多信息” → “仍要运行”。

- 压缩包里没有现成的 exe，是用 Windows 自带的 .NET Framework 4.8 编译器在你电脑上现编出来的，代码全在这里能看
- 开机自动启动，会换壁纸。原来的壁纸会先备份，双击 `卸载.bat` 就换回去

**Mac（Apple 芯片，macOS 14 以上）** · `CnyDesk-Mac.dmg`

双击打开，把小灯笼图标拖进“应用程序”，再到“应用程序”里打开它。它没有经过苹果公证，第一次会被拦下：到“系统设置 → 隐私与安全性”，点“仍要打开”。

- 点菜单栏上的小灯笼，打开控制窗口
- 除夕壁纸和开机自动启动默认都是关的，想要就在控制窗口里打开
- 不要任何系统权限

不联网，不收集任何东西。详细玩法见使用说明：[Windows](pkg/使用说明.txt)、[Mac](mac/使用说明.txt)。

## 看图认功能

<p><img src="docs/fireworks-zh.svg" width="100%" alt="戴虎头帽的小男孩抱来烟花筒，拿香点着，捂着耳朵跑开，大家抬头看烟花、拍手欢呼。"></p>

一共 10 种烟花，有羊头、“福”字和“羊”字。地上有没点着的烟花筒，可以抢在小人前面点。

<p><img src="docs/crackers-zh.svg" width="100%" alt="鼠标点一下鞭炮的引线，鞭炮从下往上炸响，碎红堆在窗口顶上，拖动窗口就全抖下来。"></p>

<p><img src="docs/nian-zh.svg" width="100%" alt="紫色的年兽踮着脚溜向年夜饭，小女孩举起竹竿放鞭炮，年兽捂着耳朵逃跑了。"></p>

也可以拿饭桌旁边的摔炮砸它，或者喂它饺子，看看会怎样。

<p><img src="docs/midnight-zh.svg" width="100%" alt="倒数三、二、一，满屏烟花，中间写着新年快乐、羊年大吉，四个小人排成一排拜年。"></p>

2027 年 2 月 5 日晚上自动开始。平时想看，点控制窗口里的“重看零点”。

<p><img src="docs/wealth-zh.svg" width="100%" alt="财神踩着祥云飘过，撒下红包和元宝，点开红包蹦出恭喜发财、心想事成。"></p>

<p><img src="docs/decor-zh.svg" width="100%" alt="鼠标划过一串灯笼，灯笼依次摇晃。点一下福字，它转半圈倒过来，福到了。窗口两边的春联换了三副。"></p>

横批和上下联都能自己写。

<p><img src="docs/friends-zh.svg" width="100%" alt="鼠标把小男孩拎起来，他在空中乱蹬，松手后撑开红色油纸伞慢慢飘下来。"></p>

点一下会跟你互动。

<p><img src="docs/guests-zh.svg" width="100%" alt="三个按钮：舞狮进来跳几下，奶奶拿扫帚把碎红扫走，再放一场烟花。"></p>

按钮都在控制窗口里，还有年兽、请财神和重看零点。真正的控制窗口长这样（Mac 版）：

<p align="center"><img src="docs/panel.png" width="320" alt="控制窗口：放烟花、年兽来了、请财神、叫舞狮、奶奶扫地、重看零点六个大按钮，下面调小伙伴多少、个头、多久来一次。"></p>

<p><img src="docs/quiet-zh.svg" width="100%" alt="视频全屏播放时，灯笼、春联和小人都消失；退出全屏后又回来。"></p>

用电池时自动降到 30 帧。也能选显示在哪块屏幕上。

还有几个小彩蛋，留着自己发现。

*这些动画是画出来的，角色用的是程序里真正的那一套。下面这张是程序自己画出来的画面。*

<p><img src="docs/desktop.jpg" width="100%" alt="除夕夜的整个桌面：灯笼、春联、鞭炮、雪地里的房子、羊头烟花，财神踩着云飘进来。"></p>

## 自己打包、测试

```bash
python3 pack.py                 # Windows 安装包
bash mac/打包Mac应用.sh zip       # Mac 应用和压缩包（要有 Xcode 和 .NET 8 SDK）
bash test/sim/run.sh check      # 跑模拟测试
```

画面和玩法都在 `src/`（C#），两个版本共用。`mac/` 里是 Mac 的窗口、菜单栏和绘图。脚本会到 `~/.dotnet` 找 .NET 8 SDK。

## 致谢和许可

- 代码：MIT 许可，见 [LICENSE](LICENSE)；第三方说明见 [NOTICE](NOTICE)
- 角色、壁纸、文字和声音都是程序自己画、自己合成的
- Windows 的透明窗口和点击穿透参考 [desktop-snow](https://github.com/kunmumu/desktop-snow)（MIT），窗口上的堆积玩法参考 [SnowTale](https://github.com/zeyu-snowtale/SnowTale)（MIT）
- 喜欢圣诞的话，可以看看[圣诞桌面](https://github.com/chen256843-arch/xmas-desk-windows)，在 Windows 上能和它一起开
