import SwiftUI

struct MirrorControls: View {
    let model: AppModel
    var expandsPrimaryAction = false
    var showsHints = true

    var body: some View {
        switch model.mirrorPhase {
        case .idle, .disconnected:
            VStack(alignment: .leading, spacing: 8) {
                primaryAction("Open phone screen", enabled: model.canOpenMirror)
                if showsHints, let text = Self.hintText(for: model) {
                    hint(text)
                }
            }
        case .opening:
            HStack(spacing: 8) {
                primaryAction("Opening phone screen…", enabled: false, showsProgress: true)
                Button("Cancel") { model.closeMirror() }
            }
        case .open, .focusFailed:
            VStack(alignment: .leading, spacing: 8) {
                HStack(spacing: 8) {
                    primaryAction("Bring phone screen forward")
                    Button("Close") { model.closeMirror() }
                        .accessibilityLabel("Close phone screen")
                }
                if showsHints {
                    if model.mirrorPhase == .focusFailed {
                        hint("Open scrcpy from the Dock, or close the phone screen and open it again.")
                    }
                    hint("Moving across the screen edge is paused.")
                }
            }
        case .closing:
            primaryAction("Closing phone screen…", enabled: false, showsProgress: true)
        case .notInstalled:
            if showsHints {
                hint("Reinstall DeskAcross to restore the phone screen files.")
            } else {
                primaryAction("Open phone screen", enabled: false)
            }
        case .failed:
            VStack(alignment: .leading, spacing: 8) {
                primaryAction("Try again", enabled: model.canOpenMirror)
                if showsHints {
                    hint("Could not show the phone screen. Check the phone connection and try again.")
                }
            }
        }
    }

    static func hintText(for model: AppModel) -> LocalizedStringKey? {
        switch model.mirrorPhase {
        case .idle, .disconnected:
            if !model.isEnabled {
                "Enable DeskAcross to open the phone screen."
            } else if model.isOperatingWireless || model.installingADB {
                "Wait for the connection to finish before opening the phone screen."
            } else if !model.canOpenMirror {
                "Connect your phone to open its screen."
            } else {
                nil
            }
        case .opening, .closing:
            nil
        case .open:
            "Moving across the screen edge is paused."
        case .focusFailed:
            "Open scrcpy from the Dock, or close the phone screen and open it again. Moving across the screen edge is paused."
        case .notInstalled:
            "Reinstall DeskAcross to restore the phone screen files."
        case .failed:
            "Could not show the phone screen. Check the phone connection and try again."
        }
    }

    private func primaryAction(
        _ title: LocalizedStringKey, enabled: Bool = true, showsProgress: Bool = false
    ) -> some View {
        Button(action: model.openMirror) {
            HStack(spacing: 6) {
                if showsProgress {
                    ProgressView().controlSize(.small).accessibilityHidden(true)
                } else {
                    Image(systemName: "laptopcomputer.and.iphone").accessibilityHidden(true)
                }
                Text(title)
            }
            .frame(maxWidth: expandsPrimaryAction ? .infinity : nil)
        }
        .buttonStyle(.borderedProminent)
        .disabled(!enabled)
    }

    private func hint(_ text: LocalizedStringKey) -> some View {
        Text(text)
            .font(.callout)
            .foregroundStyle(.secondary)
            .fixedSize(horizontal: false, vertical: true)
    }
}
