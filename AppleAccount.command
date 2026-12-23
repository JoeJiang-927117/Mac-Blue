#!/bin/bash
# Open Apple's own sign-in pane in the installed macOS guest. No credential handling.
set -eu
if [[ "$(uname -s)" != Darwin ]]; then
    echo "请在 macOS 桌面打开此工具。" >&2
    exit 1
fi
echo "OC4VM 不支持 Apple 账号系统登录。GPU 试用版尚未确认是否兼容。"
echo "在系统设置左上角选择「登录 Apple 账号」。如未出现登录入口，请确认已有本地用户并检查网络。"
echo "不要在终端中输入密码或验证码。"
/usr/bin/open 'x-apple.systempreferences:com.apple.systempreferences.AppleIDSettings' ||
    /usr/bin/open -a 'System Settings'
