// swift-tools-version: 6.0
import PackageDescription

let package = Package(
    name: "DeskAcross",
    platforms: [.macOS(.v14)],
    products: [
        .executable(name: "DeskAcross", targets: ["DeskAcross"]),
    ],
    dependencies: [.package(url: "https://github.com/weichsel/ZIPFoundation.git", exact: "0.9.20")],
    targets: [
        .target(
            name: "DeskAcrossCore",
            dependencies: [.product(name: "ZIPFoundation", package: "ZIPFoundation")],
            path: "Sources/DeskAcrossCore"
        ),
        .executableTarget(
            name: "DeskAcross",
            dependencies: ["DeskAcrossCore"],
            path: "Sources/DeskAcross"
        ),
        .testTarget(
            name: "DeskAcrossCoreTests",
            dependencies: ["DeskAcrossCore"],
            path: "Tests/DeskAcrossCoreTests"
        ),
        .testTarget(
            name: "DeskAcrossTests",
            dependencies: ["DeskAcross"],
            path: "Tests/DeskAcrossTests"
        ),
    ]
)
