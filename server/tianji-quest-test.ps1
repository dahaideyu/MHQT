# 主线·天机 任务链验证：q_tianji_01 ~ q_tianji_34 全流程走通
#   第一部（01~22）：蚀影→混沌教派→五大主城风声→收束章
#   第二部·渊声（23~28）：北海封印渗漏→寒潭谷→揭「补天余」→埋断剑岭伏笔
#   第二部·断剑（29~34）：星盘再变→断剑岭剑魄灵→补天余三百年旧案→埋星坠之渊终局
# 用法: 先启动后端 (dotnet run --project Aetherwing.Api)，再执行 .\tianji-quest-test.ps1
param(
    [string]$BaseUrl = "http://localhost:5000",
    [string]$DbPath = "$PSScriptRoot\Aetherwing.Api\aetherwing.db"
)

$ErrorActionPreference = "Stop"
$env:PYTHONWARNINGS = 'ignore'   # 抑制新版 Python datetime.utcnow DeprecationWarning 进 stderr 被 PS 当致命错误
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
    # kill 类型 turn-in 会校验 Progress>=target.count，必须两个字段一起改（沿用 wuxingmen-quest-test.ps1 既有做法）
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

function Add-InventoryItem {
    param([int]$CharId, [string]$ItemId, [int]$Qty)
    $env:PYTHONIOENCODING = "utf-8"
    python -c "
import sqlite3
con = sqlite3.connect(r'$DbPath')
cur = con.execute('SELECT SlotIndex FROM InventoryItems WHERE CharacterId=? ORDER BY SlotIndex DESC LIMIT 1', ($CharId,))
row = cur.fetchone()
slot = (row[0] + 1) if row else 0
con.execute('INSERT INTO InventoryItems (CharacterId, ItemDefId, Quantity, SlotIndex) VALUES (?, ?, ?, ?)', ($CharId, '$ItemId', $Qty, slot))
con.commit()
con.close()
"
}

function Complete-PrereqQuest {
    # 主线 q_tianji_01 的前置是 q_city_02（本身在主线最开头，需要走完 q_starter*/q_wild*/q_city_01 一整条链才能自然到达）。
    # 服务端 prereq 校验只看"该 QuestDefId 是否 Status=3"（QuestLogic.cs 单条直查，非链式回溯），
    # 沿用本项目"改DB验证复杂场景"的既有套路，直接插入一条已完成记录，把测试焦点留给新增的 q_tianji 链路本身。
    param([int]$CharId, [string]$QuestId, [int]$Progress)
    $env:PYTHONIOENCODING = "utf-8"
    python -c "
import sqlite3, datetime
con = sqlite3.connect(r'$DbPath')
now = datetime.datetime.utcnow().isoformat()
con.execute('INSERT INTO CharacterQuests (CharacterId, QuestDefId, Status, Progress, AcceptedAt, CompletedAt) VALUES (?, ?, 3, ?, ?, ?)', ($CharId, '$QuestId', $Progress, now, now))
con.commit()
con.close()
"
}

function Set-CharLevel {
    param([int]$CharId, [int]$Level)
    $env:PYTHONIOENCODING = "utf-8"
    python -c "
import sqlite3
con = sqlite3.connect(r'$DbPath')
con.execute('UPDATE Characters SET Level=? WHERE Id=? AND Level<?', ($Level, $CharId, $Level))
con.commit()
con.close()
"
}

$suffix = Get-Random -Maximum 99999
$username = "tjtest$suffix"

# 1. 注册登录建角选角
$reg = Invoke-Api POST "/api/account/register" @{ username = $username; password = "test123456" }
Assert-Step "注册" ($reg.code -eq 0)
$login = Invoke-Api POST "/api/account/login" @{ username = $username; password = "test123456" }
$token = $login.data.token
Assert-Step "登录" ($null -ne $token)
$create = Invoke-Api POST "/api/character/create" @{ name = "天机测试$suffix"; classId = "char_metal_m" } -Token $token
$charId = $create.data.id
Assert-Step "建角" ($charId -gt 0) "characterId=$charId"
$null = Invoke-Api POST "/api/character/select" @{ characterId = $charId } -Token $token

# 2. 直接把 q_city_02 标记为已完成（跳过主线前置九个任务的真实刷取），解锁 q_tianji_01
Complete-PrereqQuest -CharId $charId -QuestId "q_city_02" -Progress 1
Set-CharLevel -CharId $charId -Level 9

# 3. q_tianji_01 问天机 (talk, giver=白珩 turnIn=衍先生)
$a1 = Invoke-Api POST "/api/quest/accept" @{ characterId = $charId; questId = "q_tianji_01" } -Token $token
Assert-Step "接取 q_tianji_01(问天机)" ($a1.code -eq 0) "→ $($a1.message)"
$t1 = Invoke-Api POST "/api/quest/turn-in" @{ characterId = $charId; questId = "q_tianji_01" } -Token $token
Assert-Step "提交 q_tianji_01(见衍先生)" ($t1.code -eq 0) "exp+$($t1.data.exp) → $($t1.message)"

# 4. q_tianji_02 溯源 (kill x5 蚀影掠夺者)
Set-CharLevel -CharId $charId -Level 10
$a2 = Invoke-Api POST "/api/quest/accept" @{ characterId = $charId; questId = "q_tianji_02" } -Token $token
Assert-Step "接取 q_tianji_02(溯源)" ($a2.code -eq 0) "→ $($a2.message)"
Set-QuestReady -CharId $charId -QuestId "q_tianji_02" -Progress 5
$t2 = Invoke-Api POST "/api/quest/turn-in" @{ characterId = $charId; questId = "q_tianji_02" } -Token $token
Assert-Step "提交 q_tianji_02" ($t2.code -eq 0) "exp+$($t2.data.exp) → $($t2.message)"

# 5. q_tianji_03 残片为证 (collect x3 蚀影残片)
$a3 = Invoke-Api POST "/api/quest/accept" @{ characterId = $charId; questId = "q_tianji_03" } -Token $token
Assert-Step "接取 q_tianji_03(残片为证)" ($a3.code -eq 0) "→ $($a3.message)"
Add-InventoryItem -CharId $charId -ItemId "mat_shadow_shard" -Qty 3
$t3 = Invoke-Api POST "/api/quest/turn-in" @{ characterId = $charId; questId = "q_tianji_03" } -Token $token
Assert-Step "提交 q_tianji_03" ($t3.code -eq 0) "→ $($t3.message)"
$invAfter3 = Invoke-Api GET "/api/inventory?characterId=$charId" -Token $token
$stillHasShard = $invAfter3.data | Where-Object { $_.itemDefId -eq "mat_shadow_shard" }
Assert-Step "残片提交后已从背包扣除" ($null -eq $stillHasShard)

# 6. q_tianji_04 戍影再临 (kill x1 蚀影戍卫，reward 直接发混沌印记，确保叙事关键道具100%到手)
Set-CharLevel -CharId $charId -Level 11
$a4 = Invoke-Api POST "/api/quest/accept" @{ characterId = $charId; questId = "q_tianji_04" } -Token $token
Assert-Step "接取 q_tianji_04(戍影再临)" ($a4.code -eq 0) "→ $($a4.message)"
Set-QuestReady -CharId $charId -QuestId "q_tianji_04" -Progress 1
$t4 = Invoke-Api POST "/api/quest/turn-in" @{ characterId = $charId; questId = "q_tianji_04" } -Token $token
Assert-Step "提交 q_tianji_04" ($t4.code -eq 0) "exp+$($t4.data.exp) → $($t4.message)"
$hasChaosToken = $t4.data.items | Where-Object { $_.itemId -eq "mat_chaos_token" }
Assert-Step "奖励含混沌印记" ($null -ne $hasChaosToken -and $hasChaosToken.quantity -eq 1)

# 7. q_tianji_05 星盘之外 (talk 收尾)
$a5 = Invoke-Api POST "/api/quest/accept" @{ characterId = $charId; questId = "q_tianji_05" } -Token $token
Assert-Step "接取 q_tianji_05(星盘之外)" ($a5.code -eq 0) "→ $($a5.message)"
$t5 = Invoke-Api POST "/api/quest/turn-in" @{ characterId = $charId; questId = "q_tianji_05" } -Token $token
Assert-Step "提交 q_tianji_05(第一章收尾)" ($t5.code -eq 0) "exp+$($t5.data.exp) gold+$($t5.data.gold) → $($t5.message)"
$hasNimingPoint = $t5.data.items | Where-Object { $_.itemId -eq "mat_niming_point" }
Assert-Step "收尾奖励含逆命点x3" ($null -ne $hasNimingPoint -and $hasNimingPoint.quantity -eq 3)

# ── 第二章：青梧城·灵田异兆 (q_tianji_06~10) ──

# 8. q_tianji_06 灵田异兆 (talk, giver=衍先生 turnIn=梧老)
Set-CharLevel -CharId $charId -Level 12
$a6 = Invoke-Api POST "/api/quest/accept" @{ characterId = $charId; questId = "q_tianji_06" } -Token $token
Assert-Step "接取 q_tianji_06(灵田异兆)" ($a6.code -eq 0) "→ $($a6.message)"
$t6 = Invoke-Api POST "/api/quest/turn-in" @{ characterId = $charId; questId = "q_tianji_06" } -Token $token
Assert-Step "提交 q_tianji_06(见梧老)" ($t6.code -eq 0) "exp+$($t6.data.exp) → $($t6.message)"

# 9. q_tianji_07 芷萝的忧虑 (talk, giver=梧老 turnIn=芷萝，跨NPC)
$a7 = Invoke-Api POST "/api/quest/accept" @{ characterId = $charId; questId = "q_tianji_07" } -Token $token
Assert-Step "接取 q_tianji_07(芷萝的忧虑)" ($a7.code -eq 0) "→ $($a7.message)"
$t7 = Invoke-Api POST "/api/quest/turn-in" @{ characterId = $charId; questId = "q_tianji_07" } -Token $token
Assert-Step "提交 q_tianji_07(见芷萝)" ($t7.code -eq 0) "exp+$($t7.data.exp) → $($t7.message)"

# 10. q_tianji_08 灵田异兆·驱藤 (kill x5 泽中藤妖, minLevel 15 因目标图雾隐泽门槛15)
Set-CharLevel -CharId $charId -Level 15
$a8 = Invoke-Api POST "/api/quest/accept" @{ characterId = $charId; questId = "q_tianji_08" } -Token $token
Assert-Step "接取 q_tianji_08(驱藤)" ($a8.code -eq 0) "→ $($a8.message)"
Set-QuestReady -CharId $charId -QuestId "q_tianji_08" -Progress 5
$t8 = Invoke-Api POST "/api/quest/turn-in" @{ characterId = $charId; questId = "q_tianji_08" } -Token $token
Assert-Step "提交 q_tianji_08" ($t8.code -eq 0) "exp+$($t8.data.exp) → $($t8.message)"

# 11. q_tianji_09 雾中残页 (collect x2 蚀影残片)
$a9 = Invoke-Api POST "/api/quest/accept" @{ characterId = $charId; questId = "q_tianji_09" } -Token $token
Assert-Step "接取 q_tianji_09(雾中残页)" ($a9.code -eq 0) "→ $($a9.message)"
Add-InventoryItem -CharId $charId -ItemId "mat_shadow_shard" -Qty 2
$t9 = Invoke-Api POST "/api/quest/turn-in" @{ characterId = $charId; questId = "q_tianji_09" } -Token $token
Assert-Step "提交 q_tianji_09" ($t9.code -eq 0) "→ $($t9.message)"

# 12. q_tianji_10 风声 (talk 第二章收尾, turnIn 回梧老)
$a10 = Invoke-Api POST "/api/quest/accept" @{ characterId = $charId; questId = "q_tianji_10" } -Token $token
Assert-Step "接取 q_tianji_10(风声)" ($a10.code -eq 0) "→ $($a10.message)"
$t10 = Invoke-Api POST "/api/quest/turn-in" @{ characterId = $charId; questId = "q_tianji_10" } -Token $token
Assert-Step "提交 q_tianji_10(第二章收尾)" ($t10.code -eq 0) "exp+$($t10.data.exp) gold+$($t10.data.gold) → $($t10.message)"
$hasNimingPoint2 = $t10.data.items | Where-Object { $_.itemId -eq "mat_niming_point" }
Assert-Step "第二章收尾奖励含逆命点x3" ($null -ne $hasNimingPoint2 -and $hasNimingPoint2.quantity -eq 3)

# ── 第三章：白铁城·淬火之惑 (q_tianji_11~15) ──

# 13. q_tianji_11 淬火之惑 (talk, giver=梧老 turnIn=欧冶残，跨城)
Set-CharLevel -CharId $charId -Level 16
$a11 = Invoke-Api POST "/api/quest/accept" @{ characterId = $charId; questId = "q_tianji_11" } -Token $token
Assert-Step "接取 q_tianji_11(淬火之惑)" ($a11.code -eq 0) "→ $($a11.message)"
$t11 = Invoke-Api POST "/api/quest/turn-in" @{ characterId = $charId; questId = "q_tianji_11" } -Token $token
Assert-Step "提交 q_tianji_11(见欧冶残)" ($t11.code -eq 0) "exp+$($t11.data.exp) → $($t11.message)"

# 14. q_tianji_12 回火不对 (talk)
$a12 = Invoke-Api POST "/api/quest/accept" @{ characterId = $charId; questId = "q_tianji_12" } -Token $token
Assert-Step "接取 q_tianji_12(回火不对)" ($a12.code -eq 0) "→ $($a12.message)"
$t12 = Invoke-Api POST "/api/quest/turn-in" @{ characterId = $charId; questId = "q_tianji_12" } -Token $token
Assert-Step "提交 q_tianji_12" ($t12.code -eq 0) "exp+$($t12.data.exp) → $($t12.message)"

# 15. q_tianji_13 驱虫探砂 (kill x5 铁砂虫, minLevel 20 因目标图铁砂原门槛20)
Set-CharLevel -CharId $charId -Level 20
$a13 = Invoke-Api POST "/api/quest/accept" @{ characterId = $charId; questId = "q_tianji_13" } -Token $token
Assert-Step "接取 q_tianji_13(驱虫探砂)" ($a13.code -eq 0) "→ $($a13.message)"
Set-QuestReady -CharId $charId -QuestId "q_tianji_13" -Progress 5
$t13 = Invoke-Api POST "/api/quest/turn-in" @{ characterId = $charId; questId = "q_tianji_13" } -Token $token
Assert-Step "提交 q_tianji_13" ($t13.code -eq 0) "exp+$($t13.data.exp) → $($t13.message)"

# 16. q_tianji_14 账本上的空白 (talk, giver=欧冶残 turnIn=金算盘，跨NPC)
$a14 = Invoke-Api POST "/api/quest/accept" @{ characterId = $charId; questId = "q_tianji_14" } -Token $token
Assert-Step "接取 q_tianji_14(账本上的空白)" ($a14.code -eq 0) "→ $($a14.message)"
$t14 = Invoke-Api POST "/api/quest/turn-in" @{ characterId = $charId; questId = "q_tianji_14" } -Token $token
Assert-Step "提交 q_tianji_14(见金算盘)" ($t14.code -eq 0) "exp+$($t14.data.exp) → $($t14.message)"

# 17. q_tianji_15 白铁的答案 (talk 第三章收尾, turnIn 回欧冶残)
$a15 = Invoke-Api POST "/api/quest/accept" @{ characterId = $charId; questId = "q_tianji_15" } -Token $token
Assert-Step "接取 q_tianji_15(白铁的答案)" ($a15.code -eq 0) "→ $($a15.message)"
$t15 = Invoke-Api POST "/api/quest/turn-in" @{ characterId = $charId; questId = "q_tianji_15" } -Token $token
Assert-Step "提交 q_tianji_15(第三章收尾)" ($t15.code -eq 0) "exp+$($t15.data.exp) gold+$($t15.data.gold) → $($t15.message)"
$hasNimingPoint3 = $t15.data.items | Where-Object { $_.itemId -eq "mat_niming_point" }
Assert-Step "第三章收尾奖励含逆命点x3" ($null -ne $hasNimingPoint3 -and $hasNimingPoint3.quantity -eq 3)

# ── 第四章：玄水城·水太深 (q_tianji_16~19，全程只见墨鳞的城内自证章节) ──

# 18. q_tianji_16 水太深 (talk, giver=欧冶残 turnIn=墨鳞，跨城)
Set-CharLevel -CharId $charId -Level 21
$a16 = Invoke-Api POST "/api/quest/accept" @{ characterId = $charId; questId = "q_tianji_16" } -Token $token
Assert-Step "接取 q_tianji_16(水太深)" ($a16.code -eq 0) "→ $($a16.message)"
$t16 = Invoke-Api POST "/api/quest/turn-in" @{ characterId = $charId; questId = "q_tianji_16" } -Token $token
Assert-Step "提交 q_tianji_16(见墨鳞)" ($t16.code -eq 0) "exp+$($t16.data.exp) → $($t16.message)"

# 19. q_tianji_17 退潮的证物 (collect x2 蚀影残片)
$a17 = Invoke-Api POST "/api/quest/accept" @{ characterId = $charId; questId = "q_tianji_17" } -Token $token
Assert-Step "接取 q_tianji_17(退潮的证物)" ($a17.code -eq 0) "→ $($a17.message)"
Add-InventoryItem -CharId $charId -ItemId "mat_shadow_shard" -Qty 2
$t17 = Invoke-Api POST "/api/quest/turn-in" @{ characterId = $charId; questId = "q_tianji_17" } -Token $token
Assert-Step "提交 q_tianji_17" ($t17.code -eq 0) "→ $($t17.message)"

# 20. q_tianji_18 北海之下 (talk)
$a18 = Invoke-Api POST "/api/quest/accept" @{ characterId = $charId; questId = "q_tianji_18" } -Token $token
Assert-Step "接取 q_tianji_18(北海之下)" ($a18.code -eq 0) "→ $($a18.message)"
$t18 = Invoke-Api POST "/api/quest/turn-in" @{ characterId = $charId; questId = "q_tianji_18" } -Token $token
Assert-Step "提交 q_tianji_18" ($t18.code -eq 0) "exp+$($t18.data.exp) → $($t18.message)"

# 21. q_tianji_19 水太深，命更深 (talk 第四章收尾)
$a19 = Invoke-Api POST "/api/quest/accept" @{ characterId = $charId; questId = "q_tianji_19" } -Token $token
Assert-Step "接取 q_tianji_19(水太深，命更深)" ($a19.code -eq 0) "→ $($a19.message)"
$t19 = Invoke-Api POST "/api/quest/turn-in" @{ characterId = $charId; questId = "q_tianji_19" } -Token $token
Assert-Step "提交 q_tianji_19(第四章收尾)" ($t19.code -eq 0) "exp+$($t19.data.exp) gold+$($t19.data.gold) → $($t19.message)"
$hasNimingPoint4 = $t19.data.items | Where-Object { $_.itemId -eq "mat_niming_point" }
Assert-Step "第四章收尾奖励含逆命点x3" ($null -ne $hasNimingPoint4 -and $hasNimingPoint4.quantity -eq 3)

# ── 收束章：回天机门·四方风声 (q_tianji_20~22，问天机 第一部 完结) ──

# 22. q_tianji_20 四方风声 (talk, giver=墨鳞 turnIn=衍先生，跨城回天机门)
Set-CharLevel -CharId $charId -Level 22
$a20 = Invoke-Api POST "/api/quest/accept" @{ characterId = $charId; questId = "q_tianji_20" } -Token $token
Assert-Step "接取 q_tianji_20(四方风声)" ($a20.code -eq 0) "→ $($a20.message)"
$t20 = Invoke-Api POST "/api/quest/turn-in" @{ characterId = $charId; questId = "q_tianji_20" } -Token $token
Assert-Step "提交 q_tianji_20(回衍先生)" ($t20.code -eq 0) "exp+$($t20.data.exp) → $($t20.message)"

# 23. q_tianji_21 推演 (kill x5 蚀影掠夺者，护卫推演)
$a21 = Invoke-Api POST "/api/quest/accept" @{ characterId = $charId; questId = "q_tianji_21" } -Token $token
Assert-Step "接取 q_tianji_21(推演)" ($a21.code -eq 0) "→ $($a21.message)"
Set-QuestReady -CharId $charId -QuestId "q_tianji_21" -Progress 5
$t21 = Invoke-Api POST "/api/quest/turn-in" @{ characterId = $charId; questId = "q_tianji_21" } -Token $token
Assert-Step "提交 q_tianji_21" ($t21.code -eq 0) "exp+$($t21.data.exp) → $($t21.message)"

# 24. q_tianji_22 谁在数着我们的命 (talk 问天机·第一部完结收尾)
$a22 = Invoke-Api POST "/api/quest/accept" @{ characterId = $charId; questId = "q_tianji_22" } -Token $token
Assert-Step "接取 q_tianji_22(谁在数着我们的命)" ($a22.code -eq 0) "→ $($a22.message)"
$t22 = Invoke-Api POST "/api/quest/turn-in" @{ characterId = $charId; questId = "q_tianji_22" } -Token $token
Assert-Step "提交 q_tianji_22(问天机第一部完结)" ($t22.code -eq 0) "exp+$($t22.data.exp) gold+$($t22.data.gold) → $($t22.message)"
$hasNimingPoint5 = $t22.data.items | Where-Object { $_.itemId -eq "mat_niming_point" }
Assert-Step "完结收尾奖励含逆命点x5" ($null -ne $hasNimingPoint5 -and $hasNimingPoint5.quantity -eq 5)
$hasSoulbead = $t22.data.items | Where-Object { $_.itemId -eq "soulbead" }
Assert-Step "完结收尾奖励含灵魂珠" ($null -ne $hasSoulbead -and $hasSoulbead.quantity -eq 1)

# ===== 问天机·第二部 第一章「渊声」q_tianji_23~28（北海封印渗漏·揭「补天余」）=====
Set-CharLevel -CharId $charId -Level 22
# 25. q_tianji_23 渊声 (talk, 衍先生发现北海镇星松了一丝)
$a23 = Invoke-Api POST "/api/quest/accept" @{ characterId = $charId; questId = "q_tianji_23" } -Token $token
Assert-Step "接取 q_tianji_23(渊声)" ($a23.code -eq 0) "→ $($a23.message)"
$t23 = Invoke-Api POST "/api/quest/turn-in" @{ characterId = $charId; questId = "q_tianji_23" } -Token $token
Assert-Step "提交 q_tianji_23(渊声)" ($t23.code -eq 0) "exp+$($t23.data.exp) → $($t23.message)"

# 26. q_tianji_24 潮信 (talk 跨图, 衍先生→墨鳞)
Set-CharLevel -CharId $charId -Level 23
$a24 = Invoke-Api POST "/api/quest/accept" @{ characterId = $charId; questId = "q_tianji_24" } -Token $token
Assert-Step "接取 q_tianji_24(潮信)" ($a24.code -eq 0) "→ $($a24.message)"
$t24 = Invoke-Api POST "/api/quest/turn-in" @{ characterId = $charId; questId = "q_tianji_24" } -Token $token
Assert-Step "提交 q_tianji_24(见墨鳞·确认异寒)" ($t24.code -eq 0) "exp+$($t24.data.exp) → $($t24.message)"

# 27. q_tianji_25 寒潭异象 (kill x5 寒霜狐)
Set-CharLevel -CharId $charId -Level 25
$a25 = Invoke-Api POST "/api/quest/accept" @{ characterId = $charId; questId = "q_tianji_25" } -Token $token
Assert-Step "接取 q_tianji_25(寒潭异象)" ($a25.code -eq 0) "→ $($a25.message)"
Set-QuestReady -CharId $charId -QuestId "q_tianji_25" -Progress 5
$t25 = Invoke-Api POST "/api/quest/turn-in" @{ characterId = $charId; questId = "q_tianji_25" } -Token $token
Assert-Step "提交 q_tianji_25(清瘋化寒霜狐)" ($t25.code -eq 0) "→ $($t25.message)"

# 28. q_tianji_26 冰下的字 (collect x5 蚀影残片)
Set-CharLevel -CharId $charId -Level 27
$a26 = Invoke-Api POST "/api/quest/accept" @{ characterId = $charId; questId = "q_tianji_26" } -Token $token
Assert-Step "接取 q_tianji_26(冰下的字)" ($a26.code -eq 0) "→ $($a26.message)"
Add-InventoryItem -CharId $charId -ItemId "mat_shadow_shard" -Qty 5
$t26 = Invoke-Api POST "/api/quest/turn-in" @{ characterId = $charId; questId = "q_tianji_26" } -Token $token
Assert-Step "提交 q_tianji_26(拓裂封咒纹)" ($t26.code -eq 0) "→ $($t26.message)"

# 29. q_tianji_27 墨鳞认出的字 (talk, 揭「补天余」)
Set-CharLevel -CharId $charId -Level 28
$a27 = Invoke-Api POST "/api/quest/accept" @{ characterId = $charId; questId = "q_tianji_27" } -Token $token
Assert-Step "接取 q_tianji_27(墨鳞认出的字)" ($a27.code -eq 0) "→ $($a27.message)"
$t27 = Invoke-Api POST "/api/quest/turn-in" @{ characterId = $charId; questId = "q_tianji_27" } -Token $token
Assert-Step "提交 q_tianji_27(揭补天余)" ($t27.code -eq 0) "→ $($t27.message)"
$hasChaosToken = $t27.data.items | Where-Object { $_.itemId -eq "mat_chaos_token" }
Assert-Step "q_tianji_27 奖励含混沌印记" ($null -ne $hasChaosToken -and $hasChaosToken.quantity -eq 1)

# 30. q_tianji_28 更深处的声音 (talk, 埋断剑岭伏笔·第二部渊声完结)
Set-CharLevel -CharId $charId -Level 30
$a28 = Invoke-Api POST "/api/quest/accept" @{ characterId = $charId; questId = "q_tianji_28" } -Token $token
Assert-Step "接取 q_tianji_28(更深处的声音)" ($a28.code -eq 0) "→ $($a28.message)"
$t28 = Invoke-Api POST "/api/quest/turn-in" @{ characterId = $charId; questId = "q_tianji_28" } -Token $token
Assert-Step "提交 q_tianji_28(渊声完结)" ($t28.code -eq 0) "exp+$($t28.data.exp) gold+$($t28.data.gold) → $($t28.message)"
$hasNimingPoint3 = $t28.data.items | Where-Object { $_.itemId -eq "mat_niming_point" }
Assert-Step "第二部完结奖励含逆命点x3" ($null -ne $hasNimingPoint3 -and $hasNimingPoint3.quantity -eq 3)

# ===== 问天机·第二部 第二章「断剑」q_tianji_29~34（断剑岭封印·剑魄灵·补天余三百年旧案）=====
Set-CharLevel -CharId $charId -Level 42
# 31. q_tianji_29 星盘再变 (talk, 衍先生星盘变叫玩家去)
$a29 = Invoke-Api POST "/api/quest/accept" @{ characterId = $charId; questId = "q_tianji_29" } -Token $token
Assert-Step "接取 q_tianji_29(星盘再变)" ($a29.code -eq 0) "→ $($a29.message)"
$t29 = Invoke-Api POST "/api/quest/turn-in" @{ characterId = $charId; questId = "q_tianji_29" } -Token $token
Assert-Step "提交 q_tianji_29(星盘再变)" ($t29.code -eq 0) "exp+$($t29.data.exp) → $($t29.message)"

# 32. q_tianji_30 铸废的剑 (talk 跨图, 衍先生→欧冶残)
Set-CharLevel -CharId $charId -Level 43
$a30 = Invoke-Api POST "/api/quest/accept" @{ characterId = $charId; questId = "q_tianji_30" } -Token $token
Assert-Step "接取 q_tianji_30(铸废的剑)" ($a30.code -eq 0) "→ $($a30.message)"
$t30 = Invoke-Api POST "/api/quest/turn-in" @{ characterId = $charId; questId = "q_tianji_30" } -Token $token
Assert-Step "提交 q_tianji_30(欧冶残讲来历)" ($t30.code -eq 0) "exp+$($t30.data.exp) → $($t30.message)"

# 33. q_tianji_31 剑魄的考验 (kill x5 剑魄灵)
Set-CharLevel -CharId $charId -Level 45
$a31 = Invoke-Api POST "/api/quest/accept" @{ characterId = $charId; questId = "q_tianji_31" } -Token $token
Assert-Step "接取 q_tianji_31(剑魄的考验)" ($a31.code -eq 0) "→ $($a31.message)"
Set-QuestReady -CharId $charId -QuestId "q_tianji_31" -Progress 5
$t31 = Invoke-Api POST "/api/quest/turn-in" @{ characterId = $charId; questId = "q_tianji_31" } -Token $token
Assert-Step "提交 q_tianji_31(清剑魄灵)" ($t31.code -eq 0) "→ $($t31.message)"

# 34. q_tianji_32 剑魄的低语 (collect x3 剑魄碎片/mat_feather)
Set-CharLevel -CharId $charId -Level 46
$a32 = Invoke-Api POST "/api/quest/accept" @{ characterId = $charId; questId = "q_tianji_32" } -Token $token
Assert-Step "接取 q_tianji_32(剑魄的低语)" ($a32.code -eq 0) "→ $($a32.message)"
Add-InventoryItem -CharId $charId -ItemId "mat_feather" -Qty 3
$t32 = Invoke-Api POST "/api/quest/turn-in" @{ characterId = $charId; questId = "q_tianji_32" } -Token $token
Assert-Step "提交 q_tianji_32(读剑魄记忆)" ($t32.code -eq 0) "→ $($t32.message)"

# 35. q_tianji_33 残甲下的契 (kill x3 残甲卫)
Set-CharLevel -CharId $charId -Level 47
$a33 = Invoke-Api POST "/api/quest/accept" @{ characterId = $charId; questId = "q_tianji_33" } -Token $token
Assert-Step "接取 q_tianji_33(残甲下的契)" ($a33.code -eq 0) "→ $($a33.message)"
Set-QuestReady -CharId $charId -QuestId "q_tianji_33" -Progress 3
$t33 = Invoke-Api POST "/api/quest/turn-in" @{ characterId = $charId; questId = "q_tianji_33" } -Token $token
Assert-Step "提交 q_tianji_33(清残甲卫)" ($t33.code -eq 0) "→ $($t33.message)"

# 36. q_tianji_34 剑鸣 (talk 跨图, 欧冶残→衍先生·第二部完结)
Set-CharLevel -CharId $charId -Level 48
$a34 = Invoke-Api POST "/api/quest/accept" @{ characterId = $charId; questId = "q_tianji_34" } -Token $token
Assert-Step "接取 q_tianji_34(剑鸣)" ($a34.code -eq 0) "→ $($a34.message)"
$t34 = Invoke-Api POST "/api/quest/turn-in" @{ characterId = $charId; questId = "q_tianji_34" } -Token $token
Assert-Step "提交 q_tianji_34(断剑章完结)" ($t34.code -eq 0) "exp+$($t34.data.exp) gold+$($t34.data.gold) → $($t34.message)"
$hasNimingPoint5 = $t34.data.items | Where-Object { $_.itemId -eq "mat_niming_point" }
Assert-Step "断剑章完结奖励含逆命点x5" ($null -ne $hasNimingPoint5 -and $hasNimingPoint5.quantity -eq 5)

Write-Host ""
Write-Host "========== 主线·天机 测试结果: $passed 通过 / $failed 失败 ==========" -ForegroundColor $(if ($failed -eq 0) { "Green" } else { "Red" })
if ($failed -gt 0) { exit 1 }
