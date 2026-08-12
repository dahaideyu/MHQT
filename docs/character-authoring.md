# 角色生成规范（character-authoring）

> 以后新增可选角色照此模板执行，**只填内容不动公式**，数值天然平衡。
> 机器兜底：ConfigDatabase.Validate 强制"每门派恰好一男一女"、sectId/gender 合法。
> 定稿日期：2026-07-10（阶段1）。

## 1. 数值预算恒定（六维总点）

基础属性与成长率**总预算恒定**，沿用五套已平衡的原型模板，按定位取用（不要自创数值曲线）：

| 原型 | baseHp/Mp/Atk/Def/Spd | crit | 每级成长 hp/mp/atk/def/spd | 适用定位 |
|---|---|---|---|---|
| 重装 | 240/60/30/22/12 | 0.08/1.5 | 24/5/3.2/2.4/1.0 | 物理输出、坦克 |
| 迅捷 | 180/80/32/14/20 | 0.15/1.8 | 18/7/3.4/1.5/1.8 | 连击速攻、爆击流 |
| 法术 | 160/140/34/12/14 | 0.06/1.6 | 16/12/3.6/1.4/1.2 | 法伤、控制 |
| 圣职 | 190/120/22/16/13 | 0.05/1.5 | 19/10/2.2/1.8/1.1 | 治疗、辅助、削弱 |
| 灵御 | 185/130/24/15/15 | 0.06/1.5 | 18/11/2.5/1.7/1.3 | 召唤、奇门 |

> 微调允许范围：单项 ±10% 内平移，且必须另一项等值反向平移（总预算不变）。

## 2. 技能构成恒定

- **阶段1（当前）**：每角色 4 技能，learnLevel 阶梯 1/5/8/12（允许两个 1 级技，参照圣职原型）。技能数值=克隆既有技能（mp/cd/power/comboHits/buffId/critBonus/cleanse/summonId 全同），只改 id/名字/vfx。
- **阶段3（目标）**：门派共通技 3 个（同派男女共享，1/5/15 级）+ 个人专属技 3 个（10/25/40 级，体现命途差异）+ 觉醒技 1 个（50 级，"逆命时刻"演出技，倍率最高冷却最长）。
- 技能 id 规范：`{角色前缀}_{技能名拼音}`（前缀唯一：tie/yao/mu/chun/hai/luo/fen/li/yan/pan/suan/xuan…新角色自定不冲突的前缀）。
- SkillDef **不加 element**——克制跟随施放者五行（BattleUnit.Element）。

## 3. 必填字段（classes.json 条目 schema）

```jsonc
{
  "id": "char_{门派}_{m|f}",       // 固定格式，Validate 依赖 sectId+gender 校验
  "name": "铁无锋",                 // 命名规范见 §4
  "sectId": "sect_metal",           // 六派之一
  "gender": "m",                    // m | f，每门派恰好一男一女
  "routeName": "重剑·断岳",         // 命途名（发展路线）
  "roleTag": "输出",                // 输出|治疗|控制|坦克|辅助|召唤|削弱
  "description": "……",              // 面板一行简介
  "lore": "命格断他…他偏…",         // 一句话人设，必须是"宿命→逆命"结构
  "quote": "锋不在剑，在不肯认命的手。", // 选角台词 1 句
  "baseHp": 240, ...                // 抄原型模板（§1）
  "skills": ["tie_duanyue", ...],   // 4 技能（阶段3 后 7 技能）
  "appearanceId": "app_class_tiewufeng" // 前缀必须 app_class_（SpriteLoader 路由零改动）
}
```

## 4. 命名规范

- 姓氏取门派意象字：铁/钥（黑铁钥）、木/春（翠春林）、海/洛（浩瀚海）、焚/炎（深焚渊）、岩/磐（巨岩堡）、算/璇（天机门）。
- 名含命途意象（无锋→断岳、潮音→涌浪）。
- 人设一句话必须是 **"宿命判词 → 逆命行动"** 两段结构（前半句命格怎么判、后半句他/她怎么逆）。
- 禁用现实名人与其它游戏角色名。

## 5. 五行推导与客户端接入

- 角色五行**不写在角色条目上**，由 `Sects[sectId].element` 推导（服务端 `BattleService.ResolveClassElement`）。
- 3D 模型：`CharacterModels.TsmMap` 加一行 appearanceId→tsm 模型名（当前男→zhanchi 女→ziyan，Q 版专属模型后细分）；KayMap 同步加回退。
- 2D 立绘：按 art-style-bible.md 角色模板出图，文件名=appearanceId，落 `client/AetherwingGodot/art/Classes/`。

## 6. 新增角色 checklist

1. classes.json 加条目（抄原型 §1 + 填 §3 字段）——注意同派必须一男一女成对加；
2. skills.json 加 4（阶段3 为 7）条克隆技能，classId=角色 id；
3. CharacterModels.TsmMap/KayMap 各加一行；
4. art-manifest.json 加立绘条目（app_class_ 前缀）；
5. 跑 `dotnet run --project Aetherwing.Tests`（Validate 兜底门派配对/引用完整性）；
6. 跑 `server\sync-configs.ps1` 同步客户端；
7. CharSelectScreenshotTest 截图确认选角面板渲染。
