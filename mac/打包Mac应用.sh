#!/bin/bash
# 编译并打包 Mac 版：mac/build/除夕桌面.app；加 zip 参数再打出 发布包/除夕桌面Mac版.zip
# 要用到：Xcode 的 swiftc、~/.dotnet 里的 .NET 8 SDK。不联网下载任何东西：运行时直接从本机的 .NET 里拿
set -e
cd "$(dirname "$0")"; DOTNET="$HOME/.dotnet"; RT=$(ls -d "$DOTNET"/shared/Microsoft.NETCore.App/8.* | tail -1)
APP="build/除夕桌面.app"; C="$APP/Contents"; VER=1.2.1
LOG=$("$DOTNET/dotnet" build -c Release CnyCore.csproj -v q -nologo 2>&1) || { echo "$LOG" | grep -E "error" | sort -u; echo "C# 没编译过，没打包"; exit 1; }
rm -rf "$APP"; mkdir -p "$C/MacOS" "$C/Frameworks" "$C/Resources/core"
swiftc -swift-version 5 -O -target arm64-apple-macos14.0 Shell.swift -o "$C/MacOS/CnyDesk"
cp bin/Release/net8.0/CnyCore.dll "$C/Resources/core/"
# 只带用得到的几个文件，不然运行时有 74 MB
if [ -n "$FULL" ]; then cp "$RT"/*.dll "$C/Resources/core/"; else for f in $(cat runtime.txt); do cp "$RT/$f.dll" "$C/Resources/core/"; done; fi
for f in libcoreclr libclrjit libSystem.Native; do cp "$RT/$f.dylib" "$C/Frameworks/"; done
cp AppIcon.icns "$C/Resources/"; cp ../LICENSE "$C/Resources/LICENSE.txt"; cat ../NOTICE NOTICE-dotnet.txt > "$C/Resources/NOTICE.txt"
cat > "$C/Info.plist" <<P
<?xml version="1.0" encoding="UTF-8"?>
<!DOCTYPE plist PUBLIC "-//Apple//DTD PLIST 1.0//EN" "http://www.apple.com/DTDs/PropertyList-1.0.dtd">
<plist version="1.0"><dict>
<key>CFBundleIdentifier</key><string>io.github.chen256843-arch.cnydesk</string>
<key>CFBundleName</key><string>除夕桌面</string><key>CFBundleDisplayName</key><string>除夕桌面</string>
<key>CFBundleExecutable</key><string>CnyDesk</string><key>CFBundleIconFile</key><string>AppIcon</string>
<key>CFBundlePackageType</key><string>APPL</string><key>CFBundleInfoDictionaryVersion</key><string>6.0</string>
<key>CFBundleShortVersionString</key><string>$VER</string><key>CFBundleVersion</key><string>1</string>
<key>CFBundleDevelopmentRegion</key><string>en</string><key>LSHasLocalizedDisplayName</key><true/><key>LSMinimumSystemVersion</key><string>14.0</string>
<key>NSHighResolutionCapable</key><true/><key>LSApplicationCategoryType</key><string>public.app-category.entertainment</string>
</dict></plist>
P
# 名字跟着系统语言：中文系统叫“除夕桌面”，其他叫 CnyDesk（文件名不变）
for l in zh-Hans:除夕桌面 zh-Hant:除夕桌面 en:CnyDesk; do mkdir -p "$C/Resources/${l%%:*}.lproj"; printf 'CFBundleDisplayName = "%s";\nCFBundleName = "%s";\n' "${l#*:}" "${l#*:}" > "$C/Resources/${l%%:*}.lproj/InfoPlist.strings"; done
xattr -cr "$APP"; for f in "$C"/Frameworks/*.dylib; do codesign -f -s - "$f" 2>/dev/null; done; codesign -f -s - "$APP" 2>/dev/null; codesign --verify --deep --strict "$APP"; du -sh "$APP" | cut -f1
if [ "$1" = zip ]; then
  D=$(mktemp -d); mkdir "$D/除夕桌面Mac版"; ditto "$APP" "$D/除夕桌面Mac版/除夕桌面.app"; cp 使用说明.txt README.txt "$D/除夕桌面Mac版/"; mkdir -p ../发布包; rm -f ../发布包/除夕桌面Mac版.zip
  ditto -c -k --norsrc --keepParent "$D/除夕桌面Mac版" ../发布包/除夕桌面Mac版.zip; rm -r "$D"; ls -l ../发布包/除夕桌面Mac版.zip
fi
