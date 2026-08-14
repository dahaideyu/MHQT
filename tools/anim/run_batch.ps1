# run_batch.ps1 — 并行跑 walk sprite sheet 生成。每个 job 起一个 pwsh 进程：
#   Get-Content -Raw <prompt> | codex exec ... -   （codex.ps1 在 pwsh 会话里才能正确解析）
# 分两波（6+5）避免 OpenAI 限流。
$ErrorActionPreference = 'Continue'
$repo = 'D:\Projects\MHQT'
$jobsFile = "$repo\tools\anim\prompts\_jobs.txt"
$LogFile = "$repo\tools\anim\prompts\_batch_status.txt"
"START $(Get-Date -Format o)" | Out-File -Encoding utf8 $LogFile
$jobs = Get-Content $jobsFile | Where-Object { $_.Trim() }

function Run-Wave($list, $name) {
    $procs = @()
    foreach ($line in $list) {
        $parts = $line.Split('|')
        $stem = $parts[0]; $pf = $parts[1]
        $outLog = "$pf.out"
        $cmd = "Get-Content -Raw -LiteralPath '$pf' | codex exec --skip-git-repo-check --sandbox workspace-write -C '$repo' - *>&1 | Out-File -Encoding utf8 -LiteralPath '$outLog'"
        $p = Start-Process pwsh -ArgumentList '-NoProfile','-Command',$cmd -PassThru -WindowStyle Hidden
        $procs += $p
        "  [$name] launched $stem pid=$($p.Id)" | Out-File -Encoding utf8 -Append $LogFile
    }
    foreach ($p in $procs) { $p.WaitForExit() | Out-Null }
    "  [$name] all done" | Out-File -Encoding utf8 -Append $LogFile
}

$w1 = $jobs[0..5]; $w2 = $jobs[6..10]
"Wave1 $($w1.Count)" | Out-File -Encoding utf8 -Append $LogFile
Run-Wave $w1 'wave1'
"Wave2 $($w2.Count)" | Out-File -Encoding utf8 -Append $LogFile
Run-Wave $w2 'wave2'
"DONE $(Get-Date -Format o)" | Out-File -Encoding utf8 -Append $LogFile
"`n--- staging 产物 ---" | Out-File -Encoding utf8 -Append $LogFile
Get-ChildItem "$repo\client\AetherwingGodot\art\_staging\*_walk.png" | Select-Object Name,@{N='KB';E={[int]($_.Length/1KB)}} | Out-File -Encoding utf8 -Append $LogFile
