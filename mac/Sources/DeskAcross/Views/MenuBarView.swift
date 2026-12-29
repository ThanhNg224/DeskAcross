import SwiftUI

/// The popover of the menu bar item.
struct MenuBarView: View {
    @Bindable var model: AppModel
    let openSetup: () -> Void

    var body: some View {
        VStack(alignment: .leading, spacing: 14) {
            PhoneStatus(model: model)

            Toggle("Enable control", isOn: $model.isEnabled)
                .toggleStyle(.switch)

            if !model.setup.isComplete {
                Button("Finish setup…", action: openSetup)
            }

            if model.phoneOptions.count > 1 {
                VStack(alignment: .leading, spacing: 4) {
                    Text("Phone")
                        .font(.caption)
                        .foregroundStyle(.secondary)
                    ForEach(model.phoneOptions) { option in
                        Button {
                            if model.requestPhoneSelection(option.id) {
                                openSetup()
                            }
                        } label: {
                            HStack(spacing: 8) {
                                Image(systemName: "iphone")
                                    .foregroundStyle(.secondary)
                                    .accessibilityHidden(true)
                                Text(verbatim: option.name)
                                    .lineLimit(1)
                                    .truncationMode(.middle)
                                if let identifier = option.identifier {
                                    Text("ID \(identifier)")
                                        .font(.caption2)
                                        .foregroundStyle(.secondary)
                                }
                                Spacer(minLength: 6)
                                if option.isSelected {
                                    Image(systemName: "checkmark")
                                        .foregroundStyle(Color.accentColor)
                                        .accessibilityHidden(true)
                                }
                            }
                            .padding(.vertical, 3)
                            .padding(.horizontal, 6)
                            .contentShape(Rectangle())
                        }
                        .buttonStyle(.plain)
                        .accessibilityAddTraits(option.isSelected ? .isSelected : [])
                    }
                }
            }

            if model.selectedPhoneHasBothTransports {
                Picker("Connection", selection: Binding(
                    get: { model.prefs.preferredSerial ?? "" },
                    set: { model.selectTransport(serial: $0) }
                )) {
                    ForEach(model.selectedPhoneTransports, id: \.serial) { transport in
                        Text(transport.isWireless ? "Wi-Fi" : "USB").tag(transport.serial)
                    }
                }
                .pickerStyle(.segmented)
                .disabled(model.isOperatingWireless || !model.isEnabled)
            }

            MirrorControls(model: model, expandsPrimaryAction: true)

            if model.phase != .paused, model.activePhone != nil {
                ReleaseShortcut()
            }

            Divider()

            HStack {
                Button("Settings…") { AppWindow.show() }
                    .keyboardShortcut(",")
                Spacer()
                Button("Quit") { NSApplication.shared.terminate(nil) }
                    .keyboardShortcut("q")
            }
        }
        .padding(16)
        .frame(width: 340)
        .modifier(RegisterWindowOpener()) // so "Settings…" works even if the window was never shown
    }
}
