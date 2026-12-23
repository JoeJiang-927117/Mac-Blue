#!/bin/bash
set -eu
source "$(dirname "$0")/../AppleAccount.command"

mock_curl() {
    [[ "$1" == -q && "$*" == *"--output /dev/null"* ]] || return 9
    case "$*" in
        *www.apple.com/robots.txt) echo "$www" ;;
        *account.apple.com/) [[ "$reply" == timeout ]] && return 28; echo "$reply" ;;
        *) return 9 ;;
    esac
}

www='200 153'
reply='200 1234'
check_network mock_curl >/dev/null
for reply in '403 1024' '200 0' timeout; do
    if check_network mock_curl >/dev/null; then exit 1; fi
done
echo 'PASS  Apple public site reachability, HTTP error, empty reply and timeout (simulated)'

# Simulate timestamps relative to the local clock. No live network or clock writes.
http_epoch() {
    case "$1" in
        recent) /bin/date -u +%s ;;
        ahead) echo "$(( $(/bin/date -u +%s) + 600 ))" ;;
        behind) echo "$(( $(/bin/date -u +%s) - 600 ))" ;;
        *) return 1 ;;
    esac
}
www='200 153|recent|0'
reply='200 1234|recent|'
output=$(check_network mock_curl)
[[ "$output" == *'估计相差'* ]]
for stamp in ahead behind; do
    www="200 153|$stamp|"
    reply="200 1234|$stamp|0"
    if output=$(check_network mock_curl); then exit 1; fi
    [[ "$output" == *'--time'* ]]
done
www='200 153|ahead|'
for reply in '200 1234|behind|' '200 1234|ahead|600' '200 1234||' '200 1234|invalid|'; do
    output=$(check_network mock_curl)
    [[ "$output" == *'时间检查不确定'* ]]
done
compare_clocks -60 -60 >/dev/null
if compare_clocks 61 61 >/dev/null; then exit 1; fi
echo 'PASS  Clock offset, cache, disagreement and missing dates (simulated)'
