# 打包：把 src/*.cs 复制进 pkg/files/src（带 BOM），再打成 zip 放到“发布包”里
# 文件名防乱码：主文件名用 GBK（中文 Windows 自带的解压按 GBK 读），
# 另外每个文件再带一份 UTF-8 文件名（Info-ZIP 0x7075 扩展字段）：7-Zip、WinRAR、Bandizip、Mac 解压都优先用它
import os, shutil, struct, sys, zipfile, zlib
root = os.path.dirname(os.path.abspath(__file__))
pkg = os.path.join(root, "pkg")
SRC = ["Px", "Sim", "Fire", "Pets", "Fest", "Goods", "Decor", "Draw", "DrawPets", "Wall", "Sound", "PanelUI", "Panel", "Win"]

# 两个 bat 里的编译列表、src 文件夹、这里的列表，三处必须一样
have = sorted(f[:-3] for f in os.listdir(os.path.join(root, "src")) if f.endswith(".cs"))
if have != sorted(SRC): sys.exit("src 里的文件和打包列表不一样：" + str(set(have) ^ set(SRC)))
for b in ("一键安装.bat", "卸载.bat"):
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

_orig = zipfile.ZipInfo._encodeFilenameFlags
def _gbk(self):
    try: return self.filename.encode("gbk"), self.flag_bits & ~0x800
    except UnicodeEncodeError: return _orig(self)
zipfile.ZipInfo._encodeFilenameFlags = _gbk

TOP = "除夕桌面Windows版"
out = os.path.join(root, "发布包", TOP + ".zip")
os.makedirs(os.path.dirname(out), exist_ok=True)
tmp = out + ".tmp"
order = [("一键安装.bat", pkg), ("使用说明.txt", pkg), ("卸载.bat", pkg), ("files/cny.ico", pkg)] + [("files/src/" + f + ".cs", pkg) for f in SRC] + [("files/LICENSE", None), ("files/NOTICE", None)]
with zipfile.ZipFile(tmp, "w", zipfile.ZIP_DEFLATED) as z:
    for rel, base in order:
        name = TOP + "/" + rel
        src = os.path.join(base, rel) if base else os.path.join(root, os.path.basename(rel))
        zi = zipfile.ZipInfo.from_file(src, name)
        zi.compress_type = zipfile.ZIP_DEFLATED
        u = name.encode("utf-8")
        zi.extra = struct.pack("<HHBI", 0x7075, 5 + len(u), 1, zlib.crc32(name.encode("gbk")) & 0xffffffff) + u
        with open(src, "rb") as fh:
            z.writestr(zi, fh.read())
os.replace(tmp, out)
print(out, os.path.getsize(out))
