#!/bin/bash
set -eu
source "$(dirname "$0")/../AppleAccount.command"

mock_curl() {
    [[ "$1" == -q && "$*" == *"--output /dev/null"* ]] || return 9
    case "$*" in
        *www.apple.com/robots.txt) echo "200 153" ;;
        *account.apple.com/) [[ "$reply" == timeout ]] && return 28; echo "$reply" ;;
        *) return 9 ;;
    esac
}

reply='200 1234'
check_network mock_curl >/dev/null
for reply in '403 1024' '200 0' timeout; do
    if check_network mock_curl >/dev/null; then exit 1; fi
done
echo 'PASS  Apple public site reachability, HTTP error, empty reply and timeout (simulated)'
