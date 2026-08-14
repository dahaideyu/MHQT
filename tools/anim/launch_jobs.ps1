# launch_jobs.ps1 — 为每个 job 写独立 .run.ps1，全部 detached 启动（不等待）。
# 每个 .run.ps1: 把 prompt 文件 pipe 给 codex exec，输出落到 <prompt>.out。
$repo = 'D:\Projects\MHQT'
$jobsFile = "$repo\tools\anim\prompts\_jobs.txt"
$jobs = Get-Content $jobsFile | Where-Object { $_.Trim() }
$dir = "$repo\tools\anim\prompts"
Remove-Item "$dir\*.run.ps1","$dir\*.out" -ErrorAction SilentlyContinue
foreach ($line in $jobs) {
    $parts = $line.Split('|')
    $stem = $parts[0]; $pf = $parts[1]
    $runps = "$dir\$stem.run.ps1"
    $out = "$pf.out"
    $script = @"
`$ErrorActionPreference = 'Continue'
Get-Content -Raw -LiteralPath '$pf' | codex exec --skip-git-repo-check --sandbox workspace-write -C '$repo' - *>&1 | Out-File -Encoding utf8 -LiteralPath '$out'
"@
    $script | Out-File -Encoding utf8 -LiteralPath $runps
    Start-Process pwsh -ArgumentList '-NoProfile','-File',$runps -WindowStyle Hidden
}
"Launched $($jobs.Count) detached jobs at $(Get-Date -Format o)" | Out-File -Encoding utf8 "$dir\_launch.txt"
