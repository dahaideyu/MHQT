# 《星羽幻穹》后端全流程冒烟测试
# 用法: 先启动后端 (dotnet run --project Aetherwing.Api)，再执行 .\smoke-test.ps1 [-BaseUrl http://localhost:5000]
param(
    [string]$BaseUrl = "http://localhost:5000"
)

$ErrorActionPreference = "Stop"
$passed = 0
$failed = 0

function Invoke-Api {
    param([string]$Method, [string]$Path, $Body = $null, [string]$Token = $null)
    $headers = @{}
    if ($Token) { $headers["Authorization"] = "Bearer $Token" }
    $params = @{
        Method  = $Method
        Uri     = "$BaseUrl$Path"
        Headers = $headers
        ContentType = "application/json"
    }
    if ($null -ne $Body) { $params.Body = ($Body | ConvertTo-Json -Depth 5) }
    return Invoke-RestMethod @params
}

function Assert-Step {
    param([string]$Name, [bool]$Condition, [string]$Detail = "")
    if ($Condition) {
        Write-Host "[PASS] $Name $Detail" -ForegroundColor Green
        $script:passed++
    } else {
        Write-Host "[FAIL] $Name $Detail" -ForegroundColor Red
        $script:failed++
    }
}

$suffix = Get-Random -Maximum 99999
$username = "smoke$suffix"

# 1. 注册 + 登录
$reg = Invoke-Api POST "/api/account/register" @{ username = $username; password = "test123456" }
Assert-Step "注册" ($reg.code -eq 0)
$token = $reg.data.token

$login = Invoke-Api POST "/api/account/login" @{ username = $username; password = "test123456" }
Assert-Step "登录" ($login.code -eq 0)

# 2. 建角 + 选角
$create = Invoke-Api POST "/api/character/create" @{ name = "测试者$suffix"; classId = "char_metal_m" } -Token $token
Assert-Step "创建角色" ($create.code -eq 0) "→ $($create.data.name)"
$charId = $create.data.id

$select = Invoke-Api POST "/api/character/select" @{ characterId = $charId } -Token $token
Assert-Step "选角进入游戏" ($select.code -eq 0) "Lv.$($select.data.level) HP=$($select.data.stats.hp)"
Assert-Step "1级自动学会技能" ($select.data.skillIds.Count -ge 1) "技能: $($select.data.skillIds -join ',')"

# 3. 任务链: 接取→对话任务直接提交
$avail = Invoke-Api GET "/api/quest/available?characterId=$charId" -Token $token
Assert-Step "可接任务包含新手任务" ($avail.data -contains "q_starter_01")

$accept = Invoke-Api POST "/api/quest/accept" @{ characterId = $charId; questId = "q_starter_01" } -Token $token
Assert-Step "接取任务" ($accept.code -eq 0) "状态=$($accept.data.status)"

$turnin = Invoke-Api POST "/api/quest/turn-in" @{ characterId = $charId; questId = "q_starter_01" } -Token $token
Assert-Step "提交对话任务" ($turnin.code -eq 0) "经验+$($turnin.data.exp)"

# 4. 第二个任务发宠物
$null = Invoke-Api POST "/api/quest/accept" @{ characterId = $charId; questId = "q_starter_02" } -Token $token
$turnin2 = Invoke-Api POST "/api/quest/turn-in" @{ characterId = $charId; questId = "q_starter_02" } -Token $token
Assert-Step "完成缔约任务获得飞宠" ($turnin2.data.grantedPetDefIds.Count -eq 1)

$pets = Invoke-Api GET "/api/pet/list?characterId=$charId" -Token $token
Assert-Step "宠物列表" ($pets.data.Count -eq 1) "→ $($pets.data[0].nickname) 资质攻$($pets.data[0].aptitudeAttack)"
Assert-Step "首只宠物自动出战" ($pets.data[0].isActive)

# 5. 战斗
$null = Invoke-Api POST "/api/quest/accept" @{ characterId = $charId; questId = "q_starter_03" } -Token $token
$battle = Invoke-Api POST "/api/battle/start" @{ characterId = $charId; enemyGroupId = "grp_starter_slime" } -Token $token
Assert-Step "发起战斗" ($battle.code -eq 0) "结果=$(if($battle.data.result -eq 1){'胜利'}else{'失败'}) "
Assert-Step "返回战报" ($battle.data.reportJson.Length -gt 100)
if ($battle.data.result -eq 1) {
    Assert-Step "战斗奖励" ($battle.data.reward.exp -gt 0) "经验+$($battle.data.reward.exp) 金币+$($battle.data.reward.gold)"
    Assert-Step "击杀任务进度更新" ($battle.data.questUpdates.Count -ge 1)
}

# 5b. 交互式战斗（逐回合指令会话）
$bs = Invoke-Api POST "/api/battle/start-session" @{ characterId = $charId; enemyGroupId = "grp_starter_slime" } -Token $token
Assert-Step "交互战斗建会话" ($bs.code -eq 0 -and $bs.data.battleId.Length -gt 0)
$pend = $bs.data.segment.pending
# 本体(c_*)与出战宠(p_*)都可操控，谁先被问取决于速度排序，故两者都算合法
Assert-Step "首段暂停等待玩家指令" ((-not $bs.data.segment.over) -and ($pend.actorUnitId -like "c_*" -or $pend.actorUnitId -like "p_*") -and $pend.skills.Count -ge 1) `
    "行动者=$($pend.actorUnitId) 可选技能$($pend.skills.Count)个"

$bad = Invoke-Api POST "/api/battle/act" @{ characterId = $charId; battleId = $bs.data.battleId; skillId = "no_such_skill" } -Token $token
Assert-Step "非法技能被拒(2952)" ($bad.code -eq 2952) "→ $($bad.message)"

$units0 = $bs.data.initialUnitsJson | ConvertFrom-Json
$enemy0 = ($units0 | Where-Object { $_.team -eq 1 })[0]
$act1 = Invoke-Api POST "/api/battle/act" @{ characterId = $charId; battleId = $bs.data.battleId; targetId = $enemy0.unitId } -Token $token
Assert-Step "普攻指定目标推进一段" ($act1.code -eq 0 -and $act1.data.actionsJson.Length -gt 10)

# 战斗道具：指令栏按背包下发可用道具（q_starter_02 奖励过 3 个小回元露）
$pendItems = $act1.data.pending.items
Assert-Step "指令栏下发可用道具" ([bool]($pendItems | Where-Object { $_.itemId -eq "potion_hp_small" })) `
    "可用道具=$(($pendItems | ForEach-Object { $_.itemId }) -join ',')"
Assert-Step "指令栏允许逃跑" ($act1.data.pending.canFlee -eq $true)

$badItem = Invoke-Api POST "/api/battle/act" @{ characterId = $charId; battleId = $bs.data.battleId; itemId = "scroll_recall" } -Token $token
Assert-Step "非战斗道具被拒(2952)" ($badItem.code -eq 2952) "→ $($badItem.message)"

$noneItem = Invoke-Api POST "/api/battle/act" @{ characterId = $charId; battleId = $bs.data.battleId; itemId = "potion_hp_large" } -Token $token
Assert-Step "未持有道具被拒(2952)" ($noneItem.code -eq 2952) "→ $($noneItem.message)"

$before = ((Invoke-Api GET "/api/inventory?characterId=$charId" -Token $token).data `
    | Where-Object { $_.itemDefId -eq "potion_hp_small" } | Measure-Object -Property quantity -Sum).Sum
$useAct = Invoke-Api POST "/api/battle/act" @{ characterId = $charId; battleId = $bs.data.battleId; itemId = "potion_hp_small" } -Token $token
Assert-Step "战斗中使用道具" ($useAct.code -eq 0 -and $useAct.data.actionsJson -match '"type":15') "战报含 ItemUse(15) 事件"
$after = ((Invoke-Api GET "/api/inventory?characterId=$charId" -Token $token).data `
    | Where-Object { $_.itemDefId -eq "potion_hp_small" } | Measure-Object -Property quantity -Sum).Sum
Assert-Step "使用后背包扣除1个" ($after -eq $before - 1) "$before → $after"

# 道具可隔位指定己方目标：故意选"不是当前行动者"的那个队友，确保真的覆盖隔位补人
$badTgt = Invoke-Api POST "/api/battle/act" @{ characterId = $charId; battleId = $bs.data.battleId; itemId = "potion_hp_small"; targetId = $enemy0.unitId } -Token $token
Assert-Step "道具指向敌方被拒(2952)" ($badTgt.code -eq 2952) "→ $($badTgt.message)"

$actorNow = $useAct.data.pending.actorUnitId
$otherAlly = ($units0 | Where-Object { $_.team -eq 0 -and $_.unitId -ne $actorNow })[0].unitId
$useSelf = Invoke-Api POST "/api/battle/act" @{ characterId = $charId; battleId = $bs.data.battleId; itemId = "potion_hp_small"; targetId = $otherAlly } -Token $token
$healTargets = @()
if ($useSelf.code -eq 0) {
    foreach ($a in ($useSelf.data.actionsJson | ConvertFrom-Json)) {
        $healTargets += ($a.events | Where-Object { $_.type -eq 1 } | ForEach-Object { $_.targetId })
    }
}
Assert-Step "道具隔位作用于手选的己方目标" ($useSelf.code -eq 0 -and ($healTargets -contains $otherAlly)) `
    "行动者=$actorNow 受益者=$otherAlly"

$seg = $useSelf.data
$actN = 1
$actorsSeen = @{}
$petSkillNames = $null
if ($seg.pending) { $actorsSeen[$seg.pending.actorUnitId] = $true }
while ((-not $seg.over) -and $actN -lt 80) {
    $actN++
    $a = Invoke-Api POST "/api/battle/act" @{ characterId = $charId; battleId = $bs.data.battleId; auto = $true } -Token $token
    if ($a.code -ne 0) { break }
    $seg = $a.data
    if ($seg.pending) {
        $actorsSeen[$seg.pending.actorUnitId] = $true
        if ($seg.pending.actorUnitId -like "p_*" -and -not $petSkillNames) {
            $petSkillNames = ($seg.pending.skills | ForEach-Object { $_.skillId }) -join ','
        }
    }
}
Assert-Step "交互战斗打至结束" ($seg.over) "共$actN 次指令 结果=$(if($seg.result -eq 1){'胜利'}else{'失败'})"

# 出战宠也归玩家指挥：整场里本体与宠物都应各自被问过指令，且宠物拿到的是宠物自己的技能表(pskill_*)
$sawChar = ($actorsSeen.Keys | Where-Object { $_ -like "c_*" }).Count -ge 1
$sawPet = ($actorsSeen.Keys | Where-Object { $_ -like "p_*" }).Count -ge 1
Assert-Step "本体与出战宠都被问过指令" ($sawChar -and $sawPet) "行动者=$($actorsSeen.Keys -join '/')"
Assert-Step "宠物指令栏给的是宠物技能" ($petSkillNames -and $petSkillNames -like "*pskill_*") "宠物可选技能=$petSkillNames"
if ($seg.result -eq 1) {
    Assert-Step "交互战斗结算奖励" ($seg.reward.exp -gt 0) "经验+$($seg.reward.exp) 金币+$($seg.reward.gold)"
}
$gone = Invoke-Api POST "/api/battle/act" @{ characterId = $charId; battleId = $bs.data.battleId; auto = $true } -Token $token
Assert-Step "结束后会话销毁(2951)" ($gone.code -eq 2951) "→ $($gone.message)"

# 5c. 逃跑：另起一场连点逃跑（我方均速远高于翼滑螟的8，成功率钉在上限90%，8次内必脱离）
$fs = Invoke-Api POST "/api/battle/start-session" @{ characterId = $charId; enemyGroupId = "grp_starter_slime" } -Token $token
Assert-Step "逃跑用例建会话" ($fs.code -eq 0 -and -not $fs.data.segment.over)
$fseg = $fs.data.segment
$fN = 0
while ((-not $fseg.over) -and $fN -lt 8) {
    $fN++
    $fa = Invoke-Api POST "/api/battle/act" @{ characterId = $charId; battleId = $fs.data.battleId; flee = $true } -Token $token
    if ($fa.code -ne 0) { break }
    $fseg = $fa.data
}
Assert-Step "逃跑脱离战斗" ($fseg.over -eq $true -and $fseg.fled -eq $true) "共$fN 次尝试"
Assert-Step "逃跑不算胜利且无奖励" ($fseg.result -eq 0 -and $null -eq $fseg.reward)

# 6. 背包 + 道具
$inv = Invoke-Api GET "/api/inventory?characterId=$charId" -Token $token
Assert-Step "背包查询" ($inv.code -eq 0) "共$($inv.data.Count)格"

# 7. 技能列表（技能线深化后每角色 7 技：共通3 + 专属3 + 觉醒1）
$skills = Invoke-Api GET "/api/skill/mine?characterId=$charId" -Token $token
Assert-Step "技能查询(7技能线)" ($skills.data.Count -eq 7)
$awaken = $skills.data | Where-Object { $_.skillId -like "*duantian*" }
Assert-Step "觉醒技存在且低级不可学" ($null -ne $awaken -and $awaken.learned -eq $false -and $awaken.canLearn -eq $false)

# 8. 变身状态
$morph = Invoke-Api GET "/api/morph/list?characterId=$charId" -Token $token
Assert-Step "变身状态查询" ($morph.code -eq 0)

# 9. 地图移动
$move = Invoke-Api POST "/api/map/move" @{ characterId = $charId; mapId = "map_starter"; x = 5; y = 0; z = 3 } -Token $token
Assert-Step "位置上报" ($move.code -eq 0)

# 10. 星穹秘境: 信息→挑战→解锁→扫荡规则→越级拦截
$dinfo = Invoke-Api GET "/api/dungeon/info?characterId=$charId" -Token $token
Assert-Step "秘境信息" ($dinfo.code -eq 0 -and $dinfo.data.chapters.Count -ge 2) "章节数=$($dinfo.data.chapters.Count)"
$stage1 = $dinfo.data.chapters[0].stages[0]
Assert-Step "第一关可挑战" ($stage1.state -eq 1) "→ $($stage1.name)"
Assert-Step "第二关锁定" ($dinfo.data.chapters[0].stages[1].state -eq 0)

$dch = Invoke-Api POST "/api/dungeon/challenge" @{ characterId = $charId; stageId = $stage1.stageId } -Token $token
Assert-Step "秘境挑战" ($dch.code -eq 0) "结果=$(if($dch.data.battle.result -eq 1){'胜利'}else{'失败'}) 星级=$($dch.data.stars)"
if ($dch.data.battle.result -eq 1) {
    Assert-Step "秘境首通标记" ($dch.data.firstClear -eq $true)
    Assert-Step "秘境奖励发放" ($dch.data.battle.reward.exp -gt 0) "经验+$($dch.data.battle.reward.exp) 金币+$($dch.data.battle.reward.gold)"
    Assert-Step "次数计数" ($dch.data.todayUsed -eq 1) "$($dch.data.todayUsed)/$($dch.data.dailyLimit)"

    $dinfo2 = Invoke-Api GET "/api/dungeon/info?characterId=$charId" -Token $token
    Assert-Step "通关后解锁第二关" ($dinfo2.data.chapters[0].stages[1].state -eq 1)
    Assert-Step "第一关标记已通关" ($dinfo2.data.chapters[0].stages[0].state -eq 2) "星级=$($dinfo2.data.chapters[0].stages[0].stars)"

    $sweep = Invoke-Api POST "/api/dungeon/sweep" @{ characterId = $charId; stageId = $stage1.stageId } -Token $token
    if ($dch.data.stars -eq 3) {
        Assert-Step "三星扫荡" ($sweep.code -eq 0) "经验+$($sweep.data.reward.exp) 次数$($sweep.data.todayUsed)/$($sweep.data.dailyLimit)"
    } else {
        Assert-Step "未三星禁止扫荡" ($sweep.code -ne 0) "→ $($sweep.message)"
    }
}

$locked = Invoke-Api POST "/api/dungeon/challenge" @{ characterId = $charId; stageId = "dgn_2_1" } -Token $token
Assert-Step "低等级/未解锁章节拦截" ($locked.code -ne 0) "→ $($locked.message)"

# 11. 时装: 列表→未拥有拦截→礼盒解锁(秘境首通奖励)→穿戴属性提升→卸下还原
$flist = Invoke-Api GET "/api/fashion/list?characterId=$charId" -Token $token
Assert-Step "时装列表" ($flist.code -eq 0 -and $flist.data.fashions.Count -ge 3) "共$($flist.data.fashions.Count)件"

$fequipDeny = Invoke-Api POST "/api/fashion/equip" @{ characterId = $charId; fashionId = "fashion_starweave" } -Token $token
Assert-Step "未拥有禁止穿戴" ($fequipDeny.code -eq 2802) "→ $($fequipDeny.message)"

$inv2 = Invoke-Api GET "/api/inventory?characterId=$charId" -Token $token
$chest = $inv2.data | Where-Object { $_.itemDefId -eq "fashion_chest_starweave" } | Select-Object -First 1
Assert-Step "秘境首通获得时装礼盒" ($null -ne $chest)
if ($chest) {
    $before = (Invoke-Api POST "/api/character/select" @{ characterId = $charId } -Token $token).data.stats

    $useChest = Invoke-Api POST "/api/inventory/use" @{ characterId = $charId; inventoryItemId = $chest.id } -Token $token
    Assert-Step "礼盒解锁时装" ($useChest.code -eq 0 -and $useChest.data.effect -eq "fashion") "→ $($useChest.data.fashionId)"

    $fequip = Invoke-Api POST "/api/fashion/equip" @{ characterId = $charId; fashionId = "fashion_starweave" } -Token $token
    Assert-Step "穿戴时装" ($fequip.code -eq 0 -and $fequip.data.equippedFashionId -eq "fashion_starweave")
    Assert-Step "时装外观覆盖" ($fequip.data.appearanceId -eq "app_fashion_starweave")
    Assert-Step "穿戴后生命/防御提升" ($fequip.data.stats.maxHp -gt $before.maxHp -and $fequip.data.stats.defense -gt $before.defense) `
        "HP $($before.maxHp)→$($fequip.data.stats.maxHp) 防 $($before.defense)→$($fequip.data.stats.defense)"

    $funequip = Invoke-Api POST "/api/fashion/unequip" @{ characterId = $charId } -Token $token
    Assert-Step "卸下时装属性还原" ($funequip.code -eq 0 -and $funequip.data.stats.maxHp -eq $before.maxHp -and $funequip.data.stats.defense -eq $before.defense)

    $flist2 = Invoke-Api GET "/api/fashion/list?characterId=$charId" -Token $token
    $owned = $flist2.data.fashions | Where-Object { $_.fashionId -eq "fashion_starweave" }
    Assert-Step "时装列表状态正确" ($owned.owned -eq $true -and $owned.equipped -eq $false)
}

# 12. 暗雷遇敌: 安全区不触发→野外循环步进至触发→战报含五行/三型→捕捉接口校验
$safeStep = Invoke-Api POST "/api/encounter/step" @{ characterId = $charId; x = 6; z = 4 } -Token $token
Assert-Step "安全区(初羽村)不触发暗雷" ($safeStep.code -eq 0 -and $safeStep.data.triggered -eq $false)

$null = Invoke-Api POST "/api/map/move" @{ characterId = $charId; mapId = "map_chengnan"; x = 0; y = 0; z = 0 } -Token $token
$enc = $null
$tries = 0
while ($tries -lt 15) {
    $tries++
    Start-Sleep -Milliseconds 1100  # 服务端 minCheckIntervalSec=1 节流
    $step = Invoke-Api POST "/api/encounter/step" @{ characterId = $charId; x = ($tries * 8); z = 0 } -Token $token
    if ($step.data.triggered) { $enc = $step.data; break }
}
Assert-Step "野外(城南郊外)暗雷触发" ($null -ne $enc) "第$tries 次步进 kind=$($enc.kind)"
if ($enc -and $enc.session) {
    $encUnits = $enc.session.initialUnitsJson | ConvertFrom-Json
    $mobs = $encUnits | Where-Object { $_.team -eq 1 }
    Assert-Step "暗雷战报含五行/三型/等级" ($mobs.Count -ge 1 -and $mobs[0].element -and $mobs[0].rank -and $mobs[0].level -ge 1) `
        "敌方$($mobs.Count)只: $(($mobs | ForEach-Object { "$($_.name)[$($_.element)/$($_.rank)/Lv$($_.level)]" }) -join ' ')"
    Assert-Step "暗雷等级在地图等级带内" (($mobs | Where-Object { $_.level -ge 1 -and $_.level -le 5 }).Count -eq $mobs.Count)

    # 交互式打完（AI 代打）
    $eseg = $enc.session.segment
    $eN = 0
    while ((-not $eseg.over) -and $eN -lt 80) {
        $eN++
        $ea = Invoke-Api POST "/api/battle/act" @{ characterId = $charId; battleId = $enc.session.battleId; auto = $true } -Token $token
        if ($ea.code -ne 0) { break }
        $eseg = $ea.data
    }
    Assert-Step "暗雷交互战斗打至结束" ($eseg.over) "共$eN 次指令 结果=$(if($eseg.result -eq 1){'胜利'}else{'失败'})"
    if ($eseg.result -eq 1) {
        Assert-Step "暗雷奖励按实际单位结算" ($eseg.reward.exp -gt 0) "经验+$($eseg.reward.exp) 金币+$($eseg.reward.gold)"
    }
    if ($eseg.captureOffer) {
        $cap = Invoke-Api POST "/api/battle/capture" @{ characterId = $charId; captureId = $eseg.captureOffer.captureId; accept = $true } -Token $token
        Assert-Step "宝宝捕捉入宠物栏" ($cap.code -eq 0 -and $cap.data.petDefId -eq $eseg.captureOffer.petDefId)
    }
}

$capBad = Invoke-Api POST "/api/battle/capture" @{ characterId = $charId; captureId = 999999; accept = $true } -Token $token
Assert-Step "无效捕捉资格被拦截" ($capBad.code -eq 2901) "→ $($capBad.message)"

$cooldown = Invoke-Api POST "/api/encounter/step" @{ characterId = $charId; x = 200; z = 0 } -Token $token
Assert-Step "战后免战窗口内不触发" ($cooldown.code -eq 0 -and $cooldown.data.triggered -eq $false)

# 13. 阶段2: 跨图传送链（承天城→青梧城→门派春疆→玄水城→回承天）+ 等级拦截 + 奇遇任务不进可接列表
$hop1 = Invoke-Api POST "/api/map/move" @{ characterId = $charId; mapId = "map_maincity"; x = 0; y = 0; z = 0 } -Token $token
$hop2 = Invoke-Api POST "/api/map/move" @{ characterId = $charId; mapId = "map_qingwu"; x = 0; y = 0; z = 0 } -Token $token
$hop3 = Invoke-Api POST "/api/map/move" @{ characterId = $charId; mapId = "map_sect_wood"; x = 0; y = 0; z = 0 } -Token $token
$hop4 = Invoke-Api POST "/api/map/move" @{ characterId = $charId; mapId = "map_xuanshui"; x = 0; y = 0; z = 0 } -Token $token
$hop5 = Invoke-Api POST "/api/map/move" @{ characterId = $charId; mapId = "map_maincity"; x = 0; y = 0; z = 0 } -Token $token
Assert-Step "跨图传送链 承天→青梧→春疆→玄水→承天" (($hop1.code + $hop2.code + $hop3.code + $hop4.code + $hop5.code) -eq 0)

$blocked = Invoke-Api POST "/api/map/move" @{ characterId = $charId; mapId = "map_xingzhui"; x = 0; y = 0; z = 0 } -Token $token
Assert-Step "高等级野外图拦截(星坠之渊需95级)" ($blocked.code -eq 2203) "→ $($blocked.message)"

$avail2 = Invoke-Api GET "/api/quest/available?characterId=$charId" -Token $token
$advLeak = @($avail2.data | Where-Object { $_ -like "q_adv_*" })
Assert-Step "奇遇任务不进 NPC 可接列表" ($advLeak.Count -eq 0)

Write-Host ""
Write-Host "========== 冒烟测试结果: $passed 通过 / $failed 失败 ==========" `
    -ForegroundColor $(if ($failed -eq 0) { "Green" } else { "Red" })
exit $(if ($failed -eq 0) { 0 } else { 1 })
