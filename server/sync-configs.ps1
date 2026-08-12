# 同步配置表: server/configs → client/AetherwingGodot/configs
# 每次修改 server/configs/*.json 后必须执行，防止双份配置漂移（症状: 暗雷不触发/面板空白）。
param()
$src = Join-Path $PSScriptRoot "configs"
$dst = Join-Path (Split-Path $PSScriptRoot -Parent) "client\AetherwingGodot\configs"
robocopy $src $dst *.json /PURGE /NJH /NJS /NDL /NC /NS | Out-Null
if ($LASTEXITCODE -le 7) {
    Write-Host "[OK] configs 已同步 → $dst" -ForegroundColor Green
    exit 0
}
Write-Host "[FAIL] robocopy 退出码 $LASTEXITCODE" -ForegroundColor Red
exit 1
