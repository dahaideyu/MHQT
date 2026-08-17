# dist 重打包工具：客户端 configs 同步 + godot --export-release 重导出(含embed的quests/skills/classes/maps/monsters) + 服务端configs同步 + repack zip
# 用法: powershell -ExecutionPolicy Bypass -File dist-repack.ps1
# 仅 dungeons.json/fashions.json(服务端自包含下发) 改动时，用 -SkipClientExport 跳过 godot 导出(省8分钟)
param([switch]$SkipClientExport)
$ErrorActionPreference='Stop'
[Console]::OutputEncoding=[Text.Encoding]::UTF8
$root='D:\Projects\MHQT'
$godot='D:\tools\Godot\Godot_v4.6.3\Godot_v4.6.3-stable_mono_win64_console.exe'
$proj="$root\client\AetherwingGodot"
$dist="$root\dist\Aetherwing-Demo"
$env:PYTHONIOENCODING='utf-8'

# 步骤0(无条件)：server configs -> client configs。导出读 client/AetherwingGodot/configs，
# 不同步会导出旧配置(bug-224)。即使用 -SkipClientExport 也同步，保持客户端 configs 始终新鲜。
Write-Output '=== 0. sync client configs (server -> client) ==='
& "$root\server\sync-configs.ps1"

if (-not $SkipClientExport) {
  Write-Output '=== 1. dotnet build client (Debug) ==='
  Push-Location $proj
  dotnet build AetherwingGodot.csproj -c Debug --nologo -v minimal 2>&1 | Select-Object -Last 2
  Pop-Location
  Write-Output '=== 2. godot --import ==='
  & $godot --headless --path $proj --import 2>&1 | Select-Object -Last 2
  Write-Output '=== 3. godot --export-release "Windows Desktop" ==='
  & $godot --headless --path $proj --export-release 'Windows Desktop' 2>&1 | Select-Object -Last 4
  Write-Output '=== 4. copy exes to dist ==='
  Copy-Item "$proj\build\Aetherwing.exe" "$dist\Aetherwing.exe" -Force
  Copy-Item "$proj\build\Aetherwing.console.exe" "$dist\Aetherwing.console.exe" -Force -ErrorAction SilentlyContinue
  Write-Output ("Aetherwing.exe size: " + (Get-Item "$dist\Aetherwing.exe").Length)
} else {
  Write-Output '=== SKIP client export (SkipClientExport: 仅 dungeons/fashions 等服务端自包含配置改动) ==='
}

Write-Output '=== 5. sync server configs ==='
Copy-Item "$root\server\configs\*.json" "$dist\configs\" -Force

Write-Output '=== 6. clean db residue ==='
Get-ChildItem "$dist\server\aetherwing.db*","$dist\aetherwing.db*" -ErrorAction SilentlyContinue | Remove-Item -Force

Write-Output '=== 7. repack zip ==='
Push-Location "$root\dist"
python _repack.py 2>&1 | Select-Object -Last 2
python -c "import zipfile,re; z=zipfile.ZipFile('Aetherwing-Demo.zip'); print('testzip:', 'OK' if z.testzip() is None else z.testzip()); print('entries:', len(z.namelist())); db=[n for n in z.namelist() if re.search(r'aetherwing\.db',n) or n.endswith('.log')]; print('db/log residue:', db if db else 'none')"
Pop-Location

Write-Output '=== DIST REPACK DONE ==='
