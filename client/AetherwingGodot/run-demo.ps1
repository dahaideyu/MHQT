# 一键运行《星羽幻穹》(Aetherwing) Godot 客户端 Demo
# 用法：在 client/AetherwingGodot 下执行  ./run-demo.ps1
# 作用：① 后端未起则自动后台启动(localhost:5000)  ② 编译 C#  ③ 启动 Godot 客户端
#
# 注意：本脚本用 Godot 编辑器可执行文件运行工程（无需导出模板）。
#       若要打独立 .exe，需先在 Godot 编辑器「项目 > 管理导出模板」下载 4.6.3 mono 模板，
#       再运行 export-demo.ps1（见 MIGRATION_PROGRESS.md 阶段6）。

$ErrorActionPreference = 'Stop'
$proj   = $PSScriptRoot
$server = Resolve-Path (Join-Path $proj '..\..\server')
$godot  = 'D:\tools\Godot\Godot_v4.7.2-stable_mono_win64\Godot_v4.7.2-stable_mono_win64.exe'

# ── 1) 后端 ──
$up = Test-NetConnection -ComputerName localhost -Port 5000 -InformationLevel Quiet -WarningAction SilentlyContinue
if (-not $up) {
    Write-Host '后端未运行，正在后台启动 Aetherwing.Api (localhost:5000)…' -ForegroundColor Yellow
    Start-Process -FilePath 'dotnet' -ArgumentList 'run','--project','Aetherwing.Api' -WorkingDirectory $server -WindowStyle Minimized
    Write-Host '等待后端就绪…' -ForegroundColor Yellow
    for ($i = 0; $i -lt 30; $i++) {
        Start-Sleep -Seconds 1
        if (Test-NetConnection -ComputerName localhost -Port 5000 -InformationLevel Quiet -WarningAction SilentlyContinue) { break }
    }
} else {
    Write-Host '后端已在运行 (localhost:5000)。' -ForegroundColor Green
}

# ── 2) 编译 C# ──
Write-Host '编译 Godot C# 工程…' -ForegroundColor Cyan
dotnet build (Join-Path $proj 'AetherwingGodot.csproj') -c Debug --nologo -v minimal

# ── 3) 启动客户端 ──
Write-Host '启动《星羽幻穹》客户端… (演示账号 demo / demo123)' -ForegroundColor Green
& $godot --path $proj
