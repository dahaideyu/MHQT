$ErrorActionPreference = 'Continue'
Get-Content -Raw -LiteralPath 'D:\Projects\MHQT\tools\anim\prompts\app_class_suanjiuzhang_walk.txt' | codex exec --skip-git-repo-check --sandbox workspace-write -C 'D:\Projects\MHQT' - *>&1 | Out-File -Encoding utf8 -LiteralPath 'D:\Projects\MHQT\tools\anim\prompts\app_class_suanjiuzhang_walk.txt.out'
