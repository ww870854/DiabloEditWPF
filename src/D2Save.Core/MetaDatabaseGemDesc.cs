using System;

namespace D2Save.Core;

/// <summary>
/// 符文 mod 的显示文案生成，对应原工程 CDiabloEdit2App::GemModDescription109。
/// 符文属性由 gems.txt 动态生成、与存档无关，故一律按官方物品描述措辞内联，
/// 不走存档值逆运算（避免 +31 防御这类 base 偏置）。
/// </summary>
public sealed partial class MetaDatabase
{
    /// <summary>单个符文 mod 转显示文案；返回空串表示无法渲染（调用方跳过）。</summary>
    public string GemModDescription109(GemMod109 g)
    {
        var nLang = (LangIndex >= 0 && LangIndex < 3) ? LangIndex : 1;
        if (g == null || g.WStat == 0xFFFF) return string.Empty;

        string L3(string en, string sc, string tc) => nLang == 0 ? en : (nLang == 2 ? tc : sc);
        string F(string en, string sc, string tc, int a) => CStringFormat(L3(en, sc, tc), a);
        string F2(string en, string sc, string tc, int a, int b) => CStringFormat(L3(en, sc, tc), a, b);
        string F3(string en, string sc, string tc, int a, int b, int c) => CStringFormat(L3(en, sc, tc), a, b, c);

        var mn = g.Min;
        var mx = g.Max;
        var v = g.Max != 0 ? g.Max : g.Min;

        // —— 复合元素/毒素伤害（NKind==1）——
        if (g.NKind == 1)
        {
            if (g.WStat == 57)
            {
                // dmg-pois：Param=持续帧；Min/Max=每帧伤害率(/256)
                var frames = g.Param;
                var totMin = (mn * frames + 128) >> 8;
                var totMax = (mx * frames + 128) >> 8;
                var sec = frames / 25;
                if (totMin != totMax)
                    return F3("Adds %d-%d Poison Damage Over %d Seconds",
                              "+%d-%d 毒素伤害，持续 %d 秒",
                              "+%d-%d 毒素傷害，持續 %d 秒", totMin, totMax, sec);
                return F2("Adds %d Poison Damage Over %d Seconds",
                          "+%d 毒素伤害，持续 %d 秒",
                          "+%d 毒素傷害，持續 %d 秒", totMax, sec);
            }
            if (g.WStat == 54)
            {
                if (mn != mx) return F2("Adds %d-%d Cold Damage", "+%d-%d 冰冷伤害", "+%d-%d 冰冷傷害", mn, mx);
                return F("Adds %d Cold Damage", "+%d 冰冷伤害", "+%d 冰冷傷害", mx);
            }
            if (g.WStat == 48)
            {
                if (mn != mx) return F2("Adds %d-%d Fire Damage", "+%d-%d 火焰伤害", "+%d-%d 火焰傷害", mn, mx);
                return F("Adds %d Fire Damage", "+%d 火焰伤害", "+%d 火焰傷害", mx);
            }
            if (g.WStat == 50)
                return F2("Adds %d-%d Lightning Damage", "+%d-%d 闪电伤害", "+%d-%d 閃電傷害", mn, mx);
        }

        // —— 单值属性（NKind==0）与几个需自定义模板的特殊项 ——
        switch (g.WStat)
        {
            // 四属性
            case 0: return F("+%d to Strength", "+%d 力量", "+%d 力量", v);
            case 1: return F("+%d to Energy", "+%d 精力", "+%d 精力", v);
            case 2: return F("+%d to Dexterity", "+%d 敏捷", "+%d 敏捷", v);
            case 3: return F("+%d to Vitality", "+%d 体力", "+%d 體力", v);
            case 7: return F("+%d to Life", "+%d 生命", "+%d 生命", v);
            case 9: return F("+%d to Mana", "+%d 法力", "+%d 法力", v);
            case 76: return F("+%d%% to Maximum Life", "+%d%% 最大生命", "+%d%% 最大生命", v);
            case 77: return F("+%d%% to Maximum Mana", "+%d%% 最大法力", "+%d%% 最大法力", v);
            case 27: return F("Regenerate Mana %d%%", "法力重生 %d%%", "法力重生 %d%%", v);
            // 攻击/防御
            case 19: return F("+%d to Attack Rating", "+%d 攻击等级", "+%d 攻擊等級", v);
            case 119: return F("+%d%% to Attack Rating", "+%d%% 攻击等级", "+%d%% 攻擊等級", v);
            case 31: return F("+%d Defense", "+%d 防御", "+%d 防禦", v);
            case 16: return F("+%d%% Enhanced Defense", "+%d%% 增强防御", "+%d%% 增強防禦", v);
            case 32: return F("+%d Defense vs. Missile", "+%d 对远程攻击的防御", "+%d 對遠端攻擊的防禦", v);
            case 20: return F("%d%% Increased Chance of Blocking", "%d%% 格挡几率", "%d%% 格檔機率", v);
            case 102: return F("%d%% Faster Block Rate", "%d%% 快速格挡速度", "%d%% 較快速格檔率", v);
            case 99: return F("%d%% Faster Hit Recovery", "%d%% 快速再度攻击", "%d%% 快速再度攻擊", v);
            case 93: return F("%d%% Increased Attack Speed", "%d%% 提升攻击速度", "%d%% 提升攻擊速度", v);
            // 伤害
            case 21: return F("+%d to Minimum Damage", "+%d 最小伤害", "+%d 最小傷害", v);
            case 22: return F("+%d to Maximum Damage", "+%d 最大伤害", "+%d 最大傷害", v);
            case 17:
                if (mn != mx)
                    return F2("+%d%% to Minimum Damage / +%d%% to Maximum Damage",
                              "+%d%% 最小伤害 / +%d%% 最大伤害",
                              "+%d%% 最小傷害 / +%d%% 最大傷害", mn, mx);
                return F("+%d%% Enhanced Damage", "+%d%% 增强伤害", "+%d%% 增強傷害", v);
            case 121: return F("+%d%% Damage to Demons", "+%d%% 对恶魔的伤害", "+%d%% 對惡魔的傷害", v);
            case 122: return F("+%d%% Damage to Undead", "+%d%% 对不死生物的伤害", "+%d%% 對不死生物的傷害", v);
            case 123: return F("+%d to Attack Rating against Demons", "+%d 对恶魔的攻击等级", "+%d 對惡魔的攻擊等級", v);
            case 124: return F("+%d to Attack Rating against Undead", "+%d 对不死生物的攻击等级", "+%d 對不死生物的攻擊等級", v);
            case 78: return F("Attacker Takes Damage of %d", "攻击者受到伤害 %d", "攻擊者受到傷害 %d", v);
            case 116: return F("-%d%% Target Defense", "-%d%% 目标防御", "-%d%% 目標防禦", v);
            case 115: return L3("Ignores Target Defense", "忽略目标防御", "忽略目標防禦");
            // 四抗
            case 39: return F("+%d%% Fire Resist", "+%d%% 火焰抗性", "+%d%% 火焰抗性", v);
            case 41: return F("+%d%% Lightning Resist", "+%d%% 闪电抗性", "+%d%% 閃電抗性", v);
            case 43: return F("+%d%% Cold Resist", "+%d%% 冰冷抗性", "+%d%% 冰冷抗性", v);
            case 45: return F("+%d%% Poison Resist", "+%d%% 毒素抗性", "+%d%% 毒素抗性", v);
            case 40: return F("+%d%% to Maximum Fire Resist", "+%d%% 火焰抗性上限", "+%d%% 火焰抗性上限", v);
            case 42: return F("+%d%% to Maximum Lightning Resist", "+%d%% 闪电抗性上限", "+%d%% 閃電抗性上限", v);
            case 44: return F("+%d%% to Maximum Cold Resist", "+%d%% 冰冷抗性上限", "+%d%% 冰冷抗性上限", v);
            case 46: return F("+%d%% to Maximum Poison Resist", "+%d%% 毒素抗性上限", "+%d%% 毒素抗性上限", v);
            case 33: return F("+%d%% to All Resistances", "+%d%% 所有抗性", "+%d%% 所有抗性", v);
            // 偷取/减伤
            case 60: return F("%d%% Life Stolen per Hit", "%d%% 击中偷取生命", "%d%% 擊中偷取生命", v);
            case 62: return F("%d%% Mana Stolen per Hit", "%d%% 击中偷取法力", "%d%% 擊中偷取法力", v);
            case 34: return F("Damage Reduced by %d", "伤害减少 %d", "傷害減少 %d", v);
            case 36: return F("Damage Reduced by %d%%", "伤害减少 %d%%", "傷害減少 %d%%", v);
            case 35: return F("Magic Damage Reduced by %d", "魔法伤害减少 %d", "魔法傷害減少 %d", v);
            case 114: return F("%d%% Damage Taken Goes To Mana", "%d%% 伤害转化为法力", "%d%% 傷害轉化為法力", v);
            // 打击触发/特效
            case 136: return F("%d%% Chance of Crushing Blow", "%d%% 压碎性打击", "%d%% 壓碎性打擊", v);
            case 141: return F("%d%% Deadly Strike", "%d%% 致命攻击", "%d%% 致命攻擊", v);
            case 135: return F("%d%% Chance of Open Wounds", "%d%% 撕开伤口", "%d%% 撕開傷口", v);
            case 81: return L3("Knockback", "击退", "擊退");
            case 138: return F("+%d Mana After Each Kill", "每杀死一个敌人 +%d 法力", "每殺死一個敵人 +%d 法力", v);
            case 134: return F("Freezes Target +%d", "冰冻目标 +%d", "冰凍目標 +%d", v);
            case 112: return F("Hit Causes Monster to Flee %d%%", "击中使怪物逃跑 %d%%", "擊中使怪物逃跑 %d%%", v);
            case 113: return F("Monster Flee %d%%", "使怪物逃跑 %d%%", "使怪物逃跑 %d%%", v);
            // 经济/需求/其它
            case 79: return F("%d%% Extra Gold From Monsters", "%d%% 额外金币从怪物身上取得", "%d%% 額外金幣從怪物身上取得", v);
            case 80: return F("%d%% Better Chance of Getting Magic Items", "%d%% 获得魔法装备几率", "%d%% 獲得魔法裝備機率", v);
            case 91: return F("Requirements -%d%%", "需求 -%d%%", "需求 -%d%%", v);
            case 89: return F("+%d Light Radius", "+%d 照亮范围", "+%d 照亮範圍", v);
            case 154: return F("Slows Stamina Drain by %d%%", "减缓耐力消耗 %d%%", "減緩耐力消耗 %d%%", v);
            case 153: return L3("Cannot Be Frozen", "无法冰冻", "無法冰凍");
            case 152: return L3("Indestructible", "无法破坏", "無法破壞");
            case 117: return F("Prevent Monster Heal %d", "防止怪物自疗 %d", "防止怪物自療 %d", v);
            default: break;
        }

        // 未覆盖的 stat：退回统一属性文案（单值，做 base 逆运算）
        {
            var md = PropertyMetaData(0x5C, g.WStat);
            if (md.Bits > 0)
            {
                var pk = md.GetValue(new[] { g.Max });
                if (pk.Ok) return PropertyDescription(0x5C, g.WStat, pk.Value);
            }
        }
        return string.Empty;
    }
}
