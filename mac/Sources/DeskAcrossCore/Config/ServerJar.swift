import Foundation

public enum ServerJar {
    /// App bundle resource, `$DESKACROSS_SERVER_JAR`, or the dev build output next to `mac/`.
    public static func locate() -> URL? {
        let fm = FileManager.default
        var candidates: [URL] = []
        if let bundled = Bundle.main.url(forResource: "deskacross-server", withExtension: "jar") {
            candidates.append(bundled)
        }
        if let path = ProcessInfo.processInfo.environment["DESKACROSS_SERVER_JAR"] {
            candidates.append(URL(fileURLWithPath: path))
        }
        candidates.append(URL(fileURLWithPath: fm.currentDirectoryPath + "/../server/build/deskacross-server.jar"))
        return candidates.first { fm.fileExists(atPath: $0.path) }?.standardizedFileURL
    }
}
