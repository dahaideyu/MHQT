using Aetherwing.Core.Config;

namespace Aetherwing.Tests;

/// <summary>
/// 阶段4.2c 宝宝进化：配置完整性（每条 evolvesToId 都能解析、终形态不可再进化、属性确实变强）。
/// PetLogic.Evolve 的门槛/切换/技能授予逻辑在 Aetherwing.Api 层（Tests 项目按约定只引用 Core，
/// 不引入 Api/Data 依赖），已通过手动起服务端 + POST /api/pet/evolve 验证，见冒烟测试与会话记录。
/// </summary>
public class PetEvolutionTests
{
    private static readonly ConfigDatabase Config = TestConfig.Load();

    [Fact]
    public void Config_EveryEvolutionTargetExistsAndIsStrongerAndFinal()
    {
        foreach (var def in Config.Pets.Values)
        {
            if (def.EvolvesToId == null) continue;
            Assert.True(Config.Pets.ContainsKey(def.EvolvesToId), $"{def.Id} 进化目标 {def.EvolvesToId} 不存在");
            Assert.True(def.EvolveLevel > 0, $"{def.Id} 进化等级必须>0");

            var evolved = Config.Pets[def.EvolvesToId];
            Assert.Null(evolved.EvolvesToId); // 目前只做一段进化，终形态不可再进化
            Assert.True(evolved.BaseHp > def.BaseHp, $"{evolved.Id} HP 应高于 {def.Id}");
            Assert.True(evolved.BaseAttack > def.BaseAttack, $"{evolved.Id} 攻击应高于 {def.Id}");
        }
    }

    [Fact]
    public void Config_EvolvedSkillPoolSupersetsBaseFormPlusExclusive()
    {
        foreach (var def in Config.Pets.Values)
        {
            if (def.EvolvesToId == null) continue;
            var evolved = Config.Pets[def.EvolvesToId];
            foreach (var s in def.SkillPool)
                Assert.Contains(s, evolved.SkillPool); // 旧技能全部保留
            Assert.True(evolved.SkillPool.Count > def.SkillPool.Count, $"{evolved.Id} 应比 {def.Id} 多至少一个进化专属技");
        }
    }
}
