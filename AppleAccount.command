#!/bin/bash
# Open Apple's own sign-in pane in the installed macOS guest. No credential handling.
set -eu
check_network() {
    local curl="$1" url response failed=0
    for url in 'https://www.apple.com/robots.txt' 'https://account.apple.com/'; do
        if response=$("$curl" -q --silent --proto '=https' --location --max-redirs 4 \
            --connect-timeout 5 --max-time 15 --max-filesize 2097152 --output /dev/null \
            --write-out '%{http_code} %{size_download}' "$url"); then
            if [[ "$response" =~ ^2[0-9][0-9][[:space:]][1-9][0-9]*$ ]]; then
                echo "$url  读取成功（HTTP ${response%% *}，${response#* } 字节）"
            else
                echo "$url  未收到正常内容（HTTP ${response%% *}，${response#* } 字节）"
                failed=1
            fi
        else
            echo "$url  请求失败，请检查虚拟网卡、DNS 和系统时间。"
            failed=1
        fi
    done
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
        check_network /usr/bin/curl
        exit 0
    fi
    echo "OC4VM 不支持 Apple 账号系统登录。GPU 试用版尚未确认是否兼容。"
    echo "在系统设置左上角选择「登录 Apple 账号」。如未出现登录入口，请确认已有本地用户并检查网络。"
    echo "不要在终端中输入密码或验证码。"
    /usr/bin/open 'x-apple.systempreferences:com.apple.systempreferences.AppleIDSettings' ||
        /usr/bin/open -a 'System Settings'
fi
