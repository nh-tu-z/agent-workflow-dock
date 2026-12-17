#!/usr/bin/env bash
# Builds the macOS installer for AgentDock with Velopack. Must run on macOS (needs iconutil / codesign / notarytool).
#
# Output: artifacts/releases/osx-<arch>/
#   AgentDock-osx-Setup.pkg      installer → /Applications/AgentDock.app
#   AgentDock-osx-Portable.zip   zipped .app
#   *.nupkg + releases.osx.json  update feed
#
# Usage:
#   ./build/pack-macos.sh 0.1.0 arm64
#   ./build/pack-macos.sh 0.1.0 x64
#
# Signing + notarization (recommended; required for Gatekeeper to open without warnings):
#   export SIGN_APP_IDENTITY="Developer ID Application: Your Name (TEAMID)"
#   export SIGN_INSTALL_IDENTITY="Developer ID Installer: Your Name (TEAMID)"
#   export NOTARY_PROFILE="agentdock-notary"   # created once with: xcrun notarytool store-credentials agentdock-notary ...
set -euo pipefail

VERSION="${1:-0.1.0}"
ARCH="${2:-arm64}"          # arm64 | x64
RID="osx-${ARCH}"
CHANNEL="osx-${ARCH}"

ROOT="$(cd "$(dirname "$0")/.." && pwd)"
PUBLISH="$ROOT/artifacts/publish/$RID"
OUT="$ROOT/artifacts/releases/$RID"
ICONSET="$ROOT/artifacts/AgentDock.iconset"
ICNS="$ROOT/artifacts/AgentDock.icns"

rm -rf "$PUBLISH" "$ICONSET"
[[ "${KEEP_PREVIOUS_RELEASES:-0}" != "1" ]] && rm -rf "$OUT"
mkdir -p "$PUBLISH" "$OUT" "$ICONSET"

echo "==> Publishing CLI (agentdock)"
dotnet publish "$ROOT/src/AgentDock.Cli" -c Release -r "$RID" --self-contained true \
  -p:Version="$VERSION" -o "$PUBLISH"

echo "==> Publishing desktop app ($RID, v$VERSION)"
dotnet publish "$ROOT/src/AgentDock.Desktop" -c Release -r "$RID" --self-contained true \
  -p:Version="$VERSION" -p:UseAppHost=true -o "$PUBLISH"

echo "==> Building .icns"
SRC_PNG="$ROOT/src/AgentDock.Desktop/Assets/agentdock.png"
for s in 16 32 128 256; do
  sips -z $s $s "$SRC_PNG" --out "$ICONSET/icon_${s}x${s}.png" >/dev/null
  d=$((s * 2)); sips -z $d $d "$SRC_PNG" --out "$ICONSET/icon_${s}x${s}@2x.png" >/dev/null
done
iconutil -c icns "$ICONSET" -o "$ICNS"

echo "==> Packing with Velopack (.app + .pkg)"
dotnet tool restore >/dev/null
ARGS=(
  pack
  --packId AgentDock
  --packVersion "$VERSION"
  --packTitle AgentDock
  --packAuthors AgentDock
  --packDir "$PUBLISH"
  --mainExe AgentDockDesktop
  --icon "$ICNS"
  --bundleId com.agentdock.app
  --channel "$CHANNEL"
  --runtime "$RID"
  --outputDir "$OUT"
  --signEntitlements "$ROOT/build/macos/entitlements.plist"
)
[[ -n "${SIGN_APP_IDENTITY:-}"     ]] && ARGS+=(--signAppIdentity "$SIGN_APP_IDENTITY")
[[ -n "${SIGN_INSTALL_IDENTITY:-}" ]] && ARGS+=(--signInstallIdentity "$SIGN_INSTALL_IDENTITY")
[[ -n "${NOTARY_PROFILE:-}"        ]] && ARGS+=(--notaryProfile "$NOTARY_PROFILE")

dotnet vpk "${ARGS[@]}"

echo "==> Done:"
ls -lh "$OUT"
