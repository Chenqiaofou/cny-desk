# 打包：把 src/*.cs 复制进 pkg/files/src（带 BOM），再打成 zip 放到“发布包”里
# 文件名用 UTF-8 并带上标记（zip 的第 11 位，Python 遇到非英文名字会自动加）：Windows 8 以后自带的解压、7-Zip、WinRAR、Bandizip、Mac 都认，
# 中文和英文系统解出来都不会乱码。以前用 GBK，英文系统上会变成一串怪字符
import os, shutil, sys, zipfile
root = os.path.dirname(os.path.abspath(__file__))
pkg = os.path.join(root, "pkg")
SRC = ["Lang", "Px", "Sim", "Fire", "Pets", "Fest", "Goods", "Decor", "Draw", "DrawPets", "Wall", "Sound", "Pace", "PanelUI", "Card", "Panel", "Win"]

# 两个 bat 里的编译列表、src 文件夹、这里的列表，三处必须一样
have = sorted(f[:-3] for f in os.listdir(os.path.join(root, "src")) if f.endswith(".cs"))
if have != sorted(SRC): sys.exit("src 里的文件和打包列表不一样：" + str(set(have) ^ set(SRC)))
INSTALL, UNINSTALL = "一键安装 Install.bat", "卸载 Uninstall.bat"
for b in (INSTALL, UNINSTALL):
    raw = open(os.path.join(pkg, b), "rb").read()
    t = raw.decode("gbk")
    if raw.count(b"\n") != raw.count(b"\r\n"): sys.exit(b + " 换行不是 CRLF")
    for f in SRC:
        if '"files\\src\\%s.cs"' % f not in t: sys.exit(b + " 的编译列表少了 " + f + ".cs")

dst = os.path.join(pkg, "files", "src")
shutil.rmtree(dst, ignore_errors=True); os.makedirs(dst)
for f in SRC:
    t = open(os.path.join(root, "src", f + ".cs"), encoding="utf-8-sig").read()
    open(os.path.join(dst, f + ".cs"), "w", encoding="utf-8-sig", newline="").write(t)

TOP = "除夕桌面 CnyDesk"
out = os.path.join(root, "发布包", "除夕桌面Windows版.zip")
os.makedirs(os.path.dirname(out), exist_ok=True)
tmp = out + ".tmp"
order = [(INSTALL, pkg), ("使用说明.txt", pkg), ("README.txt", pkg), (UNINSTALL, pkg), ("files/cny.ico", pkg)] + [("files/src/" + f + ".cs", pkg) for f in SRC] + [("files/LICENSE", None), ("files/NOTICE", None)]
with zipfile.ZipFile(tmp, "w", zipfile.ZIP_DEFLATED) as z:
    for rel, base in order:
        name = TOP + "/" + rel
        src = os.path.join(base, rel) if base else os.path.join(root, os.path.basename(rel))
        zi = zipfile.ZipInfo.from_file(src, name)
        zi.compress_type = zipfile.ZIP_DEFLATED
        with open(src, "rb") as fh:
            z.writestr(zi, fh.read())
os.replace(tmp, out)
print(out, os.path.getsize(out))
