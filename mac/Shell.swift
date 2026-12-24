// 除夕桌面 Mac 版 —— 外壳：透明层、窗口位置、鼠标、菜单栏图标、控制窗口、声音、壁纸、登录时启动。
// 小人、烟花、画图都在 C# 里（Core.cs 和 ../src），这里把 .NET 运行时装进进程，按函数指针直接调。
// 不联网、不记录键盘、不截屏、不读窗口内容和标题；看窗口位置用的是系统公开接口，不需要任何权限。
import AppKit
import AVFoundation
import ImageIO
import IOKit.ps
import IOSurface
import ServiceManagement
import UniformTypeIdentifiers

// ---- 和 Core.cs 里同名的结构一一对应 ----
struct ScreenRec { var id: Int32 = 0, main: Int32 = 0; var x: Float = 0, y: Float = 0, w: Float = 0, h: Float = 0, vx: Float = 0, vy: Float = 0, vw: Float = 0, vh: Float = 0 }
struct WinRec { var id: Int64 = 0; var x: Float = 0, y: Float = 0, w: Float = 0, h: Float = 0; var front: Int32 = 0, pad: Int32 = 0 }
struct TickIn { var ms: Double = 0; var mx: Float = 0, my: Float = 0; var buttons: Int32 = 0, battery: Int32 = 0 }
struct TickOut { var wantsMouse: Int32 = 0, divider: Int32 = 1, lo: Int32 = 0, soundOn: Int32 = 0 }
enum Ask: Int32 { case shown = 1, desktopOnly, autoHide, startupSet, startupGet, wallpaperOn, wallpaperOff, help, quit, screensChanged, screenCount, inDock, card, cardSave, wallpaperGet }

typealias Raw = UnsafeMutableRawPointer
let supportDir = FileManager.default.urls(for: .applicationSupportDirectory, in: .userDomainMask)[0].appendingPathComponent(ProcessInfo.processInfo.environment["CNY_DIR"] ?? "CnyDesk")
let hiddenTest = ProcessInfo.processInfo.environment["CNY_HIDDEN"] != nil      // 自检时把所有窗口压到壁纸后面跑，不打扰人
let behind = NSWindow.Level(Int(CGWindowLevelForKey(.minimumWindow)))      // 要用最低的一层：新系统的壁纸比 desktopWindow 还低两级，只减 1 会露在壁纸上面、小组件下面
// 中文还是英文：跟着系统走，系统是中文就中文，其他一律英文。C# 那边拿不到系统语言，用环境变量告诉它
let zh = (ProcessInfo.processInfo.environment["CNY_LANG"] ?? Locale.preferredLanguages.first ?? "en").lowercased().hasPrefix("zh")
func T(_ z: String, _ e: String) -> String { zh ? z : e }
// 和 src/PanelUI.cs 里的 HelpEn 一样（test/sim 会核对）
let helpEn = """
Just leave it running. The little friends will celebrate by themselves. If you want to join in:

• On the ground: a sheep brings a cart of fireworks and scatters them. Click any of them to set it off
• Firecrackers: click the string beside a window. Red paper piles up on top of windows. Drag the window to shake it off
• Poppers: drag one out of the small red box by the dinner table and throw it. Hit someone and they’ll throw one back
• Friends: click one to say hi, or pick one up and let go. They float down under a paper umbrella
• The Nian: it wants your dinner. Scare it off with firecrackers, or feed it a dumpling from the table
• The God of Wealth: he drops red packets and gold as he passes. Open them
• Lanterns swing, 福 turns upside down, and the dumplings can be eaten
• Something to send your family: “Make a New Year card” under Have fun

On New Year’s Eve a countdown appears in the corner, and at midnight fireworks fill the screen. Missed it, or can’t wait? Click “Midnight show”.
It hides during full-screen videos and games. Sound is off until you turn it on in Settings.
Need some quiet? Right-click a friend and untick “Show on my desktop”. You can quit from there too.


"""
let soakTest = hiddenTest && ProcessInfo.processInfo.environment["CNY_SOAK"] != nil
func nowMs() -> Double { CACurrentMediaTime() * 1000 }

// ---- .NET 运行时 ----
final class Core {
    typealias InitFn = @convention(c) (UnsafePointer<CChar>, UnsafePointer<CChar>, Int32, UnsafePointer<UnsafePointer<CChar>?>, UnsafePointer<UnsafePointer<CChar>?>, UnsafeMutablePointer<Raw?>, UnsafeMutablePointer<UInt32>) -> Int32
    typealias MakeFn = @convention(c) (Raw?, UInt32, UnsafePointer<CChar>, UnsafePointer<CChar>, UnsafePointer<CChar>, UnsafeMutablePointer<Raw?>) -> Int32
    typealias V = @convention(c) () -> Void; typealias I = @convention(c) (Int32) -> Int32; typealias VI = @convention(c) (Int32) -> Void; typealias VD = @convention(c) (Double) -> Void
    typealias VFF = @convention(c) (Float, Float) -> Void; typealias IFF = @convention(c) (Float, Float) -> Int32
    typealias Draw = @convention(c) (Int32, Raw, Int32, Int32, Float, Float, Float, UnsafeMutablePointer<UInt8>, Int32, Int32, Int32) -> Void
    private var host: Raw?, dom: UInt32 = 0, make: MakeFn

    let initialize: @convention(c) (UnsafePointer<CChar>, Raw) -> Int32
    let flag: I, setShown: VI, save: V, screenOn: I, resume: V, drop: V, quiet: V, took: VD, up: VD, forget: @convention(c) (Int32, Int32) -> Void
    let setScreens: @convention(c) (UnsafeRawPointer, Int32) -> Void, setWindows: @convention(c) (UnsafeRawPointer, Int32) -> Void
    let tick: @convention(c) (UnsafeRawPointer, Raw) -> Void
    let down: @convention(c) (Float, Float, Double) -> Void, render: Draw, panelPaint: @convention(c) (Int32, Raw, Int32, Int32, Float, Float) -> Void
    let audioFill: @convention(c) (UnsafeMutablePointer<Float>, Int32) -> Int32
    let panelDark: VI, panelMove: IFF, panelLeave: V, panelDown: VFF, panelUp: VFF, panelEdits: @convention(c) (UnsafeMutablePointer<Float>) -> Int32
    let setCouplet: @convention(c) (Int32, UnsafePointer<CChar>) -> Void, getCouplet: @convention(c) (Int32, Raw, Int32) -> Int32
    let wallpaper: @convention(c) (Raw, Int32, Int32) -> Void, icon: @convention(c) (Raw, Int32) -> Void, play: I
    let stats: @convention(c) (Raw, Int32) -> Int32
    let cardOpen: @convention(c) (Float, Float, UnsafeMutablePointer<Float>) -> Int32, cardClose: V, cardPaint: @convention(c) (Int32, Raw, Int32, Int32, Float, Float, Int32) -> Void, cardMove: IFF, cardLeave: V, cardDown: VFF, cardUp: VFF
    let cardText: @convention(c) (UnsafePointer<CChar>) -> Void, cardName: @convention(c) (Int32, Raw, Int32) -> Int32, cardPixels: @convention(c) (Raw) -> Void, cardSaved: VI

    init?() {
        let b = Bundle.main, fw = b.privateFrameworksPath ?? "", lib = (b.resourcePath ?? "") + "/core"
        guard let h = dlopen(fw + "/libcoreclr.dylib", RTLD_NOW | RTLD_LOCAL), let a = dlsym(h, "coreclr_initialize"), let c = dlsym(h, "coreclr_create_delegate") else { return nil }
        setenv("CNY_LANG", zh ? "zh" : "en", 1); let boot = unsafeBitCast(a, to: InitFn.self); make = unsafeBitCast(c, to: MakeFn.self)
        let dlls = ((try? FileManager.default.contentsOfDirectory(atPath: lib)) ?? []).filter { $0.hasSuffix(".dll") }.map { lib + "/" + $0 }.joined(separator: ":")
        let opt = ["TRUSTED_PLATFORM_ASSEMBLIES": dlls, "APP_PATHS": lib, "NATIVE_DLL_SEARCH_DIRECTORIES": fw + "/", "System.GC.Concurrent": "false", "System.Globalization.Invariant": "true", "System.GC.RetainVM": "false", "System.Runtime.TieredCompilation.QuickJit": "false"]
        let keys = opt.keys.map { UnsafePointer(strdup($0)) }, vals = opt.keys.map { UnsafePointer(strdup(opt[$0]!)) }
        guard boot(b.executablePath ?? "", "CnyDesk", Int32(keys.count), keys, vals, &host, &dom) >= 0 else { return nil }
        let host = host, dom = dom, make = make
        func f<T>(_ n: String, _ t: T.Type = T.self) -> T {
            var p: Raw?; let r = make(host, dom, "CnyCore", "CnyDesk.Bridge", n, &p); guard r >= 0, let p else { fatalError("C# 里没有 \(n)：\(String(r, radix: 16))") }
            return unsafeBitCast(p, to: T.self)
        }
        initialize = f("Init"); flag = f("Flag"); setShown = f("SetShown"); save = f("Save"); screenOn = f("ScreenOn"); resume = f("Resume"); drop = f("Drop"); quiet = f("Quiet"); took = f("Took"); up = f("Up"); forget = f("Forget")
        setScreens = f("SetScreens"); setWindows = f("SetWindows"); tick = f("Tick"); down = f("Down"); render = f("Render"); panelPaint = f("PanelPaint"); audioFill = f("AudioFill")
        panelDark = f("PanelDark"); panelMove = f("PanelMove"); panelLeave = f("PanelLeave"); panelDown = f("PanelDown"); panelUp = f("PanelUp"); panelEdits = f("PanelEdits")
        setCouplet = f("SetCouplet"); getCouplet = f("GetCouplet"); wallpaper = f("Wallpaper"); icon = f("Icon"); play = f("Play"); stats = f("Stats")
        cardOpen = f("CardOpen"); cardClose = f("CardClose"); cardPaint = f("CardPaint"); cardMove = f("CardMove"); cardLeave = f("CardLeave"); cardDown = f("CardDown"); cardUp = f("CardUp"); cardText = f("CardText"); cardName = f("CardName"); cardPixels = f("CardPixels"); cardSaved = f("CardSaved")
    }
}
var core: Core!

// ---- 几张轮流用的画布。用 IOSurface：我们直接往里写像素，显卡直接拿去显示，中间不用复制 ----
final class Canvas {
    let w: Int, h: Int, k: CGFloat, slot: Int32; let surf: [IOSurface]; private(set) var cur = 0; static var clash = 0, frames = 0      // clash：几张都被显卡占着、只好硬画的次数（会闪一下），自检时看
    init?(_ size: CGSize, k: CGFloat, slot: Int32, count: Int = 3) {
        w = (Int(ceil(size.width * k)) + 15) / 16 * 16; h = Int(ceil(size.height * k)); self.k = k; self.slot = slot; var a: [IOSurface] = []      // 宽度凑成 16 的倍数，显卡要求的
        let space = CGColorSpace(name: CGColorSpace.sRGB)!.copyPropertyList()
        for _ in 0..<count {
            guard let s = IOSurface(properties: [.width: w, .height: h, .bytesPerElement: 4, .bytesPerRow: w * 4, .pixelFormat: kCVPixelFormatType_32BGRA]) else { return nil }
            if let space { IOSurfaceSetValue(s, kIOSurfaceColorSpace, space) }; a.append(s)
        }
        surf = a
    }
    // 挑一张显卡没在用的画，画好返回它
    func paint(_ draw: (Int32, Raw) -> Void) -> IOSurface {
        for d in 1...surf.count { let i = (cur + d) % surf.count; let free = !surf[i].isInUse; if free || d == surf.count { cur = i; if !free { Self.clash += 1 }; break } }; Self.frames += 1
        let s = surf[cur]; s.lock(options: [], seed: nil); draw(slot + Int32(cur), s.baseAddress); s.unlock(options: [], seed: nil); return s
    }
    func save(_ path: String) {
        let s = surf[cur]; s.lock(options: .readOnly, seed: nil); defer { s.unlock(options: .readOnly, seed: nil) }
        if let c = CGContext(data: s.baseAddress, width: w, height: h, bitsPerComponent: 8, bytesPerRow: w * 4, space: CGColorSpace(name: CGColorSpace.sRGB)!, bitmapInfo: CGImageAlphaInfo.premultipliedFirst.rawValue | CGBitmapInfo.byteOrder32Little.rawValue), let i = c.makeImage(), let d = CGImageDestinationCreateWithURL(URL(fileURLWithPath: path) as CFURL, UTType.png.identifier as CFString, 1, nil) { CGImageDestinationAddImage(d, i, nil); CGImageDestinationFinalize(d) }
    }
    deinit { core.forget(slot, slot + Int32(surf.count)) }
}

// ---- 盖住一块屏幕的透明层 ----
final class Glass: NSPanel {
    override var canBecomeKey: Bool { false }
    override var canBecomeMain: Bool { false }
    override func constrainFrameRect(_ r: NSRect, to s: NSScreen?) -> NSRect { r }
}
final class GlassView: NSView {
    override func acceptsFirstMouse(for e: NSEvent?) -> Bool { true }
    override func mouseDown(with e: NSEvent) { let p = App.me.cursor(); core.down(Float(p.x), Float(p.y), nowMs()) }
    override func mouseUp(with e: NSEvent) { core.up(nowMs()) }
    override func rightMouseDown(with e: NSEvent) { App.me.menu(e, self) }      // 右键点小人：和菜单栏小灯笼一样的菜单，想藏起来、想退出，手边就有
    override func resetCursorRects() { addCursorRect(bounds, cursor: .pointingHand) }
}
final class Overlay {
    let panel: Glass, notch: Float, frame: NSRect, scale: CGFloat, base: Int32, origin: CGPoint; private var hi: Canvas?, lo: Canvas?, loAge = 0; private weak var shown: Canvas?
    // 透明层切成 128 点见方的小块，每块显示画布上对应的那一片。平时只有顶上的灯笼和底下的小人在动，中间空着的块直接藏掉，系统就不用合成整块屏幕
    static let cell: CGFloat = 128; private let cols: Int, rows: Int; private var cells: [CALayer] = [], used: [UInt8]
    var covered = false      // 前面有铺满整块屏幕的程序（游戏、全屏视频）
    init(_ s: NSScreen, index: Int, top: CGFloat) {
        notch = Float(s.safeAreaInsets.top); frame = s.frame; scale = s.backingScaleFactor; base = Int32(index * 10); origin = CGPoint(x: s.frame.minX, y: top - s.frame.maxY)
        cols = Int(ceil(s.frame.width / Self.cell)); rows = Int(ceil(s.frame.height / Self.cell)); used = [UInt8](repeating: 0, count: cols * rows)
        panel = Glass(contentRect: s.frame, styleMask: [.borderless, .nonactivatingPanel], backing: .buffered, defer: false)
        panel.isOpaque = false; panel.backgroundColor = .clear; panel.hasShadow = false; panel.ignoresMouseEvents = true; panel.hidesOnDeactivate = false; panel.canHide = false; panel.isReleasedWhenClosed = false; panel.animationBehavior = .none; panel.title = T("除夕桌面", "CnyDesk")
        let v = GlassView(frame: NSRect(origin: .zero, size: s.frame.size)); v.wantsLayer = true; panel.contentView = v; let H = s.frame.height
        for r in 0..<rows { for c in 0..<cols { let l = CALayer(); l.contentsGravity = .resize; l.isOpaque = false; l.isHidden = true; l.actions = ["contents": NSNull(), "hidden": NSNull(), "contentsRect": NSNull()]; l.frame = CGRect(x: CGFloat(c) * Self.cell, y: H - CGFloat(r + 1) * Self.cell, width: Self.cell, height: Self.cell); v.layer!.addSublayer(l); cells.append(l) } }
        panel.setFrame(s.frame, display: false)
    }
    // 平时盖在窗口上面、程序坞和菜单栏下面；“只在桌面上”时压到所有窗口后面
    func place(desktopOnly: Bool, autoHide: Bool) {
        panel.level = desktopOnly ? NSWindow.Level(NSWindow.Level.normal.rawValue - 1) : NSWindow.Level(Int(CGWindowLevelForKey(.dockWindow)) - 1)
        if hiddenTest { panel.level = behind }
        panel.collectionBehavior = [.canJoinAllSpaces, .stationary, .ignoresCycle, autoHide ? .fullScreenNone : .fullScreenAuxiliary]
    }
    var visible: Bool { !covered && panel.isVisible && (hiddenTest || panel.occlusionState.contains(.visible)) }
    func paint(lo want: Bool) {
        let c: Canvas?
        if want && scale > 1 { if lo == nil { lo = Canvas(frame.size, k: scale * 0.75, slot: base + 5) }; loAge = 0; c = lo }
        else { if hi == nil { hi = Canvas(frame.size, k: scale, slot: base) }; if lo != nil { loAge += 1; if loAge > 1800 { lo = nil } }; c = hi }
        guard let c else { return }
        let s = c.paint { slot, p in core.render(slot, p, Int32(c.w), Int32(c.h), Float(c.k), Float(origin.x), Float(origin.y), &used, Int32(cols), Int32(rows), Int32(Self.cell * c.k)) }
        CATransaction.begin(); CATransaction.setDisableActions(true); let fresh = shown !== c; shown = c; let cw = Self.cell * c.k / CGFloat(c.w), ch = Self.cell * c.k / CGFloat(c.h)
        // 注意 contentsRect 在 Mac 上是从左下角往上数的，和画布（从左上角往下）相反
        for i in 0..<cells.count { let l = cells[i]; if used[i] == 1 { if fresh || l.contents == nil { l.contentsRect = CGRect(x: CGFloat(i % cols) * cw, y: 1 - CGFloat(i / cols + 1) * ch, width: cw, height: ch) }; l.contents = s; if l.isHidden { l.isHidden = false } } else if !l.isHidden { l.isHidden = true; l.contents = nil } }
        CATransaction.commit()
    }
    func dump(_ path: String) { for c in [hi, lo] { if let c { c.save(path + (c === lo ? "-lo.png" : ".png")) } } }
    func close() { panel.orderOut(nil); panel.close(); hi = nil; lo = nil }
}

// ---- 声音：C# 现算波形，这里送进声卡。没声音可放 3 秒后关掉，不占声卡 ----
final class Speaker {
    private var engine: AVAudioEngine?; private var idle = 0.0; private let busy = UnsafeMutablePointer<Int32>.allocate(capacity: 1)
    func start() {
        idle = 0; if engine?.isRunning == true { return }
        let e = AVAudioEngine(), f = AVAudioFormat(standardFormatWithSampleRate: 22050, channels: 1)!, fill = core.audioFill, busy = busy; busy.pointee = 1
        let n = AVAudioSourceNode(format: f) { _, _, count, list in
            let b = UnsafeMutableAudioBufferListPointer(list); if let p = b[0].mData?.assumingMemoryBound(to: Float.self) { busy.pointee = fill(p, Int32(count)) }; return noErr
        }
        e.attach(n); e.connect(n, to: e.mainMixerNode, format: f); do { try e.start(); engine = e } catch { NSLog("声音打不开：\(error)"); engine = nil; core.quiet() }
    }
    func step(_ sec: Double) { guard engine != nil else { return }; idle = busy.pointee == 1 ? 0 : idle + sec; if idle > 3 { stop() } }
    func stop() { engine?.stop(); engine = nil }
}

// ---- 壁纸：现画一张换上。换之前记住每块屏幕原来的那张（顺便留一份备份） ----
enum Wallpaper {
    static let dir = supportDir.appendingPathComponent("壁纸"), book = dir.appendingPathComponent("原来的壁纸.plist")
    static func id(_ s: NSScreen) -> String { String((s.deviceDescription[NSDeviceDescriptionKey("NSScreenNumber")] as? NSNumber)?.uint32Value ?? 0) }
    static func ours(_ u: URL?) -> Bool { u?.standardizedFileURL.path.hasPrefix(dir.standardizedFileURL.path + "/chuxi-") ?? false }
    static var on: Bool { NSScreen.screens.contains { ours(NSWorkspace.shared.desktopImageURL(for: $0)) } }
    static func draw(_ w: Int, _ h: Int) -> CGImage? {
        guard let c = CGContext(data: nil, width: w, height: h, bitsPerComponent: 8, bytesPerRow: w * 4, space: CGColorSpace(name: CGColorSpace.sRGB)!, bitmapInfo: CGImageAlphaInfo.premultipliedFirst.rawValue | CGBitmapInfo.byteOrder32Little.rawValue), let p = c.data else { return nil }
        core.wallpaper(p, Int32(w), Int32(h)); return c.makeImage()
    }
    static func apply() -> Bool {
        let fm = FileManager.default; try? fm.createDirectory(at: dir, withIntermediateDirectories: true)
        var old = NSDictionary(contentsOf: book) as? [String: [String]] ?? [:]; var ok = true; let stamp = Int(Date().timeIntervalSince1970); let stale = ((try? fm.contentsOfDirectory(atPath: dir.path)) ?? []).filter { $0.hasPrefix("chuxi-") }
        for s in NSScreen.screens {
            let me = id(s), cur = NSWorkspace.shared.desktopImageURL(for: s)
            if let cur, !ours(cur) {
                let keep = dir.appendingPathComponent("原来的-\(me)." + (cur.pathExtension.isEmpty ? "jpg" : cur.pathExtension)); var isDir: ObjCBool = false
                if fm.fileExists(atPath: cur.path, isDirectory: &isDir), !isDir.boolValue { try? fm.removeItem(at: keep); try? fm.copyItem(at: cur, to: keep) }
                old[me] = [cur.path, keep.path]
            }
            let w = Int(s.frame.width * s.backingScaleFactor), h = Int(s.frame.height * s.backingScaleFactor), file = dir.appendingPathComponent("chuxi-\(me)-\(stamp).jpg")      // 每次换个文件名，不然系统会接着用缓存里的旧图
            guard let img = draw(w, h), let d = CGImageDestinationCreateWithURL(file as CFURL, UTType.jpeg.identifier as CFString, 1, nil) else { ok = false; continue }
            CGImageDestinationAddImage(d, img, [kCGImageDestinationLossyCompressionQuality: 0.94] as CFDictionary); if !CGImageDestinationFinalize(d) { ok = false; continue }
            (old as NSDictionary).write(to: book, atomically: true)
            do { try NSWorkspace.shared.setDesktopImageURL(file, for: s, options: [:]) } catch { NSLog("换壁纸：\(error)"); ok = false }
        }
        if ok { for f in stale { try? fm.removeItem(at: dir.appendingPathComponent(f)) } }
        return ok
    }
    // 1 换回来了 2 本来就不是我们的 0 原图找不到
    static func restore() -> Int32 {
        guard on else { return 2 }; let old = NSDictionary(contentsOf: book) as? [String: [String]] ?? [:]; var ok = true
        for s in NSScreen.screens where ours(NSWorkspace.shared.desktopImageURL(for: s)) {
            guard let p = (old[id(s)] ?? old.values.first)?.first(where: { FileManager.default.fileExists(atPath: $0) }) else { ok = false; continue }
            do { try NSWorkspace.shared.setDesktopImageURL(URL(fileURLWithPath: p), for: s, options: [:]) } catch { ok = false }
        }
        return ok ? 1 : 0
    }
}

// ---- 控制窗口：画面由 C# 画，这里管窗口、鼠标和三个春联输入框 ----
final class PanelView: NSView {
    var k: CGFloat = 1; let art = CALayer(); var card = false      // card = 这是贺年图的窗口
    override var isFlipped: Bool { true }
    override func updateTrackingAreas() { trackingAreas.forEach(removeTrackingArea); addTrackingArea(NSTrackingArea(rect: bounds, options: [.mouseMoved, .mouseEnteredAndExited, .activeInKeyWindow, .inVisibleRect], owner: self)) }
    private func at(_ e: NSEvent) -> (Float, Float) { let p = convert(e.locationInWindow, from: nil); return (Float(p.x / k), Float(p.y / k)) }
    override func mouseMoved(with e: NSEvent) { let p = at(e); ((card ? core.cardMove : core.panelMove)(p.0, p.1) == 1 ? NSCursor.pointingHand : NSCursor.arrow).set() }
    override func mouseExited(with e: NSEvent) { (card ? core.cardLeave : core.panelLeave)(); NSCursor.arrow.set() }
    override func acceptsFirstMouse(for e: NSEvent?) -> Bool { true }      // 从别的程序切回来，第一下点击就算数
    override func mouseDown(with e: NSEvent) {
        window?.makeFirstResponder(nil); let p = at(e); if card { core.cardDown(p.0, p.1); return }; if p.1 < 142 && core.panelMove(p.0, p.1) == 0 { window?.performDrag(with: e); return }      // 按住顶上的画可以拖动窗口
        core.panelDown(p.0, p.1)
    }
    override func mouseUp(with e: NSEvent) { let p = at(e); (card ? core.cardUp : core.panelUp)(p.0, p.1) }
}

// ---- 贺年图的窗口：一张图、一行字、一个“保存” ----
final class CardPanel: NSObject, NSWindowDelegate, NSTextFieldDelegate {
    let win: NSWindow, view: PanelView, field = NSTextField(), size: CGSize; private var canvas: Canvas?, timer: Timer?, last = 0.0
    init?(_ screen: NSScreen?) {
        let scr = screen ?? NSScreen.screens[0], bar = NSWindow.frameRect(forContentRect: .zero, styleMask: [.titled]).height; var o = [Float](repeating: 0, count: 6)
        guard core.cardOpen(Float(scr.visibleFrame.height - bar - 16), Float(scr.backingScaleFactor), &o) == 1 else { return nil }
        size = CGSize(width: CGFloat(o[0]), height: CGFloat(o[1])); win = NSWindow(contentRect: CGRect(origin: .zero, size: size), styleMask: [.titled, .closable, .miniaturizable], backing: .buffered, defer: false); view = PanelView(frame: CGRect(origin: .zero, size: size)); super.init()
        win.title = T("贺年图", "New Year Card"); win.isReleasedWhenClosed = false; win.delegate = self; win.tabbingMode = .disallowed; view.card = true; view.wantsLayer = true; view.layer!.addSublayer(view.art); view.art.contentsGravity = .resize; win.contentView = view; let v = scr.visibleFrame; win.setFrameOrigin(NSPoint(x: v.midX - win.frame.width / 2, y: v.midY - win.frame.height / 2))
        var b = [UInt8](repeating: 0, count: 300); _ = core.cardName(0, &b, 300); field.placeholderString = String(cString: b); field.isBordered = false; field.drawsBackground = false; field.focusRingType = .none; field.font = .systemFont(ofSize: 13.5); field.usesSingleLineMode = true; field.cell?.isScrollable = true; field.delegate = self; field.target = self
        let h = ceil(field.intrinsicContentSize.height); field.frame = CGRect(x: CGFloat(o[2]) - 2, y: CGFloat(o[3]) + (CGFloat(o[5]) - h) / 2, width: CGFloat(o[4]), height: h); view.addSubview(field)
    }
    func show() {
        paint(); if hiddenTest { win.level = behind; win.orderFrontRegardless() } else { NSApp.activate(ignoringOtherApps: true); win.makeKeyAndOrderFront(nil); win.makeFirstResponder(nil) }
        if timer == nil { let t = Timer(timeInterval: 1.0 / 30, repeats: true) { [weak self] _ in guard let self, hiddenTest || self.win.occlusionState.contains(.visible) else { return }; self.paint() }; RunLoop.main.add(t, forMode: .common); timer = t }
    }
    private func paint() {
        let s = win.backingScaleFactor; if canvas == nil || abs(canvas!.k - s) > 0.001 { canvas = Canvas(size, k: s, slot: 910) }; guard let c = canvas else { return }
        let n = nowMs(), sec = last == 0 ? 0.033 : min(0.2, (n - last) / 1000); last = n; let dark: Int32 = view.effectiveAppearance.bestMatch(from: [.aqua, .darkAqua]) == .darkAqua ? 1 : 0
        let f = c.paint { slot, p in core.cardPaint(slot, p, Int32(c.w), Int32(c.h), Float(c.k), Float(sec), dark) }
        CATransaction.begin(); CATransaction.setDisableActions(true); view.art.contents = f; view.art.frame = CGRect(x: 0, y: 0, width: CGFloat(c.w) / s, height: CGFloat(c.h) / s); CATransaction.commit()
    }
    func controlTextDidChange(_ n: Notification) {
        if let e = field.currentEditor() as? NSTextView, e.hasMarkedText() { return }      // 拼音还没选字，先别动
        if field.stringValue.count > 40 { field.stringValue = String(field.stringValue.prefix(40)) }; core.cardText(field.stringValue)
    }
    func control(_ c: NSControl, textView t: NSTextView, doCommandBy s: Selector) -> Bool { if s == #selector(NSResponder.insertNewline(_:)) { saveAs(); return true }; if s == #selector(NSResponder.cancelOperation(_:)) { win.performClose(nil); return true }; return false }      // 回车 = 保存，Esc = 关掉
    // 1080×1440 的 PNG
    func write(_ url: URL) -> Bool {
        let w = 1080, h = 1440; guard let c = CGContext(data: nil, width: w, height: h, bitsPerComponent: 8, bytesPerRow: w * 4, space: CGColorSpace(name: CGColorSpace.sRGB)!, bitmapInfo: CGImageAlphaInfo.noneSkipFirst.rawValue | CGBitmapInfo.byteOrder32Little.rawValue), let p = c.data else { return false }
        core.cardPixels(p); guard let i = c.makeImage(), let d = CGImageDestinationCreateWithURL(url as CFURL, "public.png" as CFString, 1, nil) else { return false }; CGImageDestinationAddImage(d, i, nil); return CGImageDestinationFinalize(d)
    }
    func saveAs() {
        if let e = field.currentEditor() as? NSTextView, e.hasMarkedText() { e.unmarkText(); core.cardText(field.stringValue) }
        var b = [UInt8](repeating: 0, count: 300); _ = core.cardName(1, &b, 300); let s = NSSavePanel(); s.nameFieldStringValue = String(cString: b); s.allowedContentTypes = [.png]; s.canCreateDirectories = true; s.directoryURL = FileManager.default.urls(for: .picturesDirectory, in: .userDomainMask).first
        s.beginSheetModal(for: win) { r in if r == .OK, let u = s.url { core.cardSaved(self.write(u) ? 1 : 0) } }
    }
    func save(_ path: String) { canvas?.save(path) }
    func windowWillClose(_ n: Notification) { timer?.invalidate(); timer = nil; canvas = nil; core.cardClose(); App.me.cardClosed() }
}
final class ControlPanel: NSObject, NSWindowDelegate, NSTextFieldDelegate {
    static let size = CGSize(width: 440, height: 702)
    let win: NSWindow, view: PanelView; private var canvas: Canvas?, timer: Timer?, last = 0.0, edits: [NSTextField] = [], saveAt = 0.0, dark: Bool?, beat = 0
    static func fit(_ s: NSScreen?) -> CGFloat { min(1, ((s ?? NSScreen.screens[0]).visibleFrame.height - 16) / size.height) }      // 屏幕矮就整体缩小一点
    override init() {
        let k = Self.fit(NSScreen.main), size = CGSize(width: Self.size.width * k, height: Self.size.height * k)
        win = NSWindow(contentRect: CGRect(origin: .zero, size: size), styleMask: [.titled, .closable, .miniaturizable, .fullSizeContentView], backing: .buffered, defer: false)
        view = PanelView(frame: CGRect(origin: .zero, size: size)); super.init()
        win.title = T("除夕桌面", "CnyDesk"); win.titlebarAppearsTransparent = true; win.titleVisibility = .hidden; win.isReleasedWhenClosed = false; win.delegate = self; win.isMovableByWindowBackground = false; win.tabbingMode = .disallowed
        view.k = k; view.wantsLayer = true; view.layer!.addSublayer(view.art); view.art.contentsGravity = .resize; win.contentView = view; place()
        for i in 0..<3 {
            let t = NSTextField(); t.isBordered = false; t.drawsBackground = false; t.focusRingType = .none; t.font = .systemFont(ofSize: 13.5 * k); t.isHidden = true; t.tag = i; t.delegate = self; t.usesSingleLineMode = true; t.cell?.isScrollable = true
            edits.append(t); view.addSubview(t)
        }
    }
    // 第一次放在哪：靠右，右边露出饭桌，左边留一整片给推车和烟花（和 PanelUI.Start 一样）
    private func place() { win.center(); if let v = (win.screen ?? NSScreen.main)?.visibleFrame { win.setFrameOrigin(CGPoint(x: max(v.minX, max(v.midX - win.frame.width / 2, v.maxX - win.frame.width - 200)), y: win.frame.minY)) } }
    func show() {
        // 换过分辨率：按现在的屏幕重新定大小，整个窗口都要看得到
        let scr = win.isVisible ? win.screen : NSScreen.main, k = Self.fit(scr); if abs(k - view.k) > 0.01 { view.k = k; win.setContentSize(CGSize(width: Self.size.width * k, height: Self.size.height * k)); canvas = nil; for t in edits { t.font = .systemFont(ofSize: 13.5 * k) }; place() }
        if let v = scr?.visibleFrame, !win.isVisible, win.frame.minY < v.minY || win.frame.maxY > v.maxY + 1 { place() }
        var b = [UInt8](repeating: 0, count: 200); for t in edits { _ = core.getCouplet(Int32(t.tag), &b, 200); t.stringValue = String(cString: b); _ = core.getCouplet(Int32(t.tag + 3), &b, 200); t.placeholderString = String(cString: b) }
        dark = nil; paint(); if hiddenTest { win.level = behind; win.orderFrontRegardless() } else { NSApp.activate(ignoringOtherApps: true); win.makeKeyAndOrderFront(nil) }
        if timer == nil { let t = Timer(timeInterval: 1.0 / 30, repeats: true) { [weak self] _ in self?.step() }; RunLoop.main.add(t, forMode: .common); timer = t }
    }
    private func step() {
        if saveAt > 0, nowMs() > saveAt { saveAt = 0; core.save() }
        guard win.isVisible, !win.isMiniaturized, hiddenTest || win.occlusionState.contains(.visible) else { return }; beat += 1; if !win.isKeyWindow && beat % 3 != 0 { return }; paint()      // 没在用它时画慢一点，省电
    }
    private func paint() {
        let d = view.effectiveAppearance.bestMatch(from: [.aqua, .darkAqua]) == .darkAqua; if d != dark { dark = d; core.panelDark(d ? 1 : 0) }
        let s = win.backingScaleFactor * view.k; if canvas == nil || abs(canvas!.k - s) > 0.001 { canvas = Canvas(Self.size, k: s, slot: 900) }; guard let c = canvas else { return }
        let n = nowMs(), sec = last == 0 ? 0.033 : min(0.2, (n - last) / 1000); last = n
        let f = c.paint { slot, p in core.panelPaint(slot, p, Int32(c.w), Int32(c.h), Float(c.k), Float(sec)) }
        CATransaction.begin(); CATransaction.setDisableActions(true); view.art.contents = f; view.art.frame = CGRect(x: 0, y: 0, width: CGFloat(c.w) / win.backingScaleFactor, height: CGFloat(c.h) / win.backingScaleFactor); CATransaction.commit()
        var r = [Float](repeating: 0, count: 12); let on = core.panelEdits(&r) == 1
        for t in edits { if t.isHidden == on { t.isHidden = !on; if !on, win.firstResponder === t.currentEditor() { win.makeFirstResponder(nil) } }; let i = t.tag * 4, q = CGRect(x: CGFloat(r[i]) * view.k - 2, y: CGFloat(r[i + 1]) * view.k, width: CGFloat(r[i + 2]) * view.k, height: CGFloat(r[i + 3]) * view.k); if on && t.frame != q { t.frame = q } }
    }
    func controlTextDidChange(_ n: Notification) {
        guard let t = n.object as? NSTextField else { return }; let cap = t.tag == 2 ? 6 : 11
        if let e = t.currentEditor() as? NSTextView, e.hasMarkedText() { return }      // 拼音还没选字，先别动
        if t.stringValue.count > cap { t.stringValue = String(t.stringValue.prefix(cap)) }; core.setCouplet(Int32(t.tag), t.stringValue); saveAt = nowMs() + 800
    }
    func save(_ path: String) { canvas?.save(path) }
    // 关掉 = 收起来，不退出
    func windowShouldClose(_ w: NSWindow) -> Bool { hide(); return false }
    func hide() { win.orderOut(nil); timer?.invalidate(); timer = nil; canvas = nil; last = 0; if saveAt > 0 { saveAt = 0; core.save() }; App.me.panelHidden() }
}

// ---- 主程序 ----
let askCallback: @convention(c) (Int32, Int32) -> Int32 = { w, v in Ask(rawValue: w).map { App.me.ask($0, v) } ?? 0 }

final class App: NSObject, NSApplicationDelegate, NSMenuDelegate {
    static let me = App()
    private var overlays: [Overlay] = [], link: CADisplayLink?, beat = 0, out = TickOut(), lastTick = 0.0, clickable = false, screenKey = "", battery: Int32 = 0, watch: Timer?
    private let speaker = Speaker(), scanQ = DispatchQueue(label: "cny.windows", qos: .userInitiated); private var scanning = false, lastScan = 0.0, fresh: [WinRec]?, frontPid: pid_t = 0, dragUntil = 0.0, busyUntil = 0.0, lastWins = ""
    private var item: NSStatusItem!, panel: ControlPanel?, card: CardPanel?, showItem: NSMenuItem!, hint: NSPopover?, scanMs = 0.0
    var top: CGFloat { NSScreen.screens.first?.frame.maxY ?? 0 }
    private var gapMax = 0.0, late = 0, costMax = 0.0      // 自检看：两帧之间最久隔了多少毫秒、晚了几次、最慢一帧
    private var fake: CGPoint?, fakeFront: pid_t = 0, dragTest = false      // 自检用：假装鼠标在这里
    func cursor() -> CGPoint { if let fake { return fake }; let p = NSEvent.mouseLocation; return CGPoint(x: p.x, y: top - p.y) }

    func applicationDidFinishLaunching(_ n: Notification) {
        if !hiddenTest, let id = Bundle.main.bundleIdentifier, let other = NSRunningApplication.runningApplications(withBundleIdentifier: id).first(where: { $0.processIdentifier != getpid() }) { other.activate(); NSApp.terminate(nil); return }
        guard let c = Core() else { let a = NSAlert(); a.messageText = T("除夕桌面打不开", "CnyDesk can’t open"); a.informativeText = T("App 里的文件不完整，请重新解压一次再打开。", "Some files are missing from the app. Please download it again."); a.runModal(); NSApp.terminate(nil); return }
        core = c; try? FileManager.default.createDirectory(at: supportDir, withIntermediateDirectories: true); _ = core.initialize(supportDir.path, unsafeBitCast(askCallback, to: Raw.self))
        makeMenus(); frontPid = NSWorkspace.shared.frontmostApplication?.processIdentifier ?? 0; rebuild(force: true); readBattery()
        let ws = NSWorkspace.shared.notificationCenter
        ws.addObserver(forName: NSWorkspace.didActivateApplicationNotification, object: nil, queue: .main) { [weak self] n in self?.frontPid = (n.userInfo?[NSWorkspace.applicationUserInfoKey] as? NSRunningApplication)?.processIdentifier ?? 0; self?.lastScan = 0 }
        for k in [NSWorkspace.didWakeNotification, NSWorkspace.screensDidWakeNotification, NSWorkspace.sessionDidBecomeActiveNotification, NSWorkspace.activeSpaceDidChangeNotification] { ws.addObserver(forName: k, object: nil, queue: .main) { [weak self] _ in self?.woke() } }
        NotificationCenter.default.addObserver(forName: NSApplication.didChangeScreenParametersNotification, object: nil, queue: .main) { [weak self] _ in self?.rebuild(force: false) }
        // 每 2 秒看一眼：程序坞和菜单栏变没变、接没接电源、画面有没有停住（合盖再打开后系统有时不再叫我们画）
        let t = Timer(timeInterval: 2, repeats: true) { [weak self] _ in self?.check() }; t.tolerance = 0.5; RunLoop.main.add(t, forMode: .common); watch = t
        let ev = NSAppleEventManager.shared().currentAppleEvent, atLogin = ev?.eventID == AEEventID(kAEOpenApplication) && ev?.paramDescriptor(forKeyword: AEKeyword(keyAEPropData))?.enumCodeValue == OSType(keyAELaunchedAsLogInItem)
        if !atLogin && ProcessInfo.processInfo.environment["CNY_TEST"] == nil { openPanel() }; runTest()
    }
    func applicationShouldHandleReopen(_ s: NSApplication, hasVisibleWindows f: Bool) -> Bool { openPanel(); return false }
    func applicationWillTerminate(_ n: Notification) { if core != nil { core.drop(); core.save(); speaker.stop() } }

    // ---- 屏幕 ----
    private func layout() -> ([ScreenRec], String) {
        var r: [ScreenRec] = [], key = ""; let top = top
        for (i, s) in NSScreen.screens.enumerated() {
            let f = s.frame, v = s.visibleFrame, id = (s.deviceDescription[NSDeviceDescriptionKey("NSScreenNumber")] as? NSNumber)?.uint32Value ?? 0
            r.append(ScreenRec(id: Int32(bitPattern: id), main: i == 0 ? 1 : 0, x: Float(f.minX), y: Float(top - f.maxY), w: Float(f.width), h: Float(f.height), vx: Float(v.minX), vy: Float(top - v.maxY), vw: Float(v.width), vh: Float(v.height))); key += "\(id) \(f) \(v) \(s.backingScaleFactor)|"
        }
        return (r, key)
    }
    private func rebuild(force: Bool) {
        let (r, key) = layout(); if r.isEmpty || (!force && key == screenKey) { return }; screenKey = key
        core.drop(); overlays.forEach { $0.close() }; overlays = []; clickable = false; core.setScreens(r, Int32(r.count))
        for (i, s) in NSScreen.screens.enumerated() where core.screenOn(Int32(i)) == 1 { overlays.append(Overlay(s, index: i, top: top)) }
        place(); lastScan = 0; startLink()
    }
    private func place() { for o in overlays { o.place(desktopOnly: core.flag(1) == 1, autoHide: core.flag(2) == 1); if core.flag(0) == 1 { o.panel.orderFrontRegardless() } else { o.panel.orderOut(nil) } } }
    private func startLink() {
        link?.invalidate(); link = nil; core.resume(); lastTick = nowMs(); guard core.flag(0) == 1, let s = NSScreen.screens.first else { return }
        if soakTest { if soak == nil { nap = ProcessInfo.processInfo.beginActivity(options: [.userInitiatedAllowingIdleSystemSleep, .latencyCritical], reason: "长跑自检"); let t = Timer(timeInterval: 1.0 / 60, repeats: true) { [weak self] _ in self?.frame() }; t.tolerance = 0; RunLoop.main.add(t, forMode: .common); soak = t }; return }
        let l = s.displayLink(target: self, selector: #selector(tick)); l.preferredFrameRateRange = CAFrameRateRange(minimum: 30, maximum: 60, preferred: 60); l.add(to: .main, forMode: .common); link = l
    }
    private func woke() { lastScan = 0; if nowMs() - lastTick > 1000 { startLink() } }
    private func check() {
        rebuild(force: false); readBattery(); if core.flag(0) == 1 && nowMs() - lastTick > 4000 && CGDisplayIsAsleep(CGMainDisplayID()) == 0 { startLink() }
        if core.flag(1) == 0 { for o in overlays where o.panel.isVisible && !o.panel.isOnActiveSpace && core.flag(2) == 0 { o.panel.orderFrontRegardless() } }
    }
    private func readBattery() {
        let info = IOPSCopyPowerSourcesInfo().takeRetainedValue(); battery = (IOPSGetProvidingPowerSourceType(info)?.takeUnretainedValue() as String?) == kIOPSBatteryPowerValue || ProcessInfo.processInfo.isLowPowerModeEnabled ? 1 : 0
    }

    // ---- 一帧 ----
    @objc private func tick(_ l: CADisplayLink) { frame() }
    private var soak: Timer?, nap: NSObjectProtocol?      // 长跑自检：用普通定时器叫画面，屏幕休眠了也接着跑
    private func frame() {
        beat &+= 1; if out.divider == 2 && beat % 2 == 1 { return }
        let now = nowMs(); if lastTick > 0 { let g = now - lastTick; gapMax = max(gapMax, g); if g > (out.divider == 2 ? 55 : 38) { late += 1 } }; lastTick = now; scan(now)
        let seen = overlays.filter(\.visible); if seen.isEmpty { core.resume(); setClickable(false); speaker.step(1.0 / 60); return }      // 全屏看视频、锁屏时什么都不画
        if let f = fresh { fresh = nil; core.setWindows(f, Int32(f.count)) }
        let p = cursor(); var i = TickIn(ms: now, mx: Float(p.x), my: Float(p.y), buttons: Int32(NSEvent.pressedMouseButtons & 7), battery: battery); core.tick(&i, &out)
        setClickable(out.wantsMouse == 1); if out.soundOn == 1 { speaker.start() }; speaker.step(Double(out.divider) / 60)
        let t0 = CACurrentMediaTime(); for o in seen { o.paint(lo: out.lo == 1) }; let all = nowMs() - now; costMax = max(costMax, all); core.took((CACurrentMediaTime() - t0) * 1000)
    }
    private func setClickable(_ on: Bool) { if on == clickable { return }; clickable = on; for o in overlays { o.panel.ignoresMouseEvents = !on } }

    // ---- 别的窗口在哪（从前到后）。只要位置和大小，不碰标题和内容 ----
    private func scan(_ now: Double) {
        if dragTest || (NSEvent.pressedMouseButtons & 1 != 0 && !clickable) { dragUntil = now + 500 }
        if scanning || now - lastScan < (now < dragUntil ? 0 : now < busyUntil ? 100 : 250) { return }; scanning = true; lastScan = now; let own = Set(overlays.map { $0.panel.windowNumber }), front = fakeFront != 0 ? fakeFront : frontPid
        scanQ.async { [weak self] in
            let t0 = CACurrentMediaTime(), (a, bars) = autoreleasepool { Self.windows(own: own, front: front) }, ms = (CACurrentMediaTime() - t0) * 1000
            DispatchQueue.main.async { guard let self else { return }; self.scanning = false; self.scanMs = self.scanMs * 0.9 + ms * 0.1; self.fresh = a; let k = a.map { "\($0.id) \($0.x) \($0.y) \($0.w) \($0.h)" }.joined(separator: "|"); if k != self.lastWins { self.lastWins = k; self.busyUntil = nowMs() + 2000 }      // 窗口有动静时看得勤一点，没动静就 0.25 秒一次
                let hide = core.flag(2) == 1
                for o in self.overlays {
                    // 全屏 = 最前面的窗口铺满整块屏幕。刘海屏的全屏窗口从刘海下面开始，和“放到最大”一样大，靠菜单栏在不在来分
                    let x = Float(o.origin.x), y = Float(o.origin.y), w = Float(o.frame.width), h = Float(o.frame.height), bar = bars.contains { $0.minX < CGFloat(x + w) && $0.maxX > CGFloat(x) && $0.minY >= CGFloat(y) - 1 && $0.minY < CGFloat(y + h) }, top = bar ? y + 1 : y + o.notch + 2
                    let was = o.covered; o.covered = hide && (a.first(where: { $0.front == 1 }).map { $0.x <= x + 1 && $0.y <= top && $0.x + $0.w >= x + w - 1 && $0.y + $0.h >= y + h - 1 } ?? false); if o.covered && !was { core.drop() }; let al: CGFloat = o.covered ? 0 : 1; if o.panel.alphaValue != al { o.panel.alphaValue = al } }
            }
        }
    }
    private static func windows(own: Set<Int>, front: pid_t) -> ([WinRec], [CGRect]) {
        guard let l = CGWindowListCopyWindowInfo([.optionOnScreenOnly, .excludeDesktopElements], kCGNullWindowID) as? [[CFString: Any]] else { return ([], []) }; var out: [WinRec] = [], bars: [CGRect] = [], stage = Set<String>(), got = false
        // 台前调度左边那排缩略图：同一个位置会多一个 WindowManager 的窗口，靠这个认出来，不当成真窗口
        for w in l where (w[kCGWindowOwnerName] as? String) == "WindowManager" { if let b = w[kCGWindowBounds] as? [String: CGFloat] { stage.insert("\(Int(b["X"]!)),\(Int(b["Y"]!)),\(Int(b["Width"]!)),\(Int(b["Height"]!))") } }
        for w in l where (w[kCGWindowLayer] as? Int) == 24 { if let b = w[kCGWindowBounds] as? [String: CGFloat], b["Width"]! > 600 { bars.append(CGRect(x: b["X"]!, y: b["Y"]!, width: b["Width"]!, height: b["Height"]!)) } }      // 菜单栏
        for w in l {
            guard (w[kCGWindowLayer] as? Int) == 0, let n = w[kCGWindowNumber] as? Int, !own.contains(n), let b = w[kCGWindowBounds] as? [String: CGFloat], let x = b["X"], let y = b["Y"], let ww = b["Width"], let h = b["Height"], ww >= 160, h >= 100, (w[kCGWindowAlpha] as? Double ?? 1) > 0.05, (w[kCGWindowOwnerName] as? String) != "WindowManager", !stage.contains("\(Int(x)),\(Int(y)),\(Int(ww)),\(Int(h))") else { continue }
            var f: Int32 = 0; if !got, (w[kCGWindowOwnerPID] as? pid_t) == front { f = 1; got = true }; out.append(WinRec(id: Int64(n), x: Float(x), y: Float(y), w: Float(ww), h: Float(h), front: f)); if out.count >= 40 { break }
        }
        return (out, bars)
    }

    // ---- 菜单 ----
    private func makeMenus() {
        item = NSStatusBar.system.statusItem(withLength: NSStatusItem.squareLength); let n = 36
        if let c = CGContext(data: nil, width: n, height: n, bitsPerComponent: 8, bytesPerRow: n * 4, space: CGColorSpace(name: CGColorSpace.sRGB)!, bitmapInfo: CGImageAlphaInfo.premultipliedFirst.rawValue | CGBitmapInfo.byteOrder32Little.rawValue), let p = c.data { core.icon(p, Int32(n)); if let i = c.makeImage() { item.button?.image = NSImage(cgImage: i, size: NSSize(width: 18, height: 18)) } }
        item.button?.toolTip = T("除夕桌面", "CnyDesk"); item.button?.setAccessibilityLabel(T("除夕桌面", "CnyDesk"))
        let m = NSMenu(); m.delegate = self; func add(_ t: String, _ a: Selector) -> NSMenuItem { let i = m.addItem(withTitle: t, action: a, keyEquivalent: ""); i.target = self; return i }
        _ = add(T("打开控制窗口", "Open Control Window"), #selector(openPanel)); m.addItem(.separator()); _ = add(T("放一场烟花", "Set Off Fireworks"), #selector(fireworks)); showItem = add(T("显示在桌面上", "Show on My Desktop"), #selector(toggle)); m.addItem(.separator()); _ = add(T("退出除夕桌面", "Quit CnyDesk"), #selector(quit)); item.menu = m
        // 控制窗口里能用 ⌘C ⌘V ⌘W ⌘Q
        let bar = NSMenu(), a = NSMenuItem(), e = NSMenuItem(); bar.addItem(a); bar.addItem(e); let am = NSMenu(), em = NSMenu(title: T("编辑", "Edit")); a.submenu = am; e.submenu = em
        am.addItem(withTitle: T("关闭窗口", "Close Window"), action: #selector(NSWindow.performClose(_:)), keyEquivalent: "w"); let q = am.addItem(withTitle: T("退出除夕桌面", "Quit CnyDesk"), action: #selector(quit), keyEquivalent: "q"); q.target = self
        em.addItem(withTitle: T("撤销", "Undo"), action: Selector(("undo:")), keyEquivalent: "z"); em.addItem(withTitle: T("剪切", "Cut"), action: #selector(NSText.cut(_:)), keyEquivalent: "x"); em.addItem(withTitle: T("拷贝", "Copy"), action: #selector(NSText.copy(_:)), keyEquivalent: "c"); em.addItem(withTitle: T("粘贴", "Paste"), action: #selector(NSText.paste(_:)), keyEquivalent: "v"); em.addItem(withTitle: T("全选", "Select All"), action: #selector(NSText.selectAll(_:)), keyEquivalent: "a"); NSApp.mainMenu = bar
    }
    // 程序坞里的图标：默认有，点它就打开控制窗口；关掉后只剩菜单栏的小灯笼
    private func dock(_ on: Bool) { let open = panel?.win.isVisible == true; NSApp.setActivationPolicy(on ? .regular : .accessory); if open { DispatchQueue.main.asyncAfter(deadline: .now() + 0.15) { self.openPanel() } } }      // 切换时系统会把窗口收到后面，再叫出来
    func applicationDockMenu(_ s: NSApplication) -> NSMenu? {
        let m = NSMenu(); for (t, a) in [(T("打开控制窗口", "Open Control Window"), #selector(openPanel)), (T("放一场烟花", "Set Off Fireworks"), #selector(fireworks)), (T("显示在桌面上", "Show on My Desktop"), #selector(toggle))] { let i = m.addItem(withTitle: t, action: a, keyEquivalent: ""); i.target = self; if a == #selector(toggle) { i.state = core != nil && core.flag(0) == 1 ? .on : .off } }; return m
    }
    func menu(_ e: NSEvent, _ v: NSView) { if let m = item.menu { NSMenu.popUpContextMenu(m, with: e, for: v) } }
    func menuNeedsUpdate(_ m: NSMenu) { showItem.state = core.flag(0) == 1 ? .on : .off }
    @objc func openPanel() { if panel == nil { panel = ControlPanel() }; panel!.show() }
    // 贺年图：开着就叫到前面来，没开就新画一张
    func openCard() { if card == nil { card = CardPanel(panel?.win.isVisible == true ? panel!.win.screen : NSScreen.main) }; card?.show() }
    func cardClosed() { card = nil }
    @objc private func fireworks() { if core.flag(0) == 0 { core.setShown(1) }; _ = core.play(1) }
    @objc private func toggle() { core.setShown(core.flag(0) == 1 ? 0 : 1) }
    @objc private func quit() {
        if Wallpaper.on {
            let a = NSAlert(); a.messageText = T("壁纸要换回原来的吗？", "Put your own wallpaper back?"); a.informativeText = T("现在桌面用的是除夕夜壁纸。", "Your desktop is using the New Year’s Eve wallpaper."); a.addButton(withTitle: T("换回并退出", "Put It Back and Quit")); a.addButton(withTitle: T("留着，只退出", "Keep It and Quit")); a.addButton(withTitle: T("取消", "Cancel")); NSApp.activate(ignoringOtherApps: true)
            switch a.runModal() { case .alertFirstButtonReturn: if Wallpaper.restore() == 0 { let b = NSAlert(); b.messageText = T("原来那张图找不到了", "Can’t find your old picture"); b.informativeText = T("壁纸先留着，可以在系统设置里自己换。", "The wallpaper stays for now. You can change it in System Settings."); b.runModal() }; case .alertSecondButtonReturn: break; default: return }
        }
        NSApp.terminate(nil)
    }
    // 第一次关掉控制窗口：告诉用户它还在、去哪找
    func panelHidden() {
        if UserDefaults.standard.bool(forKey: "hinted") || ProcessInfo.processInfo.environment["CNY_TEST"] != nil { return }; UserDefaults.standard.set(true, forKey: "hinted"); guard let b = item.button, b.window?.isVisible == true else { return }
        let l = NSTextField(wrappingLabelWithString: T("还在过年哦。点程序坞里的图标，或者这个小灯笼，都能再打开控制窗口。", "Still here! Click the Dock icon or this little lantern to open the control window again.")); l.font = .systemFont(ofSize: 13); l.preferredMaxLayoutWidth = 212; let lh = ceil(l.cell!.cellSize(forBounds: NSRect(x: 0, y: 0, width: 212, height: 400)).height); l.frame = NSRect(x: 14, y: 12, width: 212, height: lh)
        let c = NSViewController(); c.view = NSView(frame: NSRect(x: 0, y: 0, width: 240, height: lh + 24)); c.view.addSubview(l); let p = NSPopover(); p.contentViewController = c; p.behavior = .transient; p.show(relativeTo: b.bounds, of: b, preferredEdge: .minY); hint = p; DispatchQueue.main.asyncAfter(deadline: .now() + 6) { p.close() }
    }

    // ---- C# 那边（控制窗口的按钮）要我们做的事 ----
    func ask(_ w: Ask, _ v: Int32) -> Int32 {
        switch w {
        case .shown: place(); if v == 1 { startLink() } else { link?.invalidate(); link = nil; setClickable(false); speaker.stop(); core.quiet() }; return 1
        case .desktopOnly, .autoHide: place(); lastScan = 0; return 1
        case .startupSet: let s = SMAppService.mainApp; do { if v == 1 { try s.register() } else { try s.unregister() } } catch { NSLog("登录时启动：\(error)") }; return s.status == .requiresApproval ? 2 : ((s.status == .enabled) == (v == 1) ? 1 : 0)
        case .startupGet: return SMAppService.mainApp.status == .enabled ? 1 : 0
        case .wallpaperOn: return Wallpaper.apply() ? 1 : 0
        case .wallpaperOff: return Wallpaper.restore()
        case .wallpaperGet: return Wallpaper.on ? 1 : 0
        case .help: DispatchQueue.main.async { self.help() }; return 1
        case .quit: DispatchQueue.main.async { self.quit() }; return 1
        case .screensChanged: DispatchQueue.main.async { self.rebuild(force: true) }; return 1
        case .screenCount: return Int32(NSScreen.screens.count)
        case .card: DispatchQueue.main.async { self.openCard() }; return 1
        case .cardSave: DispatchQueue.main.async { self.card?.saveAs() }; return 1
        case .inDock: DispatchQueue.main.async { self.dock(v == 1) }; return 1
        }
    }
    private func help() {
        let a = NSAlert(); a.messageText = T("怎么玩", "How to play"); a.informativeText = T("""
        不用管它，小人自己会过年。想动手的话：

        • 地上的烟花：小羊推着小车送来，散在地上。喷花、窜天猴、二踢脚、地老鼠、大盘鞭炮、烟花筒，点哪个放哪个
        • 鞭炮：窗口边上挂着一串，点一下就响。碎红会落在窗口顶上，拖一下窗口就抖下来
        • 摔炮：饭桌旁边的小红盒，按住拖出来一颗，甩出去就响。砸到小人，他会扔回来
        • 小人：可以拎起来，从高处松手会撑开油纸伞飘下来。点一下会跟你拜年
        • 年兽：想偷吃年夜饭。可以点鞭炮帮忙赶走，也可以点桌上的饺子喂它
        • 财神：路过会撒红包和元宝，点开有吉祥话
        • 灯笼会晃，福字能转，桌上的饺子能吃
        • 想发给家里人：在“来热闹”最下面点“存一张贺年图”

        除夕那天屏幕角上有倒计时，零点全屏放烟花。错过了、等不及，都可以点“零点烟花”。
        看全屏视频、打游戏时会自动藏起来。声音默认是关的，在“其他”里打开。

        想清静一会儿：右键点小人，去掉“显示在桌面上”的勾就全部藏起来，也能在那里退出。
        关掉控制窗口不会退出，点菜单栏上的小灯笼可以再打开。
        """, helpEn + "Closing the control window doesn’t quit the app. Click the little lantern in the menu bar to open it again."); a.alertStyle = .informational; a.addButton(withTitle: T("知道了", "OK")); NSApp.activate(ignoringOtherApps: true); a.runModal()
    }

    // ---- 自检：CNY_TEST="6@3,snap@8,stats@9,panel@10,quit@12"，在几秒时做什么。平时用不到 ----
    private func runTest() {
        let env = ProcessInfo.processInfo.environment; guard let plan = env["CNY_TEST"] else { return }; let dir = env["CNY_OUT"] ?? NSTemporaryDirectory(); var n = 0
        for step in plan.split(separator: ",") {
            let p = step.split(separator: "@"); guard p.count == 2, let at = Double(p[1]) else { continue }; let cmd = String(p[0])
            let t = Timer(timeInterval: at, repeats: false) { [self] _ in      // 用 Timer：asyncAfter 会把相近的几次合并到一起，测不准
                switch cmd {
                case "snap": n += 1; for (i, o) in overlays.enumerated() { o.dump("\(dir)/snap\(n)-\(i)") }
                case "stats": var b = [UInt8](repeating: 0, count: 4000); _ = core.stats(&b, 4000); print(String(format: "%.1f 秒 画了 \(Canvas.frames) 帧 撞上 \(Canvas.clash) 次 最久隔 \(Int(gapMax)) 毫秒 晚了 \(late) 次 最慢一帧 \(Int(costMax)) 看窗口 %.2f 毫秒 显示中 %d/%d 挡住 %d 鼠标 %d 电池 %d 窗口号 %@ ", at, scanMs, overlays.filter(\.visible).count, overlays.count, overlays.filter(\.covered).count, clickable ? 1 : 0, battery, overlays.map { String($0.panel.windowNumber) }.joined(separator: "/")) + String(cString: b)); fflush(stdout); gapMax = 0; late = 0; costMax = 0
                case "panel": openPanel(); print("控制窗口 \(panel!.win.windowNumber)"); fflush(stdout)
                case "light": NSApp.appearance = NSAppearance(named: .aqua)      // 截说明书里的图用：不管系统深浅，都按浅色画
                case "panelsnap": panel?.save("\(dir)/panel.png")
                case "card": openCard(); print("贺年图 \(card?.win.windowNumber ?? 0)"); fflush(stdout)
                case "cardsnap": card?.save("\(dir)/cardwin.png"); if let v = card?.view, let r = v.bitmapImageRepForCachingDisplay(in: v.bounds) { v.cacheDisplay(in: v.bounds, to: r); try? r.representation(using: .png, properties: [:])?.write(to: URL(fileURLWithPath: "\(dir)/cardfield.png")) }
                case "cardtext": card?.field.stringValue = T("祝爸妈身体健康", "Miss you, Mom and Dad"); card?.controlTextDidChange(Notification(name: NSControl.textDidChangeNotification))
                case "cardnew": core.cardDown(150, 200); core.cardUp(150, 200)
                case "cardsave": print("存图：\(card?.write(URL(fileURLWithPath: "\(dir)/card.png")) ?? false)"); core.cardSaved(1)
                case "cardclose": card?.win.close()
                case "hide": panel?.hide()
                case "off": core.setShown(0)
                case "on": core.setShown(1)
                case "sound": speaker.start()
                case "wake": startLink()
                case "stall": link?.isPaused = true      // 假装合盖后系统不再叫我们画
                case "dragtest": dragTest = true
                case "down", "up": if let w = overlays.first?.panel, let e = NSEvent.mouseEvent(with: cmd == "down" ? .leftMouseDown : .leftMouseUp, location: w.convertPoint(fromScreen: NSPoint(x: cursor().x, y: top - cursor().y)), modifierFlags: [], timestamp: 0, windowNumber: w.windowNumber, context: nil, eventNumber: 0, clickCount: 1, pressure: 1) { w.sendEvent(e) }
                case "ptap": if let f = fake, let w = panel?.win { for t in [NSEvent.EventType.leftMouseDown, .leftMouseUp] { if let e = NSEvent.mouseEvent(with: t, location: NSPoint(x: f.x, y: w.contentView!.bounds.height - f.y), modifierFlags: [], timestamp: 0, windowNumber: w.windowNumber, context: nil, eventNumber: 0, clickCount: 1, pressure: 1) { w.sendEvent(e) } } }
                case "m:pet": var b = [UInt8](repeating: 0, count: 4000); _ = core.stats(&b, 4000); if let q = String(cString: b).components(separatedBy: "小人在=").last?.split(separator: " ").first?.split(separator: ","), q.count == 2 { fake = CGPoint(x: Double(q[0])!, y: Double(q[1])!) }
                case let s where s.hasPrefix("m:"): let q = s.split(separator: ":").compactMap { Double($0) }; if q.count == 2 { fake = CGPoint(x: q[0], y: q[1]) }
                case let s where s.hasPrefix("front:"): fakeFront = pid_t(s.dropFirst(6)) ?? 0
                case "rebuild": rebuild(force: true)
                case "quit": NSApp.terminate(nil)
                default: if let k = Int32(cmd) { print("第 \(k) 段：\(core.play(k))"); fflush(stdout) }
                }
            }; t.tolerance = 0; RunLoop.main.add(t, forMode: .common)
        }
    }
}

let app = NSApplication.shared
// 默认显示在程序坞里；用户在“其他”里关掉过，就只留菜单栏的小灯笼。自检时不占程序坞
let noDock = hiddenTest || ((try? String(contentsOf: supportDir.appendingPathComponent("settings.ini"), encoding: .utf8)) ?? "").split(separator: "\n").contains("dock=0")
app.setActivationPolicy(noDock ? .accessory : .regular)
app.delegate = App.me
app.run()
