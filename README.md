# 🏮 CnyDesk

English | [简体中文](README.zh-CN.md)

**Chinese New Year’s Eve on your desktop, for Windows and Mac.**

<p><img src="docs/hero.svg" width="100%" alt="One take across a desktop on Chinese New Year’s Eve. A boy lights a firework, the mouse clicks a string of firecrackers and throws one at the Nian, a red packet opens, and at midnight fireworks fill the screen."></p>

Lanterns hang from your windows, red couplets line their sides, and small friends set off fireworks by themselves. At midnight on New Year’s Eve, every screen lights up. 2027 is the Year of the Sheep, and it starts on **February 6**.

## Download

Get the file for your computer from [Releases](https://github.com/chen256843-arch/cny-desk/releases/latest).

**Windows 10 and 11** · `CnyDesk-Windows.zip`

**Unzip it first** (right-click → **Extract All**). Then double-click `一键安装.bat` (install) and wait about ten seconds. If Windows shows a blue "Windows protected your PC" box, choose **More info → Run anyway**.

- There is no ready-made exe. The installer builds the app on your computer from the source in this repository, with the .NET Framework compiler that comes with Windows.
- It starts with Windows and changes your wallpaper. The old wallpaper is backed up, and `卸载.bat` (uninstall) puts it back.

**Mac with Apple silicon, macOS 14 or later** · `CnyDesk-Mac.dmg`

Open the disk image, drag the lantern icon into 应用程序 (Applications), then open the app from there. The app is not notarized by Apple, so the first time macOS will stop it. Go to **System Settings → Privacy & Security** and choose **Open Anyway**.

- Click the small lantern in the menu bar to open the control window.
- The New Year wallpaper and starting at login are off until you turn them on there.
- It asks for no permissions.

The app is in Chinese. It does not go online and collects nothing.

## What it does

<p><img src="docs/fireworks.svg" width="100%" alt="A boy in a tiger hat carries in a firework, lights it with incense, runs off covering his ears, and everyone looks up and cheers."></p>

There are ten kinds of fireworks, including a sheep and the characters 福 (luck) and 羊 (sheep). See an unlit one on the ground? Click its fuse before they get there.

<p><img src="docs/crackers.svg" width="100%" alt="The mouse clicks the fuse of a string of firecrackers. They go off from the bottom up, red paper piles up on a window, and dragging the window shakes it off."></p>

<p><img src="docs/nian.svg" width="100%" alt="A purple Nian monster tiptoes toward the New Year dinner. A girl lifts firecrackers on a bamboo pole and the Nian runs away covering its ears."></p>

In the old story, a beast called the Nian comes out on New Year’s Eve and is afraid of loud noises. You can also throw a popper at it, or feed it a dumpling and see what happens.

<p><img src="docs/midnight.svg" width="100%" alt="A countdown reaches one, then fireworks fill the screen around the words Happy New Year in Chinese, and four small friends bow."></p>

It plays by itself on February 5, 2027, and you can replay it any time. The words say “Happy New Year” and “Good luck in the Year of the Sheep”.

<p><img src="docs/wealth.svg" width="100%" alt="The God of Wealth floats past on a cloud and drops red packets and gold. Two clicks open them and lucky wishes in Chinese pop out."></p>

The first wish here means “may you prosper”, the second “may your wishes come true”.

<p><img src="docs/decor.svg" width="100%" alt="The mouse brushes along a string of lanterns and they swing. A click turns the character for luck upside down, and the red couplets beside the window change three times."></p>

Turning 福 upside down is an old pun: “upside down” sounds like “arrived”, so luck has arrived.

<p><img src="docs/friends.svg" width="100%" alt="The mouse lifts a boy, who kicks in the air. When released he opens a red paper umbrella and floats down."></p>

Click one to say hello.

<p><img src="docs/guests.svg" width="100%" alt="Three buttons: a lion comes in and dances, a grandmother sweeps up the red paper, and fireworks go up."></p>

The buttons are in the control window. This is the real one, on a Mac:

<p align="center"><img src="docs/panel.png" width="320" alt="The control window. Six big buttons: fireworks, the Nian, the God of Wealth, lion dance, sweeping up and replay midnight. Below them, how many friends, how big and how often."></p>

<p><img src="docs/quiet.svg" width="100%" alt="A video goes full screen and the lanterns, couplets and characters disappear. They return when it is closed."></p>

On battery it drops to 30 frames a second. You can also choose which displays it uses.

There are a few more surprises. Those are for you to find.

*These animations are drawn, with the buttons in English. The characters are the ones in the app. The desktop below comes straight from the app’s own drawing code.*

<p><img src="docs/desktop.jpg" width="100%" alt="A whole desktop on New Year’s Eve: lanterns, couplets, firecrackers, snowy houses, a sheep-shaped firework and the God of Wealth on his cloud."></p>

## Build it yourself

```bash
python3 pack.py                 # Windows zip
bash mac/打包Mac应用.sh zip       # Mac app and zip (needs Xcode and the .NET 8 SDK)
bash test/sim/run.sh check      # run the simulation tests
```

The scene itself is C# in `src/` and is shared by both versions. `mac/` holds the Mac window, menu bar and drawing code. The scripts look for the .NET 8 SDK in `~/.dotnet`.

## Credits and license

- The code is [MIT licensed](LICENSE). Third-party notes are in [NOTICE](NOTICE).
- All the art, the wallpaper and the sounds are drawn or made by the program itself.
- The see-through, click-through window on Windows follows [desktop-snow](https://github.com/kunmumu/desktop-snow) (MIT). The way things pile up on windows started from [SnowTale](https://github.com/zeyu-snowtale/SnowTale) (MIT).
- Prefer Christmas? Try [XmasDesk](https://github.com/chen256843-arch/xmas-desk-windows). The two can run side by side on Windows.
