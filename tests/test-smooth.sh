#!/bin/bash
set -eu
source "$(dirname "$0")/../Smooth.command"

mock_tool() {
    [[ "$#" == 2 ]] || return 1
    echo "Requested resolution: ${1}x${2}"
    echo "Effective resolution: ${1}x${2}"
}

i=0
for mode in 1280x720 1600x900 1920x1080 2560x1440 1280x800 1600x1000 1920x1200 2560x1600 1440x810 1440x900; do
    i=$((i + 1))
    [[ "$(choose_display <<< "$i" 2>/dev/null)" == "$mode" ]]
    set_display "$mode" mock_tool
done
[[ -z "$(choose_display <<< "" 2>/dev/null)" ]]
[[ "$(choose_display <<< m 2>/dev/null)" == --motion ]]
[[ -z "$(choose_display <<< q 2>/dev/null)" ]]
if choose_display <<< 11 >/dev/null 2>&1; then exit 1; fi

wrong_size() { echo "Effective resolution: 1920x1080"; }
no_change() { echo "Unable to set resolution"; }
no_result() { echo "Requested resolution: 1600x900"; }
failed() { return 1; }

for tool in wrong_size no_change no_result failed; do
    if set_display 1600x900 "$tool" >/dev/null 2>&1; then
        echo "Expected an error for $tool" >&2
        exit 1
    fi
done
if set_display 800x600 mock_tool >/dev/null 2>&1; then
    echo "Unexpected resolution accepted" >&2
    exit 1
fi
echo "PASS display modes and failures (simulated VMware Tools)"
