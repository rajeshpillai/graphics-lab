#!/usr/bin/env bash
# Build the app + sample plugins, stage the plugins into the app output folder, and run.
#
# Usage:
#   ./run.sh            # Debug build + run
#   ./run.sh Release    # Release build + run
#   ./run.sh Debug nobuild   # skip build, just stage plugins + run
set -euo pipefail

CONFIG="${1:-Debug}"
TFM="net9.0-desktop"
ROOT="$(cd "$(dirname "${BASH_SOURCE[0]}")" && pwd)"
APP_OUT="$ROOT/Paint/bin/$CONFIG/$TFM"
PLUGINS_OUT="$APP_OUT/plugins"

if [[ "${2:-}" != "nobuild" ]]; then
  echo ">> Building app ($CONFIG)…"
  dotnet build "$ROOT/Paint/Paint.csproj" -f "$TFM" -c "$CONFIG"
  echo ">> Building sample plugins ($CONFIG)…"
  dotnet build "$ROOT/plugins/PaintSamples.Effects/PaintSamples.Effects.csproj" -c "$CONFIG"
  dotnet build "$ROOT/plugins/PaintSamples.PalettePanel/PaintSamples.PalettePanel.csproj" -f net9.0-desktop -c "$CONFIG"
fi

echo ">> Staging plugins into $PLUGINS_OUT"
stage_plugin() {
  local name="$1"
  local tfm="$2"
  local src="$ROOT/plugins/$name/bin/$CONFIG/$tfm"
  local dst="$PLUGINS_OUT/$name"
  mkdir -p "$dst"
  # Copy only the plugin assembly + its deps manifest. Shared assemblies (SkiaSharp, Paint.Core,
  # Paint.Plugins.Abstractions, the Uno/WinUI stack) are intentionally NOT copied — the plugin
  # shares the host's already-loaded copies (PluginLoadContext enforces single identity).
  cp -f "$src/$name.dll" "$dst/" 2>/dev/null || { echo "!! missing $src/$name.dll (build it first)"; return 1; }
  cp -f "$src/$name.deps.json" "$dst/" 2>/dev/null || true
}

stage_plugin "PaintSamples.Effects" "net9.0"
stage_plugin "PaintSamples.PalettePanel" "net9.0-desktop"

echo ">> Launching Paint…"
exec dotnet "$APP_OUT/Paint.dll"
