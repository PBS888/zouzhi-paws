// CI only. Verify a normal Launch Services launch without granting Input Monitoring.
import AppKit
import CoreGraphics

let url = URL(fileURLWithPath: CommandLine.arguments[1]).standardizedFileURL
let app = try NSWorkspace.shared.launchApplication(at: url, options: [.newInstance], configuration: [:])
let pid = app.processIdentifier
defer { if !app.isTerminated { app.terminate() } }
var visible = false
for _ in 0..<80 {
    RunLoop.current.run(until: Date().addingTimeInterval(0.25))
    if app.isTerminated { break }
    let windows = CGWindowListCopyWindowInfo([.optionOnScreenOnly, .excludeDesktopElements], kCGNullWindowID) as? [[String:Any]] ?? []
    visible = windows.contains { w in
        guard w[kCGWindowOwnerPID as String] as? Int32 == pid,
              let bounds = w[kCGWindowBounds as String] as? [String:Any],
              let width = bounds["Width"] as? Double,
              let height = bounds["Height"] as? Double else { return false }
        return width >= 300 && height >= 150
    }
    if visible { break }
}
guard visible, !app.isTerminated else { fatalError("First-run consent window did not appear") }
print("PASS: Launch Services opened the first-run window")
