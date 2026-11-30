#!/usr/bin/env bash
# Builds the downloadable build/DeskAcross.zip (the ZIP to attach to the GitHub release).
#
#   scripts/release.sh                      ad-hoc signed: works, but macOS asks the user to approve the first launch
#   DEVELOPER_ID="Developer ID Application: Name (TEAMID)" NOTARY_PROFILE=deskacross scripts/release.sh
#                                           signed, notarized and stapled: opens with a double click
#
# One-time notarization setup (needs the paid Apple Developer Program and a "Developer ID Application" certificate):
#   xcrun notarytool store-credentials deskacross --apple-id <id> --team-id <TEAMID>   (asks for an app-specific password)
#
# Publish the app and corresponding sources together:
# gh release upload vX.Y.Z build/DeskAcross.zip build/DeskAcross-scrcpy-sources.tar.gz
set -euo pipefail

ROOT="$(cd "$(dirname "${BASH_SOURCE[0]}")/.." && pwd)"
APP="$ROOT/build/release/DeskAcross.app"
ZIP="$ROOT/build/DeskAcross.zip"
SOURCES="$ROOT/build/DeskAcross-scrcpy-sources.tar.gz"

DESKACROSS_APP_OUTPUT="$APP" CODESIGN_IDENTITY="${DEVELOPER_ID:--}" "$ROOT/scripts/package_app.sh"
"$ROOT/scripts/bundle_scrcpy_macos.sh" sources "$SOURCES"

if [ -n "${NOTARY_PROFILE:-}" ]; then
  [ -n "${DEVELOPER_ID:-}" ] || { echo "NOTARY_PROFILE needs DEVELOPER_ID" >&2; exit 1; }
  ditto -c -k --keepParent "$APP" "$ZIP"
  xcrun notarytool submit "$ZIP" --keychain-profile "$NOTARY_PROFILE" --wait
  xcrun stapler staple "$APP"
fi

rm -f "$ZIP"
ditto -c -k --keepParent "$APP" "$ZIP" # ditto keeps the signature and symlinks intact (zip does not)
echo "Built $ZIP"
echo "Built $SOURCES"
