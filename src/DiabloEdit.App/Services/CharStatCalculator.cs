using System;

namespace DiabloEdit.App
{
    /// <summary>
    /// 角色基础生命 / 法力 / 耐力自动计算。
    ///
    /// 复刻暗黑破坏神 II（资料片 charstats 规则）的裸装基础上限公式，只依赖
    /// 职业、等级、体力、精力，不含装备、技能、战吼、神殿等任何外部加成：
    ///
    ///   基础生命 = 初始生命 + (等级-1)*每级生命 + (体力-初始体力)*每点体力生命
    ///   基础法力 = 初始法力 + (等级-1)*每级法力 + (精力-初始精力)*每点精力法力
    ///   基础耐力 = 初始耐力 + (等级-1)*每级耐力 + (体力-初始体力)*每点体力耐力
    ///
    /// 暗黑2内部这些值全部以 1/8 为单位累计、每一步向下取整，因此这里统一用
    /// 「八分之几」的整数定点运算，避免 double 浮点误差，再在最后除回整数。
    /// 任务（兰森之书 +5 属性、ACT3 生命卷轴 +20/+5 等）不参与，因为编辑器只
    /// 知道四围与等级，无法获知任务完成情况；需要时关掉自动计算手动填。
    /// </summary>
    public static class CharStatCalculator
    {
        // 顺序与存档 CharClass / 职业下拉一致：
        // 0 亚马逊 1 法师 2 死灵 3 圣骑 4 野蛮 5 德鲁伊 6 刺客
        // 每条：初始体力, 初始精力, 初始耐力, 初始生命, 初始法力,
        //       每级耐力(/8), 每级生命(/8), 每级法力(/8),
        //       每点体力→耐力(/8), 每点体力→生命(/8), 每点精力→法力(/8)
        private static readonly int[,] Table =
        {
            // vit ene sta life mana  lvlSta lvlLife lvlMana  pVitSta pVitLife pEneMana
            { 20, 15,  84,  50,  15,   8,    16,    12,      8,      24,      12 }, // 亚马逊
            { 10, 35,  74,  40,  35,   8,     8,    16,      8,      16,      16 }, // 法师
            { 15, 25,  79,  45,  25,   8,    12,    16,      8,      16,      16 }, // 死灵法师
            { 25, 15,  89,  55,  15,   8,    16,    12,      8,      24,      12 }, // 圣骑士
            { 25, 10,  92,  55,  10,   8,    16,     8,      8,      32,       8 }, // 野蛮人
            { 25, 20,  84,  55,  20,   8,    12,    16,      8,      16,      16 }, // 德鲁伊
            { 20, 25,  95,  50,  25,  10,    16,    12,     10,      24,      14 }, // 刺客
        };

        private const int ClassCount = 7;

        /// <summary>计算三项裸装基础上限（耐力、生命、法力），均为整数点数。</summary>
        public static (int stamina, int life, int mana) Compute(
            int charClass, int level, int strength, int dexterity, int vitality, int energy)
        {
            var ci = charClass;
            if (ci < 0 || ci >= ClassCount) ci = 0;
            if (level < 1) level = 1;

            int baseVit = Table[ci, 0];
            int baseEne = Table[ci, 1];
            int baseSta = Table[ci, 2];
            int baseLife = Table[ci, 3];
            int baseMana = Table[ci, 4];
            int lvlSta = Table[ci, 5];
            int lvlLife = Table[ci, 6];
            int lvlMana = Table[ci, 7];
            int pVitSta = Table[ci, 8];
            int pVitLife = Table[ci, 9];
            int pEneMana = Table[ci, 10];

            int dl = level - 1;
            int dVit = vitality - baseVit;
            int dEne = energy - baseEne;

            // 全部转成 1/8 单位累计，最后整除回点数（对齐游戏内部向下取整）。
            int sta8 = baseSta * 8 + dl * lvlSta + dVit * pVitSta;
            int life8 = baseLife * 8 + dl * lvlLife + dVit * pVitLife;
            int mana8 = baseMana * 8 + dl * lvlMana + dEne * pEneMana;

            int sta = sta8 / 8;
            int life = life8 / 8;
            int mana = mana8 / 8;
            if (sta < 1) sta = 1;
            if (life < 1) life = 1;
            if (mana < 1) mana = 1;
            return (sta, life, mana);
        }
    }
}
