// Painted signs of the town: swift source/signs.swift unity/Assets/Resources/Signs
// The letters are PT Serif, a free font (SIL OFL) that macOS has. Only the pictures go into the project, not the font.
import AppKit

struct Sign { let id, top, main, low: String; let board, paint, shade: UInt32; var wide: CGFloat = 1024; var tall: CGFloat = 250; var arch: CGFloat = 0; var ends = ""; var worn = 190 }   // worn: how many streaks of bare wood, a new sign has few
let all = [
    Sign(id: "saloon", top: "", main: "JOE'S", low: "SALOON  ·  ROOMS  ·  BILLIARDS", board: 0x2E1C17, paint: 0xE9C06A, shade: 0x8E2F22, tall: 270, ends: "★"),
    Sign(id: "grocery", top: "", main: "GASKILL BROS.", low: "FLOUR  ·  BEANS  ·  DRIED MEAT", board: 0xE7D9B6, paint: 0x2F4A36, shade: 0xB4493A, worn: 25),
    Sign(id: "guns", top: "", main: "HOLT & SON", low: "GUNS  AND  POWDER", board: 0xE4D8BE, paint: 0x23303C, shade: 0xA8503A),
    Sign(id: "smith", top: "", main: "BLACKSMITH", low: "PATRICK DOYLE", board: 0x3A2A20, paint: 0xE0D2B2, shade: 0x6E3A28, wide: 880, worn: 230),
    Sign(id: "mason", top: "", main: "STONE & BRICK", low: "L. MORETTI, MASON", board: 0xC9B48E, paint: 0x5A2A1E, shade: 0xEADCBC),
    Sign(id: "carpenter", top: "", main: "BROOKS, CARPENTER", low: "PLANKS  ·  BEAMS  ·  LOGS", board: 0xD8B67E, paint: 0x4A2E1C, shade: 0xF0DDB0, worn: 210),
    Sign(id: "tanner", top: "", main: "ORTEGA LEATHER", low: "HIDES  ·  BELTS  ·  SADDLES", board: 0x6E4A30, paint: 0xF0DDB0, shade: 0x3A2418, worn: 230),
    Sign(id: "chemist", top: "", main: "DRUGSTORE", low: "DR. LINDQVIST", board: 0x35574B, paint: 0xEFE2C2, shade: 0x1E332C, wide: 820),
    Sign(id: "bank", top: "", main: "BANK", low: "OF CAMPO", board: 0x2B2A28, paint: 0xD9B45C, shade: 0x6B5320, wide: 820, ends: "$", worn: 40),
    Sign(id: "market", top: "", main: "MARKET", low: "VEGETABLES  ·  EGGS  ·  BERRIES", board: 0xEFE2C2, paint: 0xA33A2C, shade: 0xD9B77A, wide: 900),
    Sign(id: "town", top: "", main: "CAMPO", low: "FOUNDED IN 1868", board: 0xD9CBA8, paint: 0x3A2A20, shade: 0xF2E8CC, wide: 820),
    Sign(id: "books", top: "", main: "WHITLOCK BOOKS", low: "PAPER  ·  INK  ·  QUILLS", board: 0x6E2F2A, paint: 0xF0DDB0, shade: 0x2E1410),
    Sign(id: "hotel", top: "", main: "COLEMAN HOTEL", low: "ROOMS  ·  MEALS  ·  STAGE OFFICE", board: 0x3A2A20, paint: 0xEAD9B4, shade: 0x7A2F24, tall: 230, worn: 25),
    Sign(id: "post", top: "", main: "POST OFFICE", low: "LETTERS  ·  PARCELS  ·  TELEGRAPH", board: 0xEDE3CC, paint: 0x2E4358, shade: 0xB8A47C, wide: 900),
    Sign(id: "sweets", top: "", main: "SWEETS", low: "CANDY  ·  PIES  ·  LEMONADE", board: 0xF2E8D2, paint: 0xA8394A, shade: 0xE2B8A4, wide: 820, worn: 25),
    Sign(id: "doctor", top: "", main: "DOCTOR", low: "TEETH PULLED WITHOUT PAIN", board: 0x55707C, paint: 0xF2EAD6, shade: 0x2E4048, wide: 820, worn: 25),
    Sign(id: "sheriff", top: "", main: "SHERIFF", low: "CAMPO JAIL", board: 0x2E2A26, paint: 0xE0C070, shade: 0x6B5320, wide: 820, ends: "★", worn: 230),
    Sign(id: "school", top: "", main: "SCHOOL", low: "CAMPO  ·  1872", board: 0xEFE6D2, paint: 0x3A2A20, shade: 0xC9B48E, wide: 760, worn: 30),
    Sign(id: "station", top: "", main: "CAMPO", low: "SOUTHERN PACIFIC  ·  TICKETS", board: 0xE7D9B6, paint: 0x3A2A20, shade: 0xB4905C, tall: 200),
    Sign(id: "closed", top: "", main: "CLOSED", low: "WE WILL OPEN SOON!", board: 0xEFE2C2, paint: 0x8E2F22, shade: 0xD9B77A, wide: 560, tall: 310),
    Sign(id: "furniture", top: "", main: "MERCER & CO.", low: "FURNITURE  ·  PAINTS  ·  LAMPS  ·  VASES", board: 0xEFE3C6, paint: 0x2C5654, shade: 0xC98A3E, worn: 20),
    Sign(id: "cabaret", top: "", main: "THE BLUE LARK", low: "CABARET  ·  MUSIC  ·  DANCING EVERY NIGHT", board: 0x1F2F45, paint: 0xF0C869, shade: 0x8E2F3A, tall: 290, ends: "★", worn: 20),
    Sign(id: "circus", top: "", main: "CIRCUS", low: "ACROBATS  ·  CLOWNS  ·  A REAL LION", board: 0xF0DDB0, paint: 0xA33A2E, shade: 0x2F4A66, wide: 900, tall: 240, ends: "★", worn: 90),
    Sign(id: "forsale", top: "", main: "FOR SALE", low: "ASK JOE PRUITT, ATTORNEY AT LAW", board: 0xEDE3CC, paint: 0x2A2420, shade: 0xB4493A, wide: 640, tall: 330, worn: 60),
]
func colour(_ h: UInt32, _ k: CGFloat = 1, _ a: CGFloat = 1) -> NSColor { NSColor(srgbRed: min(1, CGFloat(h >> 16 & 255) / 255 * k), green: min(1, CGFloat(h >> 8 & 255) / 255 * k), blue: min(1, CGFloat(h & 255) / 255 * k), alpha: a) }
struct Dice: RandomNumberGenerator { var s: UInt64; mutating func next() -> UInt64 { s = s &* 6364136223846793005 &+ 1442695040888963407; return s ^ (s >> 29) } }
let out = CommandLine.arguments[1]; try! FileManager.default.createDirectory(atPath: out, withIntermediateDirectories: true)
func font(_ size: CGFloat) -> NSFont { NSFont(name: "PTSerif-Bold", size: size)! }

for (n, s) in all.enumerated() {
    var dice = Dice(s: UInt64(n + 3) &* 977); func R(_ a: CGFloat, _ b: CGFloat) -> CGFloat { CGFloat.random(in: a...b, using: &dice) }
    let rep = NSBitmapImageRep(bitmapDataPlanes: nil, pixelsWide: Int(s.wide), pixelsHigh: Int(s.tall), bitsPerSample: 8, samplesPerPixel: 4, hasAlpha: true, isPlanar: false, colorSpaceName: .deviceRGB, bytesPerRow: 0, bitsPerPixel: 0)!
    NSGraphicsContext.saveGraphicsState(); NSGraphicsContext.current = NSGraphicsContext(bitmapImageRep: rep); let c = NSGraphicsContext.current!.cgContext
    let w = s.wide, h = s.tall
    // Three or four planks side by side, each of its own tone.
    let planks = 4; for i in 0..<planks { colour(s.board, R(0.9, 1.06)).setFill(); NSRect(x: 0, y: h * CGFloat(i) / CGFloat(planks), width: w, height: h / CGFloat(planks) + 1).fill() }
    for _ in 0..<260 { colour(s.board, R(0.72, 1.2), 0.22).setFill(); NSRect(x: R(-80, w), y: R(0, h), width: R(60, 420), height: R(0.7, 2)).fill() }
    // A double frame.
    for (d, t) in [(CGFloat(12), CGFloat(5)), (22, 2)] { colour(s.paint, 1, 0.92).setStroke(); let p = NSBezierPath(rect: NSRect(x: d, y: d, width: w - 2 * d, height: h - 2 * d)); p.lineWidth = t; p.stroke() }
    func line(_ text: String, _ y: CGFloat, _ high: CGFloat, _ room: CGFloat, _ deep: CGFloat, _ gap: CGFloat) {
        var a: [NSAttributedString.Key: Any] = [.font: font(high), .kern: gap]; let t = text as NSString; let size = t.size(withAttributes: a); let fit = min(1.12, room / (size.width - gap))
        c.saveGState(); c.translateBy(x: w / 2, y: y); c.scaleBy(x: fit, y: 1); let x = -(size.width - gap) / 2
        // The thick shadow of painted letters goes down and to the right.
        a[.foregroundColor] = colour(s.shade); for i in stride(from: deep, to: 0, by: -0.5) { t.draw(at: NSPoint(x: x + i / fit, y: -i), withAttributes: a) }
        a[.foregroundColor] = colour(s.paint); t.draw(at: NSPoint(x: x, y: 0), withAttributes: a); c.restoreGState()
    }
    let side: CGFloat = s.ends == "" ? 90 : 300; line(s.main, h * 0.30, h * 0.50, w - side, 7, 10); line(s.low, h * 0.115, h * 0.15, s.ends == "" ? w - (w < 700 ? 70 : 170) : w - 170, 1.5, 3)
    if s.ends != "" { for k in [CGFloat(0.5), 1.5] { _ = k }; let a: [NSAttributedString.Key: Any] = [.font: font(h * 0.34), .foregroundColor: colour(s.paint)]; let z = (s.ends as NSString).size(withAttributes: a).width; for x in [h * 0.36, w - h * 0.36] { (s.ends as NSString).draw(at: NSPoint(x: x - z / 2, y: h * 0.38), withAttributes: a) } }
    // Sun and rain: the wood shows through the paint along the grain.
    for _ in 0..<s.worn { colour(s.board, R(0.85, 1.15), R(0.25, 0.75)).setFill(); let y = R(0, h); NSRect(x: R(-40, w), y: y, width: R(8, 90), height: R(0.8, 2.6)).fill() }
    for i in 1..<planks { colour(0x140C08, 1, 0.5).setFill(); NSRect(x: 0, y: h * CGFloat(i) / CGFloat(planks) - 1, width: w, height: 2).fill() }
    NSGraphicsContext.restoreGraphicsState(); try! rep.representation(using: .png, properties: [:])!.write(to: URL(fileURLWithPath: out + "/" + s.id + ".png"))
}
