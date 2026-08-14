# run_remaining.ps1 — 用修正版 run_one.cmd（stdin 关闭）跑剩余 10 个 walk sheet。
# Start-Process 启动 .cmd（cmd 的 < redirect 关闭 stdin，规避 bug-174），不再用 PowerShell pipe。
# 两波各 5，避开 OpenAI 限流。
$ErrorActionPreference = 'Continue'
$repo    = 'D:\Projects\MHQT'
$prompts = "$repo\tools\anim\prompts"
$staging = "$repo\client\AetherwingGodot\art\_staging"
# yaoqingsuo 已在探路时完成；剩 10 个
$stems = @('muxingge','chunzhique','haiguanlan','luochaoyin','fentianjin',
           'yanxiaoli','yanbudong','panlingyu','suanjiuzhang','tianxuanji')

function Run-Wave($list, $name) {
    $procs = @()
    foreach ($s in $list) {
        $pf   = "$prompts\app_class_${s}_walk.txt"
        $log  = "$prompts\app_class_${s}_walk.txt.out"
        Remove-Item $log -ErrorAction SilentlyContinue
        $p = Start-Process -FilePath "$repo\tools\anim\run_one.cmd" `
              -ArgumentList "`"$pf`"", "`"$log`"" -PassThru -WindowStyle Hidden
        $procs += $p
        "  [$name] launched $s pid=$($p.Id)" | Out-File -Encoding utf8 -Append "$prompts\_remaining_status.txt"
    }
    foreach ($p in $procs) { $p.WaitForExit() | Out-Null }
    "  [$name] all exited" | Out-File -Encoding utf8 -Append "$prompts\_remaining_status.txt"
}

"START $(Get-Date -Format o)" | Out-File -Encoding utf8 "$prompts\_remaining_status.txt"
Run-Wave $stems[0..4] 'wave1'
Run-Wave $stems[5..9] 'wave2'
"DONE_ALL $(Get-Date -Format o)" | Out-File -Encoding utf8 -Append "$prompts\_remaining_status.txt"
"`n--- staging 产物 ---" | Out-File -Encoding utf8 -Append "$prompts\_remaining_status.txt"
Get-ChildItem "$staging\app_class_*_walk.png" | Select-Object Name,@{N='KB';E={[int]($_.Length/1KB)}} | Out-File -Encoding utf8 -Append "$prompts\_remaining_status.txt"
