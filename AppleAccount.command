#!/bin/bash
# Open Apple's own sign-in pane in the installed macOS guest. No credential handling.
set -eu

# Only use uncached HTTPS Date headers as a rough check. Never set the clock from a web response.
http_epoch() {
    LC_ALL=C /bin/date -j -u -f '%a, %d %b %Y %H:%M:%S GMT' "$1" '+%s' 2>/dev/null
}

clock_offset() {
    local remote now
    [[ -n "$1" && ( -z "$2" || "$2" == 0 ) ]] || return 1
    remote=$(http_epoch "$1") || return 1
    now=$(/bin/date -u +%s) || return 1
    [[ "$remote" =~ ^[0-9]+$ && "$now" =~ ^[0-9]+$ ]] || return 1
    echo "$((now - remote))"
}

compare_clocks() {
    local first="$1" second="$2" offset
    if [[ -z "$first" || -z "$second" ]] || (( first-second > 30 || second-first > 30 )); then
        echo '时间检查不确定，未取得两份一致的网页时间。可在「系统设置 → 通用 → 日期与时间」核对。'
        return
    fi
    offset=$(((first+second)/2))
    echo "虚拟机与网页时间估计相差 $offset 秒（正数表示虚拟机较快）。"
    if (( offset > 60 || offset < -60 )); then
        echo '时间偏差较大。运行 /bin/bash AppleAccount.command --time 打开日期与时间，启用自动设置后再检查。'
        return 1
    fi
}

check_network() {
    local curl="$1" url response failed=0 status stamp age delta first='' second=''
    for url in 'https://www.apple.com/robots.txt' 'https://account.apple.com/'; do
        if response=$("$curl" -q --silent --proto '=https' --location --max-redirs 4 \
            --connect-timeout 5 --max-time 15 --max-filesize 2097152 --output /dev/null \
            --header 'Cache-Control: no-cache' \
            --write-out '%{http_code} %{size_download}|%header{date}|%header{age}' "$url"); then
            IFS='|' read -r status stamp age <<< "$response"
            if [[ "$status" =~ ^2[0-9][0-9][[:space:]][1-9][0-9]*$ ]]; then
                echo "$url  读取成功（HTTP ${status%% *}，${status#* } 字节）"
                if delta=$(clock_offset "$stamp" "$age"); then
                    if [[ -z "$first" ]]; then first=$delta; else second=$delta; fi
                fi
            else
                echo "$url  未收到正常内容（HTTP ${status%% *}，${status#* } 字节）"
                failed=1
            fi
        else
            echo "$url  请求失败，请检查虚拟网卡、DNS 和系统时间。"
            failed=1
        fi
    done
    compare_clocks "$first" "$second" || failed=1
    echo '这里只检查 Apple 公开网页。系统登录和 App Store 需要 Apple 单独验证。'
    return "$failed"
}

if [[ "${BASH_SOURCE[0]}" == "$0" ]]; then
    if [[ "$(uname -s)" != Darwin ]]; then
        echo "请在 macOS 桌面打开此工具。" >&2
        exit 1
    fi
    if [[ "${1:-}" == --check ]]; then
        echo "macOS $(/usr/bin/sw_vers -productVersion)  ·  $(/usr/bin/sw_vers -buildVersion)  ·  $(uname -m)"
        echo "虚拟机 UTC 时间 $(/bin/date -u '+%Y-%m-%d %H:%M:%S')"
        check_network /usr/bin/curl
        exit 0
    fi
    if [[ "${1:-}" == --time ]]; then
        echo '请在「系统设置 → 通用 → 日期与时间」打开自动设置日期和时间。'
        /usr/bin/open 'x-apple.systempreferences:com.apple.Date-Time-Settings.extension' ||
            /usr/bin/open -a 'System Settings'
        exit 0
    fi
    echo "OC4VM 不支持 Apple 账号系统登录。GPU 试用版尚未确认是否兼容。"
    echo "在系统设置左上角选择「登录 Apple 账号」。如未出现登录入口，请确认已有本地用户并检查网络。"
    echo "不要在终端中输入密码或验证码。"
    /usr/bin/open 'x-apple.systempreferences:com.apple.systempreferences.AppleIDSettings' ||
        /usr/bin/open -a 'System Settings'
fi
