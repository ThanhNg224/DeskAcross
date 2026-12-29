import AppKit
@testable import DeskAcross
import DeskAcrossCore
import Foundation
import Testing

struct UISupportTests {
    @Test func phaseAndPaneSymbolsExist() {
        let phases: [AppModel.Phase] = [.paused, .searching, .connected, .controlling]
        for phase in phases {
            #expect(
                NSImage(systemSymbolName: phase.symbol, accessibilityDescription: nil) != nil,
                "Missing SF Symbol for phase \(phase): \(phase.symbol)"
            )
        }
        for pane in SettingsPane.allCases {
            #expect(
                NSImage(systemSymbolName: pane.symbol, accessibilityDescription: nil) != nil,
                "Missing SF Symbol for pane \(pane): \(pane.symbol)"
            )
        }
    }

    @Test func appearanceParsingAndMapping() {
        #expect(AppAppearance.parse(nil) == .system)
        #expect(AppAppearance.parse("invalid") == .system)
        #expect(AppAppearance.parse("system") == .system)
        #expect(AppAppearance.parse("light") == .light)
        #expect(AppAppearance.parse("dark") == .dark)

        #expect(AppAppearance.system.appearance == nil)
        #expect(AppAppearance.light.appearance?.name == .aqua)
        #expect(AppAppearance.dark.appearance?.name == .darkAqua)
    }

    @Test func setupStateOnboardingStepProgression() {
        var setup = SetupState()
        setup.accessibility = false
        setup.adbFound = false
        setup.device = .none
        #expect(setup.onboardingStep == 1)

        setup.accessibility = true
        #expect(setup.onboardingStep == 2)

        setup.adbFound = true
        #expect(setup.onboardingStep == 3)

        setup.device = .ready("Pixel")
        #expect(setup.onboardingStep == nil)
        #expect(setup.isComplete)

        setup.captureFailed = true
        #expect(setup.needsInputMonitoringHelp)
        #expect(setup.onboardingStep == nil)
        #expect(!setup.isComplete)
    }

    @MainActor
    @Test func onboardingStaysCompletedAfterSubsequentPermissionOrADBLoss() async throws {
        let suite = "DeskAcross.UISupportTests.\(UUID().uuidString)"
        let defaults = try #require(UserDefaults(suiteName: suite))
        defaults.removePersistentDomain(forName: suite)
        defer { defaults.removePersistentDomain(forName: suite) }

        let settings = Settings(defaults: defaults)
        var values = settings.values
        values.preferredSerial = "SERIAL-1"
        settings.values = values

        var deps = AppDependencies()
        deps.accessibility = { false }
        deps.adb = { throw ADBError.adbNotFound }

        let model = AppModel(
            settings: settings,
            dependencies: deps,
            integratesWithSystem: false,
            pollsAutomatically: false,
            defaults: defaults
        )
        #expect(model.hasCompletedOnboarding)
        await model.refreshNow()
        #expect(!model.setup.accessibility)
        #expect(!model.setup.adbFound)
        #expect(model.hasCompletedOnboarding)
    }

    @MainActor
    @Test func wirelessSubmissionAndDeferredFieldErrors() throws {
        let suite = "DeskAcross.UISupportTests.\(UUID().uuidString)"
        let defaults = try #require(UserDefaults(suiteName: suite))
        defaults.removePersistentDomain(forName: suite)
        defer { defaults.removePersistentDomain(forName: suite) }

        let model = AppModel(
            settings: Settings(defaults: defaults),
            integratesWithSystem: false,
            pollsAutomatically: false,
            defaults: defaults
        )
        #expect(!model.canSubmitWireless)
        #expect(model.wirelessIPError == nil)
        #expect(model.wirelessPortError == nil)

        model.wirelessIP = "192.168"
        #expect(model.canSubmitWireless)
        #expect(!model.canConnectWireless)
        #expect(model.wirelessIPError != nil)
        #expect(model.wirelessPortError == nil)

        model.wirelessIP = "192.168.1.75"
        #expect(model.wirelessIPError == nil)
        #expect(model.canConnectWireless)

        model.wirelessPort = "99999"
        #expect(model.wirelessPortError != nil)
        #expect(!model.canConnectWireless)
    }

    @MainActor
    @Test func phoneSelectionConfirmationAndCancellation() async throws {
        let suite = "DeskAcross.UISupportTests.\(UUID().uuidString)"
        let defaults = try #require(UserDefaults(suiteName: suite))
        defaults.removePersistentDomain(forName: suite)
        defer { defaults.removePersistentDomain(forName: suite) }

        let settings = Settings(defaults: defaults)
        var values = settings.values
        values.preferredSerial = "USB-A"
        values.preferredPhysicalID = "ID-OLD"
        settings.values = values

        let deviceA = AdbDevice(serial: "USB-A", state: "device", model: "Phone A", physicalID: "ID-NEW")
        let deviceB = AdbDevice(serial: "USB-B", state: "device", model: "Phone B", physicalID: "ID-B")

        var deps = AppDependencies()
        deps.accessibility = { true }
        deps.adb = { try ADBBridge(adbPath: "/usr/bin/true") }
        deps.devices = { _ in [deviceA, deviceB] }
        deps.describeDevices = { _, devices in devices }

        let model = AppModel(
            settings: settings,
            dependencies: deps,
            integratesWithSystem: false,
            pollsAutomatically: false,
            defaults: defaults
        )
        await model.refreshNow()
        #expect(model.detectedDifferentPhone == AppModel.DetectedPhone(serial: "USB-A", identity: "ID-NEW"))

        let needsConfirmation = model.requestPhoneSelection(.physical("ID-NEW"))
        #expect(needsConfirmation)
        #expect(model.pendingDetectedPhone == AppModel.DetectedPhone(serial: "USB-A", identity: "ID-NEW"))
        #expect(model.prefs.preferredPhysicalID == "ID-OLD")

        model.cancelDetectedPhoneConfirmation()
        #expect(model.pendingDetectedPhone == nil)
        #expect(model.prefs.preferredPhysicalID == "ID-OLD")

        #expect(model.requestPhoneSelection(.physical("ID-NEW")))
        model.confirmDetectedPhone()
        #expect(model.pendingDetectedPhone == nil)
        #expect(model.prefs.preferredPhysicalID == "ID-NEW")
        #expect(model.prefs.preferredSerial == "USB-A")
    }
}
