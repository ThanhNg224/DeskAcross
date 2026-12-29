import DeskAcrossCore
import SwiftUI

struct PhonePlacementView: View {
    @Environment(\.colorScheme) private var colorScheme
    @Environment(\.controlActiveState) private var controlActiveState
    @Environment(\.accessibilityReduceMotion) private var reduceMotion
    @Binding var edge: ScreenEdge
    @State private var hoveredEdge: ScreenEdge?

    private var effectiveAccent: Color {
        controlActiveState == .inactive ? .secondary : .accentColor
    }

    var body: some View {
        VStack(spacing: 10) {
            diagram
                .frame(maxWidth: .infinity)
                .frame(height: 116)
                .background {
                    RoundedRectangle(cornerRadius: 10)
                        .fill(containerBackground)
                }
                .overlay {
                    RoundedRectangle(cornerRadius: 10)
                        .strokeBorder(Color.primary.opacity(colorScheme == .dark ? 0.10 : 0.07), lineWidth: 1)
                }
                .accessibilityHidden(true)

            Picker("Android is on the", selection: $edge) {
                Text("Left").tag(ScreenEdge.left)
                Text("Right").tag(ScreenEdge.right)
                Text("Top").tag(ScreenEdge.top)
                Text("Bottom").tag(ScreenEdge.bottom)
            }
            .pickerStyle(.segmented)
        }
    }

    private var containerBackground: AnyShapeStyle {
        if colorScheme == .dark {
            AnyShapeStyle(LinearGradient(
                colors: [effectiveAccent.opacity(0.11), Color.primary.opacity(0.04)],
                startPoint: .topLeading,
                endPoint: .bottomTrailing
            ))
        } else {
            AnyShapeStyle(LinearGradient(
                colors: [effectiveAccent.opacity(0.10), effectiveAccent.opacity(0.025)],
                startPoint: .topLeading,
                endPoint: .bottomTrailing
            ))
        }
    }

    private var diagram: some View {
        ZStack {
            // Fixed non-overlapping edge hit zones around the monitor.
            hitZones

            // Decorative arrangement (hit-testing disabled so clicks go to edge zones).
            ZStack {
                monitor
                if let hoveredEdge, hoveredEdge != edge {
                    phoneOutline(isGhost: true)
                        .offset(phoneOffset(for: hoveredEdge))
                }
                phoneOutline(isGhost: false)
                    .offset(phoneOffset(for: edge))
            }
            .allowsHitTesting(false)
            .offset(x: -phoneOffset(for: edge).width * 0.24, y: -phoneOffset(for: edge).height * 0.34)
            .animation(reduceMotion ? nil : .snappy(duration: 0.2), value: edge)
        }
    }

    private var hitZones: some View {
        HStack(spacing: 0) {
            edgeHitZone(.left)
                .frame(maxWidth: .infinity, maxHeight: .infinity)
            VStack(spacing: 0) {
                edgeHitZone(.top)
                    .frame(maxWidth: .infinity, maxHeight: .infinity)
                edgeHitZone(.bottom)
                    .frame(maxWidth: .infinity, maxHeight: .infinity)
            }
            .frame(width: 120)
            edgeHitZone(.right)
                .frame(maxWidth: .infinity, maxHeight: .infinity)
        }
    }

    private func edgeHitZone(_ candidate: ScreenEdge) -> some View {
        Color.clear
            .contentShape(Rectangle())
            .onTapGesture {
                edge = candidate
            }
            .onHover { hovering in
                if hovering {
                    hoveredEdge = candidate
                } else if hoveredEdge == candidate {
                    hoveredEdge = nil
                }
            }
    }

    private var monitor: some View {
        VStack(spacing: 0) {
            RoundedRectangle(cornerRadius: 6)
                .fill(Color.primary.opacity(0.06))
                .overlay {
                    RoundedRectangle(cornerRadius: 6)
                        .strokeBorder(Color.primary.opacity(0.55), lineWidth: 2)
                }
                .overlay {
                    Image(systemName: "cursorarrow")
                        .font(.system(size: 13, weight: .medium))
                        .foregroundStyle(.secondary)
                        .accessibilityHidden(true)
                }
                .overlay { selectedEdge }
                .frame(width: 80, height: 44)
            Rectangle()
                .fill(Color.primary.opacity(0.55))
                .frame(width: 4, height: 4)
            Capsule()
                .fill(Color.primary.opacity(0.55))
                .frame(width: 22, height: 3)
        }
    }

    private func phoneOutline(isGhost: Bool) -> some View {
        RoundedRectangle(cornerRadius: 5)
            .fill(effectiveAccent.opacity(isGhost ? 0.05 : 0.14))
            .overlay {
                RoundedRectangle(cornerRadius: 5)
                    .strokeBorder(
                        effectiveAccent.opacity(isGhost ? 0.45 : 1),
                        style: StrokeStyle(lineWidth: isGhost ? 1.5 : 2.2, dash: isGhost ? [3, 2] : [])
                    )
            }
            .overlay(alignment: .top) {
                Capsule()
                    .fill(effectiveAccent.opacity(isGhost ? 0.45 : 1))
                    .frame(width: 7, height: 2)
                    .padding(.top, 4)
            }
            .frame(width: 18, height: 32)
    }

    private var selectedEdge: some View {
        RoundedRectangle(cornerRadius: 2)
            .fill(effectiveAccent)
            .frame(width: edge == .left || edge == .right ? 3.5 : 28,
                   height: edge == .left || edge == .right ? 26 : 3.5)
            .padding(2)
            .frame(maxWidth: .infinity, maxHeight: .infinity, alignment: edgeAlignment)
    }

    private var edgeAlignment: Alignment {
        switch edge {
        case .left: .leading
        case .right: .trailing
        case .top: .top
        case .bottom: .bottom
        }
    }

    private func phoneOffset(for target: ScreenEdge) -> CGSize {
        switch target {
        case .left: CGSize(width: -58, height: -2)
        case .right: CGSize(width: 58, height: -2)
        case .top: CGSize(width: 0, height: -44)
        case .bottom: CGSize(width: 0, height: 47)
        }
    }
}
