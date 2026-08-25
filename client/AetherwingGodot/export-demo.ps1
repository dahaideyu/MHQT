# 打包《星羽幻穹》(Aetherwing) Godot 客户端为独立 Windows .exe
# 用法：在 client/AetherwingGodot 下执行  ./export-demo.ps1
#
# 前置（一次性）：安装 4.7.2 mono 导出模板，二选一——
#   A) Godot 编辑器：项目 > 管理导出模板 > 下载并安装（需联网，约数百 MB）
#   B) 手动：从 https://godotengine.org 下载 Godot_v4.7.2-stable_mono_export_templates.tpz，
#      改后缀为 .zip 解压，把里面文件放到
#      C:\Users\<用户>\AppData\Roaming\Godot\export_templates\4.7.2.stable.mono\
#
# 模板就绪后本脚本即可一键导出（export_presets.cfg 已配好 Windows Desktop 预设）。

$ErrorActionPreference = 'Stop'
$proj  = $PSScriptRoot
$godot = 'D:\tools\Godot\Godot_v4.7.2-stable_mono_win64\Godot_v4.7.2-stable_mono_win64_console.exe'
$tpl   = "$env:APPDATA\Godot\export_templates\4.7.2.stable.mono\windows_debug_x86_64.exe"

if (-not (Test-Path $tpl)) {
    Write-Host '✗ 未找到 4.7.2 mono 导出模板：' -ForegroundColor Red
    Write-Host "  $tpl" -ForegroundColor Red
    Write-Host '  请先在 Godot 编辑器「项目 > 管理导出模板」下载安装，或手动放置 .tpz 内容。' -ForegroundColor Yellow
    exit 1
}

New-Item -ItemType Directory -Force (Join-Path $proj 'build') | Out-Null
Write-Host '编译 C#…' -ForegroundColor Cyan
dotnet build (Join-Path $proj 'AetherwingGodot.csproj') -c Debug --nologo -v minimal

Write-Host '导出 Windows Desktop…' -ForegroundColor Cyan
& $godot --headless --path $proj --export-debug 'Windows Desktop' (Join-Path $proj 'build\Aetherwing.exe')

if (Test-Path (Join-Path $proj 'build\Aetherwing.exe')) {
    Write-Host '✓ 导出成功：build\Aetherwing.exe' -ForegroundColor Green
} else {
    Write-Host '✗ 导出失败，请检查上方日志。' -ForegroundColor Red
}
