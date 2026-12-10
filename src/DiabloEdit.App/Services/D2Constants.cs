namespace DiabloEdit.App
{
    /// <summary>
    /// 界面层用到的暗黑2数值常量与对照表，取自原 DlgCharBasicInfo.cpp。
    /// </summary>
    public static class D2Constants
    {
        /// <summary>1.09 生命/法力/耐力上限（完整 DWORD 右移 8 位）。</summary>
        public const uint LifeManaStamMax109 = 0x61A8; // 25000 //0xFFFFFFFFu >> 8; // 16777215

        /// <summary>1.10+ 生命/法力/耐力上限（21 位右移 8 位）。</summary>
        public const uint LifeManaStamMax110 = 8191;

        public const uint GoldPhysicalMax109 = 0xFFFFFFFFu;      // 完整 DWORD
        public const uint GoldPhysicalMax110 = (1u << 25) - 1;   // 33554431

        public const uint GoldModBodyLimit = 15480000;           // 背包约 1548 万
        public const uint GoldModStashLimit = 640000000;         // 仓库 6.4 亿

        public const uint GoldVanillaBodyLimit = 990000;
        public const uint GoldVanillaStashLimit = 2500000;

        /// <summary>版本下拉框：显示名 → 存档头版本字节。</summary>
        public static readonly (string Label, uint Version)[] VersionOptions =
        {
            ("1.09", 0x5C),
            ("1.1x", 0x60),
            ("Resurrected", 0x61),
            ("PTR2.4", 0x62),
            ("PTR2.5", 0x63),
            ("Standard 1.08", 0x59),
            ("1.07/Expansion 1.08", 0x57),
            ("1.00-1.06", 0x47),
        };

        /// <summary>等级与经验对照表（等级 1..99 对应索引 0..98）。</summary>
        public static readonly uint[] LevelAndExperience =
        {
            0,500,1500,3750,7875,14175,22680,32886,44396,57715,
            72144,90180,112725,140906,176132,220165,275207,344008,430010,537513,
            671891,839864,1049830,1312287,1640359,2050449,2563061,3203826,3902260,4663553,
            5493363,6397855,7383752,8458379,9629723,10906488,12298162,13815086,15468534,17270791,
            19235252,21376515,23710491,26254525,29027522,32050088,35344686,38935798,42850109,47116709,
            51767302,56836449,62361819,68384473,74949165,82104680,89904191,98405658,107672256,117772849,
            128782495,140783010,153863570,168121381,183662396,200602101,219066380,239192444,261129853,285041630,
            311105466,339515048,370481492,404234916,441026148,481128591,524840254,572485967,624419793,681027665,
            742730244,809986056,883294891,963201521,1050299747,1145236814,1248718217,1361512946,1484459201,1618470619,
            1764543065,1923762030,2097310703,2286478756,2492671933,2717422497,2962400612,3229426756,3520485254,3837739017,
        };

        /// <summary>新建人物初始属性点（对应原 OnInit 的 INIT_POINTS）。</summary>
        public static readonly int[,] InitPoints =
        {
            {20,25,15,20,84 << 8,50 << 8,15 << 8},   // 亚马逊
            {10,25,35,10,74 << 8,40 << 8,35 << 8},   // 法师
            {15,25,25,15,79 << 8,45 << 8,25 << 8},   // 死灵法师
            {25,20,15,25,89 << 8,55 << 8,15 << 8},   // 圣骑士
            {30,20,10,25,92 << 8,55 << 8,10 << 8},   // 野蛮人
            {15,20,20,25,84 << 8,55 << 8,20 << 8},   // 德鲁依
            {20,20,25,20,95 << 8,50 << 8,25 << 8},   // 刺客
        };

        public static int VersionIndexFromCode(uint ver)
        {
            for (var i = 0; i < VersionOptions.Length; ++i)
                if (VersionOptions[i].Version == ver) return i;
            return 0;
        }

        public static bool IsLegacy109ByVersion(uint ver) => ver < 0x5F;
    }
}
