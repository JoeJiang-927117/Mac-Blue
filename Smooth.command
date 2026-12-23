#!/bin/bash
# macOS guest only. Keep this compatible with Apple's Bash 3.2.
set -eu

set_display() {
    local mode="$1" tool="$2" output
    case "$mode" in
        1280x720|1600x900|1920x1080|2560x1440|1280x800|1600x1000|1920x1200|2560x1600) ;;
        *) echo "请选择 README.md 中的 16:9 或 16:10 分辨率。" >&2; return 2 ;;
    esac
    if ! output=$("$tool" "${mode%x*}" "${mode#*x}" 2>&1); then
        printf '%s\n' "$output" >&2
        echo "分辨率设置失败。请重启 macOS，确认 VMware Tools 正常运行。" >&2
        return 1
    fi
    printf '%s\n' "$output"
    if [[ "$output" == *"Unable to set resolution"* ]] ||
       ! grep -Eq "^Effective resolution: ${mode}[[:space:]]*$" <<< "$output"; then
        echo "未达到目标分辨率。请取消 VMware 的自动适应客户机大小，再重试。" >&2
        return 1
    fi
}

choose_display() {
    local choice
    echo "选择屏幕比例和画质。数字越小，图形负载通常越低。" >&2
    echo "16:9    1  1280×720    2  1600×900     3  1920×1080    4  2560×1440" >&2
    echo "16:10   5  1280×800    6  1600×1000    7  1920×1200    8  2560×1600" >&2
    printf '输入 1 至 8，直接回车选 1600×900，q 取消：' >&2
    IFS= read -r choice || return 1
    case "$choice" in
        1) echo 1280x720 ;; 2|'') echo 1600x900 ;; 3) echo 1920x1080 ;; 4) echo 2560x1440 ;;
        5) echo 1280x800 ;; 6) echo 1600x1000 ;; 7) echo 1920x1200 ;; 8) echo 2560x1600 ;;
        q|Q) return 0 ;;
        *) echo "选项无效，没有修改分辨率。" >&2; return 2 ;;
    esac
}

main() {
    local tool="/Library/Application Support/VMware Tools/vmware-resolutionSet"
    local iso="/Volumes/OPENCORE/OC4VM/iso/darwin.iso"
    local mode="${1:-1600x900}"
    if [[ "$(uname -s)" != Darwin ]]; then
        echo "请在 macOS 虚拟机的终端中运行此脚本。" >&2
        return 1
    fi
    if [[ ! -x "$tool" ]]; then
        echo "未找到 VMware Tools。请安装后重启 macOS，再运行本脚本。"
        if [[ -f "$iso" ]]; then
            /usr/bin/open "$iso"
        else
            echo "请检查 OpenCore 引导盘是否连接，安装镜像应位于 $iso"
        fi
        return 1
    fi
    echo "请先关闭 VMware 的「查看 → 自动调整大小 → 自动适应客户机」，避免窗口改变时重设分辨率。"
    if [[ -t 0 && $# -eq 0 ]]; then
        mode=$(choose_display) || return $?
        [[ -n "$mode" ]] || return 0
    fi
    set_display "$mode" "$tool" || return $?
    echo "本次调整不使用管理员权限。若重启后分辨率恢复，可再次运行。"
    echo "建议在 macOS 的「系统设置 → 辅助功能 → 显示」中打开「减弱动态效果」和「降低透明度」。"
    if [[ -t 0 && $# -eq 0 ]]; then
        /usr/bin/open 'x-apple.systempreferences:com.apple.Accessibility-Settings.extension' || true
    fi
}

if [[ "${BASH_SOURCE[0]}" == "$0" ]]; then
    main "$@"
fi
