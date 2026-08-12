# 支线《红雾清影》任务链验证：q_pet_redmist_01 ~ q_pet_redmist_03 全流程走通
# 用法: 先启动后端 (dotnet run --project Aetherwing.Api)，再执行 .\redmist-quest-test.ps1
param(
    [string]$BaseUrl = "http://localhost:5000",
    [string]$DbPath = "$PSScriptRoot\Aetherwing.Api\aetherwing.db"
)

$ErrorActionPreference = "Stop"
$passed = 0
$failed = 0

function Invoke-Api {
    param([string]$Method, [string]$Path, $Body = $null, [string]$Token = $null)
    $headers = @{}
    if ($Token) { $headers["Authorization"] = "Bearer $Token" }
    $params = @{ Method = $Method; Uri = "$BaseUrl$Path"; Headers = $headers; ContentType = "application/json" }
    if ($null -ne $Body) { $params.Body = ($Body | ConvertTo-Json -Depth 5) }
    return Invoke-RestMethod @params
}

function Assert-Step {
    param([string]$Name, [bool]$Condition, [string]$Detail = "")
    if ($Condition) { Write-Host "[PASS] $Name $Detail" -ForegroundColor Green; $script:passed++ }
    else { Write-Host "[FAIL] $Name $Detail" -ForegroundColor Red; $script:failed++ }
}

function Set-QuestReady {
    param([int]$CharId, [string]$QuestId, [int]$Progress)
    $env:PYTHONIOENCODING = "utf-8"
    python -c "
import sqlite3
con = sqlite3.connect(r'$DbPath')
con.execute('UPDATE CharacterQuests SET Status=2, Progress=? WHERE CharacterId=? AND QuestDefId=?', ($Progress, $CharId, '$QuestId'))
con.commit()
con.close()
"
}

$suffix = Get-Random -Maximum 99999
$username = "rmtest$suffix"

# 1. 注册登录建角选角
$reg = Invoke-Api POST "/api/account/register" @{ username = $username; password = "test123456" }
Assert-Step "注册" ($reg.code -eq 0)
$login = Invoke-Api POST "/api/account/login" @{ username = $username; password = "test123456" }
$token = $login.data.token
Assert-Step "登录" ($null -ne $token)
$create = Invoke-Api POST "/api/character/create" @{ name = "红雾测试$suffix"; classId = "char_metal_m" } -Token $token
$charId = $create.data.id
Assert-Step "建角" ($charId -gt 0) "characterId=$charId"
$null = Invoke-Api POST "/api/character/select" @{ characterId = $charId } -Token $token

# 2. q_pet_redmist_01 红雾清影 (talk, giver=turnIn=阿芽)
$a1 = Invoke-Api POST "/api/quest/accept" @{ characterId = $charId; questId = "q_pet_redmist_01" } -Token $token
Assert-Step "接取 q_pet_redmist_01(红雾清影)" ($a1.code -eq 0) "→ $($a1.message)"
$t1 = Invoke-Api POST "/api/quest/turn-in" @{ characterId = $charId; questId = "q_pet_redmist_01" } -Token $token
Assert-Step "提交 q_pet_redmist_01" ($t1.code -eq 0) "exp+$($t1.data.exp) → $($t1.message)"

# 3. q_pet_redmist_02 不一样的雾 (kill x1 小树怪, minLevel4)
$env:PYTHONIOENCODING = "utf-8"
python -c "
import sqlite3
con = sqlite3.connect(r'$DbPath')
con.execute('UPDATE Characters SET Level=4 WHERE Id=? AND Level<4', ($charId,))
con.commit()
con.close()
"
$a2 = Invoke-Api POST "/api/quest/accept" @{ characterId = $charId; questId = "q_pet_redmist_02" } -Token $token
Assert-Step "接取 q_pet_redmist_02(不一样的雾)" ($a2.code -eq 0) "→ $($a2.message)"
Set-QuestReady -CharId $charId -QuestId "q_pet_redmist_02" -Progress 1
$t2 = Invoke-Api POST "/api/quest/turn-in" @{ characterId = $charId; questId = "q_pet_redmist_02" } -Token $token
Assert-Step "提交 q_pet_redmist_02" ($t2.code -eq 0) "exp+$($t2.data.exp) → $($t2.message)"

# 4. q_pet_redmist_03 认主 (talk 收尾)
$a3 = Invoke-Api POST "/api/quest/accept" @{ characterId = $charId; questId = "q_pet_redmist_03" } -Token $token
Assert-Step "接取 q_pet_redmist_03(认主)" ($a3.code -eq 0) "→ $($a3.message)"
$t3 = Invoke-Api POST "/api/quest/turn-in" @{ characterId = $charId; questId = "q_pet_redmist_03" } -Token $token
Assert-Step "提交 q_pet_redmist_03(收尾)" ($t3.code -eq 0) "exp+$($t3.data.exp) gold+$($t3.data.gold) → $($t3.message)"
$hasGrowthFruit = $t3.data.items | Where-Object { $_.itemId -eq "pet_growth_fruit" }
Assert-Step "收尾奖励含灵果脯x2" ($null -ne $hasGrowthFruit -and $hasGrowthFruit.quantity -eq 2)

Write-Host ""
Write-Host "========== 红雾清影 支线测试结果: $passed 通过 / $failed 失败 ==========" -ForegroundColor $(if ($failed -eq 0) { "Green" } else { "Red" })
if ($failed -gt 0) { exit 1 }
