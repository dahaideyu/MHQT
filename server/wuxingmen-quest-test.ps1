# 《五行门》支线任务链验证：q_wx_01 ~ q_wx_08 全流程走通
# 用法: 先启动后端 (dotnet run --project Aetherwing.Api)，再执行 .\wuxingmen-quest-test.ps1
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
    # 直接把某任务标记为"可提交"（Status=2 且 Progress=需求数），跳过击杀计数的真实刷取，
    # 用于验证 turn-in 链路本身（模式沿用本项目"改DB验证复杂场景"的既有做法）。
    # kill 类型 turn-in 会校验 Progress>=target.count，必须两个字段一起改。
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

$suffix = Get-Random -Maximum 99999
$username = "wxtest$suffix"

# 1. 注册登录建角选角
$reg = Invoke-Api POST "/api/account/register" @{ username = $username; password = "test123456" }
Assert-Step "注册" ($reg.code -eq 0)
$login = Invoke-Api POST "/api/account/login" @{ username = $username; password = "test123456" }
$token = $login.data.token
Assert-Step "登录" ($null -ne $token)
$create = Invoke-Api POST "/api/character/create" @{ name = "五行测试$suffix"; classId = "char_metal_m" } -Token $token
$charId = $create.data.id
Assert-Step "建角(黑铁钥男)" ($charId -gt 0) "characterId=$charId"
$null = Invoke-Api POST "/api/character/select" @{ characterId = $charId } -Token $token

# 2. 移动到城南郊外
$move = Invoke-Api POST "/api/map/move" @{ characterId = $charId; mapId = "map_chengnan"; x = 0; y = 0; z = 0 } -Token $token
Assert-Step "移动到城南郊外" ($move.code -eq 0)

# 3. q_wx_01 命隙微光 (talk)
$a1 = Invoke-Api POST "/api/quest/accept" @{ characterId = $charId; questId = "q_wx_01" } -Token $token
Assert-Step "接取 q_wx_01(命隙微光)" ($a1.code -eq 0) "→ $($a1.message)"
$t1 = Invoke-Api POST "/api/quest/turn-in" @{ characterId = $charId; questId = "q_wx_01" } -Token $token
Assert-Step "提交 q_wx_01" ($t1.code -eq 0) "exp+$($t1.data.exp)"

# 4. q_wx_02 出镇历练 (kill x5，改DB模拟计数已满，验证turn-in链路)
$a2 = Invoke-Api POST "/api/quest/accept" @{ characterId = $charId; questId = "q_wx_02" } -Token $token
Assert-Step "接取 q_wx_02(出镇历练)" ($a2.code -eq 0) "→ $($a2.message)"
Set-QuestReady -CharId $charId -QuestId "q_wx_02" -Progress 5
$t2 = Invoke-Api POST "/api/quest/turn-in" @{ characterId = $charId; questId = "q_wx_02" } -Token $token
Assert-Step "提交 q_wx_02" ($t2.code -eq 0) "exp+$($t2.data.exp) gold+$($t2.data.gold) → $($t2.message)"

# 5. q_wx_03 精灵摊位 (talk, giver!=turnIn)
$a3 = Invoke-Api POST "/api/quest/accept" @{ characterId = $charId; questId = "q_wx_03" } -Token $token
Assert-Step "接取 q_wx_03(精灵摊位)" ($a3.code -eq 0) "→ $($a3.message)"
$t3 = Invoke-Api POST "/api/quest/turn-in" @{ characterId = $charId; questId = "q_wx_03" } -Token $token
Assert-Step "提交 q_wx_03(找叶青萝)" ($t3.code -eq 0)

# 6-9. 门徒之墓四问 (collect，DB直接发材料后验证turn-in会正确扣除库存)
$collectSteps = @(
    @{ id = "q_wx_04"; item = "mat_woodsprig"; name = "万物复苏" },
    @{ id = "q_wx_05"; item = "mat_dulliron"; name = "重剑无锋" },
    @{ id = "q_wx_06"; item = "mat_feather"; name = "生命之光" },
    @{ id = "q_wx_07"; item = "potion_hp_small"; name = "生命之源" }
)
foreach ($step in $collectSteps) {
    $ac = Invoke-Api POST "/api/quest/accept" @{ characterId = $charId; questId = $step.id } -Token $token
    Assert-Step "接取 $($step.id)($($step.name))" ($ac.code -eq 0) "→ $($ac.message)"
    Add-InventoryItem -CharId $charId -ItemId $step.item -Qty 1
    $tn = Invoke-Api POST "/api/quest/turn-in" @{ characterId = $charId; questId = $step.id } -Token $token
    Assert-Step "提交 $($step.id)" ($tn.code -eq 0) "→ $($tn.message)"
}
$invAfter = Invoke-Api GET "/api/inventory?characterId=$charId" -Token $token
$stillHasWoodsprig = $invAfter.data | Where-Object { $_.itemDefId -eq "mat_woodsprig" }
Assert-Step "门徒之墓材料提交后已从背包扣除" ($null -eq $stillHasWoodsprig)

# 10. q_wx_08 五行之门 (收尾)
$a8 = Invoke-Api POST "/api/quest/accept" @{ characterId = $charId; questId = "q_wx_08" } -Token $token
Assert-Step "接取 q_wx_08(五行之门)" ($a8.code -eq 0) "→ $($a8.message)"
$t8 = Invoke-Api POST "/api/quest/turn-in" @{ characterId = $charId; questId = "q_wx_08" } -Token $token
Assert-Step "提交 q_wx_08(收尾)" ($t8.code -eq 0) "exp+$($t8.data.exp) gold+$($t8.data.gold) → $($t8.message)"
$hasNimingPoint = $t8.data.items | Where-Object { $_.itemId -eq "mat_niming_point" }
Assert-Step "收尾奖励含逆命点" ($null -ne $hasNimingPoint -and $hasNimingPoint.quantity -eq 2)

# ── 第二章：金之试炼 (q_wx_09~13) ──

# 11. q_wx_09 黑铁钥的家书 (talk)
$a9 = Invoke-Api POST "/api/quest/accept" @{ characterId = $charId; questId = "q_wx_09" } -Token $token
Assert-Step "接取 q_wx_09(黑铁钥的家书)" ($a9.code -eq 0) "→ $($a9.message)"
$t9 = Invoke-Api POST "/api/quest/turn-in" @{ characterId = $charId; questId = "q_wx_09" } -Token $token
Assert-Step "提交 q_wx_09" ($t9.code -eq 0) "exp+$($t9.data.exp) → $($t9.message)"

# 12. q_wx_10 回礼·钝铁再寻 (collect x2)
$a10 = Invoke-Api POST "/api/quest/accept" @{ characterId = $charId; questId = "q_wx_10" } -Token $token
Assert-Step "接取 q_wx_10(回礼·钝铁再寻)" ($a10.code -eq 0) "→ $($a10.message)"
Add-InventoryItem -CharId $charId -ItemId "mat_dulliron" -Qty 2
$t10 = Invoke-Api POST "/api/quest/turn-in" @{ characterId = $charId; questId = "q_wx_10" } -Token $token
Assert-Step "提交 q_wx_10" ($t10.code -eq 0) "→ $($t10.message)"

# 13. q_wx_11 拜见二长老 (talk, giver!=turnIn, 跨地图 map_sect_metal)
$a11 = Invoke-Api POST "/api/quest/accept" @{ characterId = $charId; questId = "q_wx_11" } -Token $token
Assert-Step "接取 q_wx_11(拜见二长老)" ($a11.code -eq 0) "→ $($a11.message)"
$t11 = Invoke-Api POST "/api/quest/turn-in" @{ characterId = $charId; questId = "q_wx_11" } -Token $token
Assert-Step "提交 q_wx_11(找金无竟)" ($t11.code -eq 0) "→ $($t11.message)"

# 14. q_wx_12 护脉外围 (kill x5)
# 纯 API 走任务链攒的经验不够 minLevel 5——真实玩家路上打暗雷会持续升级，这里改DB模拟等级追上
$env:PYTHONIOENCODING = "utf-8"
python -c "
import sqlite3
con = sqlite3.connect(r'$DbPath')
con.execute('UPDATE Characters SET Level=5 WHERE Id=? AND Level<5', ($charId,))
con.commit()
con.close()
"
$a12 = Invoke-Api POST "/api/quest/accept" @{ characterId = $charId; questId = "q_wx_12" } -Token $token
Assert-Step "接取 q_wx_12(护脉外围)" ($a12.code -eq 0) "→ $($a12.message)"
Set-QuestReady -CharId $charId -QuestId "q_wx_12" -Progress 5
$t12 = Invoke-Api POST "/api/quest/turn-in" @{ characterId = $charId; questId = "q_wx_12" } -Token $token
Assert-Step "提交 q_wx_12" ($t12.code -eq 0) "exp+$($t12.data.exp) → $($t12.message)"

# 15. q_wx_13 以锋断命 (收尾)
$a13 = Invoke-Api POST "/api/quest/accept" @{ characterId = $charId; questId = "q_wx_13" } -Token $token
Assert-Step "接取 q_wx_13(以锋断命)" ($a13.code -eq 0) "→ $($a13.message)"
$t13 = Invoke-Api POST "/api/quest/turn-in" @{ characterId = $charId; questId = "q_wx_13" } -Token $token
Assert-Step "提交 q_wx_13(第二章收尾)" ($t13.code -eq 0) "exp+$($t13.data.exp) gold+$($t13.data.gold) → $($t13.message)"
$hasNimingPoint2 = $t13.data.items | Where-Object { $_.itemId -eq "mat_niming_point" }
Assert-Step "第二章收尾奖励含逆命点x3" ($null -ne $hasNimingPoint2 -and $hasNimingPoint2.quantity -eq 3)

# ── 第三章：木之试炼 (q_wx_14~18) ──

# 16. q_wx_14 青萝的心事 (talk, minLevel 6)
$env:PYTHONIOENCODING = "utf-8"
python -c "
import sqlite3
con = sqlite3.connect(r'$DbPath')
con.execute('UPDATE Characters SET Level=6 WHERE Id=? AND Level<6', ($charId,))
con.commit()
con.close()
"
$a14 = Invoke-Api POST "/api/quest/accept" @{ characterId = $charId; questId = "q_wx_14" } -Token $token
Assert-Step "接取 q_wx_14(青萝的心事)" ($a14.code -eq 0) "→ $($a14.message)"
$t14 = Invoke-Api POST "/api/quest/turn-in" @{ characterId = $charId; questId = "q_wx_14" } -Token $token
Assert-Step "提交 q_wx_14" ($t14.code -eq 0) "exp+$($t14.data.exp) → $($t14.message)"

# 17. q_wx_15 生机的样本 (collect x3, 跨图 turnIn 春满衣)
$a15 = Invoke-Api POST "/api/quest/accept" @{ characterId = $charId; questId = "q_wx_15" } -Token $token
Assert-Step "接取 q_wx_15(生机的样本)" ($a15.code -eq 0) "→ $($a15.message)"
Add-InventoryItem -CharId $charId -ItemId "mat_woodsprig" -Qty 3
$t15 = Invoke-Api POST "/api/quest/turn-in" @{ characterId = $charId; questId = "q_wx_15" } -Token $token
Assert-Step "提交 q_wx_15(交春满衣)" ($t15.code -eq 0) "→ $($t15.message)"

# 18. q_wx_16 涧中的躁动 (kill x5 青竹蛇, minLevel 10)
$env:PYTHONIOENCODING = "utf-8"
python -c "
import sqlite3
con = sqlite3.connect(r'$DbPath')
con.execute('UPDATE Characters SET Level=10 WHERE Id=? AND Level<10', ($charId,))
con.commit()
con.close()
"
$a16 = Invoke-Api POST "/api/quest/accept" @{ characterId = $charId; questId = "q_wx_16" } -Token $token
Assert-Step "接取 q_wx_16(涧中的躁动)" ($a16.code -eq 0) "→ $($a16.message)"
Set-QuestReady -CharId $charId -QuestId "q_wx_16" -Progress 5
$t16 = Invoke-Api POST "/api/quest/turn-in" @{ characterId = $charId; questId = "q_wx_16" } -Token $token
Assert-Step "提交 q_wx_16" ($t16.code -eq 0) "exp+$($t16.data.exp) → $($t16.message)"

# 19. q_wx_17 生息药引 (collect x3 灵晶尘)
$a17 = Invoke-Api POST "/api/quest/accept" @{ characterId = $charId; questId = "q_wx_17" } -Token $token
Assert-Step "接取 q_wx_17(生息药引)" ($a17.code -eq 0) "→ $($a17.message)"
Add-InventoryItem -CharId $charId -ItemId "mat_spirit_dust" -Qty 3
$t17 = Invoke-Api POST "/api/quest/turn-in" @{ characterId = $charId; questId = "q_wx_17" } -Token $token
Assert-Step "提交 q_wx_17" ($t17.code -eq 0) "→ $($t17.message)"

# 20. q_wx_18 以生续命 (talk 收尾, 跨图 turnIn 叶青萝)
$a18 = Invoke-Api POST "/api/quest/accept" @{ characterId = $charId; questId = "q_wx_18" } -Token $token
Assert-Step "接取 q_wx_18(以生续命)" ($a18.code -eq 0) "→ $($a18.message)"
$t18 = Invoke-Api POST "/api/quest/turn-in" @{ characterId = $charId; questId = "q_wx_18" } -Token $token
Assert-Step "提交 q_wx_18(第三章收尾)" ($t18.code -eq 0) "exp+$($t18.data.exp) gold+$($t18.data.gold) → $($t18.message)"
$hasNimingPoint3 = $t18.data.items | Where-Object { $_.itemId -eq "mat_niming_point" }
Assert-Step "第三章收尾奖励含逆命点x3" ($null -ne $hasNimingPoint3 -and $hasNimingPoint3.quantity -eq 3)

# ── 第四章：水之试炼 (q_wx_19~23) ──

# 21. q_wx_19 沧溟来客 (talk, minLevel 11, 跨图 turnIn 沧一苇)
$env:PYTHONIOENCODING = "utf-8"
python -c "
import sqlite3
con = sqlite3.connect(r'$DbPath')
con.execute('UPDATE Characters SET Level=11 WHERE Id=? AND Level<11', ($charId,))
con.commit()
con.close()
"
$a19 = Invoke-Api POST "/api/quest/accept" @{ characterId = $charId; questId = "q_wx_19" } -Token $token
Assert-Step "接取 q_wx_19(沧溟来客)" ($a19.code -eq 0) "→ $($a19.message)"
$t19 = Invoke-Api POST "/api/quest/turn-in" @{ characterId = $charId; questId = "q_wx_19" } -Token $token
Assert-Step "提交 q_wx_19(交沧一苇)" ($t19.code -eq 0) "exp+$($t19.data.exp) → $($t19.message)"

# 22. q_wx_20 浊流之源 (kill x5 溪石蟹, minLevel 12)
$env:PYTHONIOENCODING = "utf-8"
python -c "
import sqlite3
con = sqlite3.connect(r'$DbPath')
con.execute('UPDATE Characters SET Level=12 WHERE Id=? AND Level<12', ($charId,))
con.commit()
con.close()
"
$a20 = Invoke-Api POST "/api/quest/accept" @{ characterId = $charId; questId = "q_wx_20" } -Token $token
Assert-Step "接取 q_wx_20(浊流之源)" ($a20.code -eq 0) "→ $($a20.message)"
Set-QuestReady -CharId $charId -QuestId "q_wx_20" -Progress 5
$t20 = Invoke-Api POST "/api/quest/turn-in" @{ characterId = $charId; questId = "q_wx_20" } -Token $token
Assert-Step "提交 q_wx_20" ($t20.code -eq 0) "exp+$($t20.data.exp) → $($t20.message)"

# 23. q_wx_21 凝灵为引 (collect x2 小凝灵露)
$a21 = Invoke-Api POST "/api/quest/accept" @{ characterId = $charId; questId = "q_wx_21" } -Token $token
Assert-Step "接取 q_wx_21(凝灵为引)" ($a21.code -eq 0) "→ $($a21.message)"
Add-InventoryItem -CharId $charId -ItemId "potion_mp_small" -Qty 2
$t21 = Invoke-Api POST "/api/quest/turn-in" @{ characterId = $charId; questId = "q_wx_21" } -Token $token
Assert-Step "提交 q_wx_21" ($t21.code -eq 0) "→ $($t21.message)"

# 24. q_wx_22 深涧寻珠 (collect x1 水之灵珠, minLevel 13)
$env:PYTHONIOENCODING = "utf-8"
python -c "
import sqlite3
con = sqlite3.connect(r'$DbPath')
con.execute('UPDATE Characters SET Level=13 WHERE Id=? AND Level<13', ($charId,))
con.commit()
con.close()
"
$a22 = Invoke-Api POST "/api/quest/accept" @{ characterId = $charId; questId = "q_wx_22" } -Token $token
Assert-Step "接取 q_wx_22(深涧寻珠)" ($a22.code -eq 0) "→ $($a22.message)"
Add-InventoryItem -CharId $charId -ItemId "mat_waterpearl" -Qty 1
$t22 = Invoke-Api POST "/api/quest/turn-in" @{ characterId = $charId; questId = "q_wx_22" } -Token $token
Assert-Step "提交 q_wx_22" ($t22.code -eq 0) "→ $($t22.message)"

# 25. q_wx_23 以柔化命 (talk 收尾)
$a23 = Invoke-Api POST "/api/quest/accept" @{ characterId = $charId; questId = "q_wx_23" } -Token $token
Assert-Step "接取 q_wx_23(以柔化命)" ($a23.code -eq 0) "→ $($a23.message)"
$t23 = Invoke-Api POST "/api/quest/turn-in" @{ characterId = $charId; questId = "q_wx_23" } -Token $token
Assert-Step "提交 q_wx_23(第四章收尾)" ($t23.code -eq 0) "exp+$($t23.data.exp) gold+$($t23.data.gold) → $($t23.message)"
$hasNimingPoint4 = $t23.data.items | Where-Object { $_.itemId -eq "mat_niming_point" }
Assert-Step "第四章收尾奖励含逆命点x3" ($null -ne $hasNimingPoint4 -and $hasNimingPoint4.quantity -eq 3)

# ── 第五章：火之试炼 (q_wx_24~28) ──

# 26. q_wx_24 烈日相邀 (talk, minLevel 14, 跨图 turnIn 关横)
$env:PYTHONIOENCODING = "utf-8"
python -c "
import sqlite3
con = sqlite3.connect(r'$DbPath')
con.execute('UPDATE Characters SET Level=14 WHERE Id=? AND Level<14', ($charId,))
con.commit()
con.close()
"
$a24 = Invoke-Api POST "/api/quest/accept" @{ characterId = $charId; questId = "q_wx_24" } -Token $token
Assert-Step "接取 q_wx_24(烈日相邀)" ($a24.code -eq 0) "→ $($a24.message)"
$t24 = Invoke-Api POST "/api/quest/turn-in" @{ characterId = $charId; questId = "q_wx_24" } -Token $token
Assert-Step "提交 q_wx_24(交关横)" ($t24.code -eq 0) "exp+$($t24.data.exp) → $($t24.message)"

# 27. q_wx_25 烈日一关·搏火 (kill x5 赤羽火雉)
$a25 = Invoke-Api POST "/api/quest/accept" @{ characterId = $charId; questId = "q_wx_25" } -Token $token
Assert-Step "接取 q_wx_25(烈日一关·搏火)" ($a25.code -eq 0) "→ $($a25.message)"
Set-QuestReady -CharId $charId -QuestId "q_wx_25" -Progress 5
$t25 = Invoke-Api POST "/api/quest/turn-in" @{ characterId = $charId; questId = "q_wx_25" } -Token $token
Assert-Step "提交 q_wx_25" ($t25.code -eq 0) "exp+$($t25.data.exp) → $($t25.message)"

# 28. q_wx_26 烈日一关·辨火 (collect x3 流光羽, minLevel 15)
$env:PYTHONIOENCODING = "utf-8"
python -c "
import sqlite3
con = sqlite3.connect(r'$DbPath')
con.execute('UPDATE Characters SET Level=15 WHERE Id=? AND Level<15', ($charId,))
con.commit()
con.close()
"
$a26 = Invoke-Api POST "/api/quest/accept" @{ characterId = $charId; questId = "q_wx_26" } -Token $token
Assert-Step "接取 q_wx_26(烈日一关·辨火)" ($a26.code -eq 0) "→ $($a26.message)"
Add-InventoryItem -CharId $charId -ItemId "mat_feather" -Qty 3
$t26 = Invoke-Api POST "/api/quest/turn-in" @{ characterId = $charId; questId = "q_wx_26" } -Token $token
Assert-Step "提交 q_wx_26" ($t26.code -eq 0) "→ $($t26.message)"

# 29. q_wx_27 拜入深焚渊 (talk, 跨图 turnIn 炉不熄)
$a27 = Invoke-Api POST "/api/quest/accept" @{ characterId = $charId; questId = "q_wx_27" } -Token $token
Assert-Step "接取 q_wx_27(拜入深焚渊)" ($a27.code -eq 0) "→ $($a27.message)"
$t27 = Invoke-Api POST "/api/quest/turn-in" @{ characterId = $charId; questId = "q_wx_27" } -Token $token
Assert-Step "提交 q_wx_27(交炉不熄)" ($t27.code -eq 0) "→ $($t27.message)"

# 30. q_wx_28 以焚炼命 (talk 收尾, minLevel 16)
$env:PYTHONIOENCODING = "utf-8"
python -c "
import sqlite3
con = sqlite3.connect(r'$DbPath')
con.execute('UPDATE Characters SET Level=16 WHERE Id=? AND Level<16', ($charId,))
con.commit()
con.close()
"
$a28 = Invoke-Api POST "/api/quest/accept" @{ characterId = $charId; questId = "q_wx_28" } -Token $token
Assert-Step "接取 q_wx_28(以焚炼命)" ($a28.code -eq 0) "→ $($a28.message)"
$t28 = Invoke-Api POST "/api/quest/turn-in" @{ characterId = $charId; questId = "q_wx_28" } -Token $token
Assert-Step "提交 q_wx_28(第五章收尾)" ($t28.code -eq 0) "exp+$($t28.data.exp) gold+$($t28.data.gold) → $($t28.message)"
$hasNimingPoint5 = $t28.data.items | Where-Object { $_.itemId -eq "mat_niming_point" }
Assert-Step "第五章收尾奖励含逆命点x3" ($null -ne $hasNimingPoint5 -and $hasNimingPoint5.quantity -eq 3)

# ── 第六章：土之试炼 (q_wx_29~33, 五行门支线终章) ──

# 31. q_wx_29 尘埃落定 (talk, minLevel 17, 跨图 turnIn 磐千仞)
$env:PYTHONIOENCODING = "utf-8"
python -c "
import sqlite3
con = sqlite3.connect(r'$DbPath')
con.execute('UPDATE Characters SET Level=17 WHERE Id=? AND Level<17', ($charId,))
con.commit()
con.close()
"
$a29 = Invoke-Api POST "/api/quest/accept" @{ characterId = $charId; questId = "q_wx_29" } -Token $token
Assert-Step "接取 q_wx_29(尘埃落定)" ($a29.code -eq 0) "→ $($a29.message)"
$t29 = Invoke-Api POST "/api/quest/turn-in" @{ characterId = $charId; questId = "q_wx_29" } -Token $token
Assert-Step "提交 q_wx_29(交磐千仞)" ($t29.code -eq 0) "exp+$($t29.data.exp) → $($t29.message)"

# 32. q_wx_30 磐城之考·搏坚 (kill x5 岩铠蜥)
$a30 = Invoke-Api POST "/api/quest/accept" @{ characterId = $charId; questId = "q_wx_30" } -Token $token
Assert-Step "接取 q_wx_30(磐城之考·搏坚)" ($a30.code -eq 0) "→ $($a30.message)"
Set-QuestReady -CharId $charId -QuestId "q_wx_30" -Progress 5
$t30 = Invoke-Api POST "/api/quest/turn-in" @{ characterId = $charId; questId = "q_wx_30" } -Token $token
Assert-Step "提交 q_wx_30" ($t30.code -eq 0) "exp+$($t30.data.exp) → $($t30.message)"

# 33. q_wx_31 磐城之考·固本 (collect x3 中回元露, minLevel 18)
$env:PYTHONIOENCODING = "utf-8"
python -c "
import sqlite3
con = sqlite3.connect(r'$DbPath')
con.execute('UPDATE Characters SET Level=18 WHERE Id=? AND Level<18', ($charId,))
con.commit()
con.close()
"
$a31 = Invoke-Api POST "/api/quest/accept" @{ characterId = $charId; questId = "q_wx_31" } -Token $token
Assert-Step "接取 q_wx_31(磐城之考·固本)" ($a31.code -eq 0) "→ $($a31.message)"
Add-InventoryItem -CharId $charId -ItemId "potion_hp_medium" -Qty 3
$t31 = Invoke-Api POST "/api/quest/turn-in" @{ characterId = $charId; questId = "q_wx_31" } -Token $token
Assert-Step "提交 q_wx_31" ($t31.code -eq 0) "→ $($t31.message)"

# 34. q_wx_32 磐千仞的心事 (talk)
$a32 = Invoke-Api POST "/api/quest/accept" @{ characterId = $charId; questId = "q_wx_32" } -Token $token
Assert-Step "接取 q_wx_32(磐千仞的心事)" ($a32.code -eq 0) "→ $($a32.message)"
$t32 = Invoke-Api POST "/api/quest/turn-in" @{ characterId = $charId; questId = "q_wx_32" } -Token $token
Assert-Step "提交 q_wx_32" ($t32.code -eq 0) "→ $($t32.message)"

# 35. q_wx_33 以坚抗命 (talk 终章收尾, minLevel 19)
$env:PYTHONIOENCODING = "utf-8"
python -c "
import sqlite3
con = sqlite3.connect(r'$DbPath')
con.execute('UPDATE Characters SET Level=19 WHERE Id=? AND Level<19', ($charId,))
con.commit()
con.close()
"
$a33 = Invoke-Api POST "/api/quest/accept" @{ characterId = $charId; questId = "q_wx_33" } -Token $token
Assert-Step "接取 q_wx_33(以坚抗命)" ($a33.code -eq 0) "→ $($a33.message)"
$t33 = Invoke-Api POST "/api/quest/turn-in" @{ characterId = $charId; questId = "q_wx_33" } -Token $token
Assert-Step "提交 q_wx_33(五行门终章收尾)" ($t33.code -eq 0) "exp+$($t33.data.exp) gold+$($t33.data.gold) → $($t33.message)"
$hasNimingPoint6 = $t33.data.items | Where-Object { $_.itemId -eq "mat_niming_point" }
Assert-Step "终章收尾奖励含逆命点x5" ($null -ne $hasNimingPoint6 -and $hasNimingPoint6.quantity -eq 5)

Write-Host ""
Write-Host "========== 五行门支线测试结果: $passed 通过 / $failed 失败 ==========" -ForegroundColor $(if ($failed -eq 0) { "Green" } else { "Red" })
if ($failed -gt 0) { exit 1 }
