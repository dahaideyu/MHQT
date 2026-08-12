namespace Aetherwing.Core.Battle;

public static class DamageCalculator
{
    /// <summary>Relation: 1=攻击方克制目标, -1=被克, 0=中性。</summary>
    public record DamageResult(int Amount, bool IsCrit, int Relation = 0);

    /// <summary>
    /// 基础伤害 = 攻 × 威力 − 防 × 0.6，保底为攻 × 0.05；五行克制 ×1.2/×0.8；±5% 浮动；按暴击率判定暴击。
    /// </summary>
    public static DamageResult Calculate(BattleUnit attacker, BattleUnit target, double power, double critBonus, Random rng)
    {
        int relation = ElementSystem.Relation(attacker.Element, target.Element);
        double raw = attacker.EffectiveAttack * power - target.EffectiveDefense * 0.6;
        raw = Math.Max(raw, attacker.EffectiveAttack * 0.05);
        raw *= ElementSystem.Multiplier(attacker.Element, target.Element);
        raw *= 0.95 + rng.NextDouble() * 0.10;

        bool crit = rng.NextDouble() < Math.Clamp(attacker.EffectiveCritRate + critBonus, 0, 1);
        if (crit) raw *= attacker.CritDamage;

        return new DamageResult(Math.Max(1, (int)Math.Round(raw)), crit, relation);
    }

    /// <summary>治疗量 = 攻 × 威力 ± 5% 浮动。</summary>
    public static int CalculateHeal(BattleUnit healer, double power, Random rng)
    {
        double raw = healer.EffectiveAttack * power * (0.95 + rng.NextDouble() * 0.10);
        return Math.Max(1, (int)Math.Round(raw));
    }
}
