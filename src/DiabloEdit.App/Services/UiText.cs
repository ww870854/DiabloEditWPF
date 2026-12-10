using D2Save.Core;

namespace DiabloEdit.App
{
    /// <summary>
    /// 界面文本访问层：优先取语言表末尾的「扩展界面 UI」补全段，
    /// 语言表缺失或尚未重新打包时回退到内置文案，保证任何情况下都有字可显示。
    /// 索引必须与 resources/txt_source/language.txt 末尾补全段的条目顺序严格一致。
    /// </summary>
    internal static class UiText
    {
        private static MetaDatabase Meta => AppState.Meta;

        private static string X(uint i, string fallback)
        {
            var s = Meta != null ? Meta.ExtUi(i) : string.Empty;
            return string.IsNullOrEmpty(s) ? fallback : s;
        }

        public static string Ready => X(0, "就绪");
        public static string Undo => X(1, "撤销");
        public static string AutoCalculate => X(2, "自动计算");
        public static string AutoCalculateTip => X(3, "勾选后按职业、等级、体力、精力自动计算耐力/生命/法力基础值（不含装备加成）；取消勾选可手动填写");
        public static string ShowOptions => X(4, "显示选项");
        public static string ShowCorpseItems => X(5, "显示尸体物品");
        public static string SecondWeaponSet => X(6, "第二套武器");
        public static string HideItemTip => X(7, "不显示物品信息悬浮窗");
        public static string EnableMercenary => X(8, "启用雇佣兵");
        public static string Stash => X(9, "箱子");
        public static string Inventory => X(10, "口袋");
        public static string Equipment => X(11, "人物装备");
        public static string ClearRecycleBin => X(12, "清空回收站");
        public static string UnrecognisedItem => X(13, "(未识别物品)");
        public static string ChooseMercenaryType => X(14, "请选择雇佣兵类型。");
        public static string ChooseMercenaryName => X(15, "请选择雇佣兵名字。");
        public static string Foundry => X(16, "铸造台");
        public static string Tip => X(17, "提示");
        public static string Yes => X(18, "是(Y)");
        public static string No => X(19, "否(N)");
        public static string Rune => X(20, "符文");
        public static string Gem => X(21, "宝石");
        public static string CharacterClass => X(22, "角色：");
        public static string NetPathSettings => X(23, "战网路径配置");
        public static string EnableNetEdit => X(24, "启用战网修改（保存时同步角色信息档专家位）");
        public static string SavePath => X(25, "存档路径：");
        public static string HeroInfoPath => X(26, "角色信息路径：");
        public static string Browse => X(27, "浏览…");
        public static string ChooseSaveFolder => X(28, "选择存档所在目录");
        public static string ChooseHeroInfoFolder => X(29, "选择角色信息档所在目录");
        public static string HeroInfoFilter => X(30, "角色信息档(*.*)|*.*");
        public static string NetPathNote => X(31, "勾选后才启用上面的路径；路径留空时按当前存档所在目录自动推导。角色信息档是战网/私服在 .d2s 之外为每个角色保存的 192 字节文件（无扩展名），战网环境通常位于存档目录下的账号子目录中，程序会自动在其中查找。");
        public static string NetEnabled => X(32, "战网修改已启用：保存时将同步角色信息档");
        public static string NetDisabled => X(33, "战网修改已停用");
        public static string AboutText => X(34, "Diablo Edit 2 — WPF 版\n暗黑破坏神 II 存档编辑器\n\n基于原 MFC 工程迁移，业务逻辑层复用。");
        public static string GoldTooMuchTitle => X(35, "金币超出原版上限");
        public static string GoldTooMuchText => X(36, "金币已超过 1.09d 原版上限(背包:990000/仓库:2500000).\n原版不支持该数额,仅修改过金币上限的 MOD 可正常读取.\n\n是否仍按当前数值保存？");
        public static string WeekDays => X(37, "日,一,二,三,四,五,六");
        public static string MonthTitleFormat => X(38, "yyyy 年 MM 月");
        public static string NewItem => X(39, "新建物品");
        public static string ModifyItem => X(40, "修改物品");
        public static string CopyItem => X(41, "复制");
        public static string PasteItem => X(42, "粘贴");
        public static string DeleteItem => X(43, "删除");
        public static string NewButton => X(44, "新建");
        public static string OpenButton => X(45, "打开");
        public static string SaveButton => X(46, "保存");
        public static string CloseButton => X(47, "关闭");
        public static string Confirm => X(48, "确定");

        /// <summary>「取消」按钮：直接复用语言表「其他窗口 UI」段的 Cancel 条目。</summary>
        public static string Cancel
        {
            get
            {
                var s = Meta != null ? Meta.OtherUI(12) : null;
                return string.IsNullOrEmpty(s) ? "取消" : s;
            }
        }
    }
}
