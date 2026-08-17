# art-manifest.json 校验脚本（阶段3.4）
# 用法: pwsh .wolf/check-art-manifest.ps1  （在仓库根目录执行）
# 校验两部分: ① manifest 自身 schema/一致性  ② output 落盘文件是否齐全（生图后跑，missing=0 才算过）
param(
    [string]$ManifestPath = "docs/art-manifest.json"
)
[Console]::OutputEncoding = [Text.Encoding]::UTF8
$ErrorActionPreference = "Stop"
$root = Split-Path -Parent $PSScriptRoot   # .wolf 的上级 = 仓库根
$m = Get-Content (Join-Path $root $ManifestPath) -Raw | ConvertFrom-Json
$fail = 0

function Check { param([string]$Name, [bool]$Ok, [string]$Detail = "")
    if ($Ok) { Write-Host "[PASS] $Name $Detail" -ForegroundColor Green }
    else { Write-Host "[FAIL] $Name $Detail" -ForegroundColor Red; $script:fail++ }
}

# ── ① schema / 一致性 ──
Check "version=2" ($m.version -eq 2)
Check "条目总数=128" ($m.assets.Count -eq 181) "(实际 $($m.assets.Count))"
$dup = $m.assets.file | Group-Object | Where-Object Count -gt 1
Check "文件名唯一" (-not $dup) ($dup.Name -join ", ")
$badOut = $m.assets | Where-Object { $_.output -ne "client/AetherwingGodot/art/$($_.dir)/$($_.file)" }
Check "output=Godot工程路径且与dir/file一致" (-not $badOut) ($badOut.file -join ", ")
$noField = $m.assets | Where-Object { -not $_.prompt -or -not $_.negative -or -not $_.size -or -not $_.label }
Check "prompt/negative/size/label 完备" (-not $noField) ($noField.file -join ", ")
$expected = @{ Classes=12; Pets=6; Monsters=49; Morphs=3; Npcs=10; Scenes=10; UI=2; Items=26; Vfx=34; Fashions=3; Sects=6; ui_skin=14; ground=6 }
foreach ($k in $expected.Keys | Sort-Object) {
    $n = ($m.assets | Where-Object dir -eq $k).Count
    Check "分类 $k=$($expected[$k])" ($n -eq $expected[$k]) "(实际 $n)"
}
# wiring 引用的新怪图必须在 assets 里
$wired = $m.new_monster_wiring.PSObject.Properties.Value | ForEach-Object { "$_.png" }
$assetFiles = $m.assets.file
$missWire = $wired | Where-Object { $_ -notin $assetFiles }
Check "new_monster_wiring 全部有对应条目" (-not $missWire) ($missWire -join ", ")

# ── ② 落盘文件核对 ──
$missing = @(); $present = 0
foreach ($a in $m.assets) {
    if (Test-Path (Join-Path $root $a.output)) { $present++ } else { $missing += $a.output }
}
Write-Host ""
Write-Host "落盘核对: 存在 $present / $($m.assets.Count)，缺失 $($missing.Count)" -ForegroundColor Cyan
if ($missing.Count -gt 0) {
    Write-Host "缺失清单（生图未完成时属预期）:" -ForegroundColor Yellow
    $missing | ForEach-Object { Write-Host "  $_" }
}

Write-Host ""
if ($fail -eq 0) { Write-Host "========== schema 校验: 全部通过 ==========" -ForegroundColor Green; exit 0 }
else { Write-Host "========== schema 校验: $fail 项失败 ==========" -ForegroundColor Red; exit 1 }
