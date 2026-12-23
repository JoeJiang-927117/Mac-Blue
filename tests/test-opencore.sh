#!/usr/bin/env bash
# Linux: use a fresh raw image, never touch a registered VM or print its identifiers.
set -euo pipefail
package=${1:?Pass the unpacked Linux reims-vgpu x86_64 directory}
validator=${2:?Pass the OpenCore 1.0.8 ocvalidate.linux path}
tmp=$(mktemp -d)
trap 'rm -rf -- "$tmp"' EXIT
args=()
for name in Graft ReimsGraphics RgfxGate; do
    args+=(--add-kext "$package/guest/prebuilt/$name.kext,20.0.0")
done
"$package/bin/reims-util" opencore --json --no-ovmf --prev-lang zh-Hans:252 \
    "${args[@]}" -o "$tmp/opencore.img" >"$tmp/result"
# The pinned reims-util starts its GPT EFI partition at LBA 2048.
mcopy -i "$tmp/opencore.img@@1048576" ::EFI/OC/config.plist "$tmp/config.plist"
python3 "$(dirname "$0")/test-opencore.py" "$tmp/config.plist" --ocvalidate "$validator"
