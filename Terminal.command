#!/bin/bash
# macOS guest only. No network calls or installation. Compatible with Apple's Bash 3.2.
set -eu

check_terminal() {
    local app="/System/Applications/Utilities/Terminal.app"
    if [[ "$(uname -s)" != Darwin ]]; then
        echo "请在已安装的 macOS 里打开此文件。" >&2
        return 1
    fi
    if ! /usr/bin/codesign --verify -R='anchor apple and identifier "com.apple.Terminal"' "$app"; then
        echo "未能确认系统终端的 Apple 签名。请检查 macOS 系统文件。" >&2
        return 1
    fi
    echo "Apple Terminal.app 签名检查通过。"
    echo "macOS $(/usr/bin/sw_vers -productVersion)  ·  $(uname -m)  ·  $(/bin/zsh --version)"
    if [[ "${TERM_PROGRAM:-}" != Apple_Terminal || ! -t 0 ]]; then
        echo "正在打开系统终端。可在其中再次运行检查。"
        /usr/bin/open -a "$app" "$HOME"
        return
    fi
    if /usr/bin/xcode-select -p >/dev/null 2>&1 && /usr/bin/xcrun --find git >/dev/null 2>&1; then
        echo "已检测到 Apple 开发者工具中的 Git。"
    else
        echo "如需 Apple 命令行开发工具，请运行 xcode-select --install"
    fi
    local name
    for name in ssh git node npm codex; do
        if command -v "$name" >/dev/null 2>&1; then
            printf '%-8s %s\n' "$name" "$(command -v "$name")"
        else
            printf '%-8s 未在 PATH 中找到\n' "$name"
        fi
    done
    echo "以上仅检查命令路径，git 可能是 macOS 安装占位程序。"
    echo "如已安装 npm，可用 npm install -g @openai/codex 安装 Codex CLI。"
    echo "进入项目目录后运行 codex，按官方提示登录。"
    echo "正在进入主目录和交互式 zsh，退出请键入 exit。"
    cd "$HOME"
    exec /bin/zsh -l
}

if [[ "${BASH_SOURCE[0]}" == "$0" ]]; then
    check_terminal
fi
