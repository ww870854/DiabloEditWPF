using System.Collections.Generic;
using System.Linq;

namespace D2Save.Core;

/// <summary>悬浮提示行的颜色，顺序与原工程 CDlgSuspend::FONT_COLOR 一一对应。</summary>
public enum TipColor : byte
{
    White = 0,   // 白
    Blue,        // 蓝（魔法词缀/符文/不可破坏/镶嵌数）
    Green,       // 绿（套装属性 / 已拥有的套装部件）
    Rare,        // 黄（稀有）
    Unique,      // 暗金
    Craft,       // 橙（手工）
    Red,         // 红（未鉴定 / 未拥有部件）
    Gray,        // 灰（无形低质底材 / 分组标题）
}

/// <summary>悬浮提示的一行：颜色 + 文本。IsName 为展示层标记：true 表示该行是物品名称行（界面据此加粗居中）。</summary>
public readonly struct TipLine
{
    public readonly TipColor Color;
    public readonly string Text;
    public readonly bool IsName;

    public TipLine(TipColor color, string text, bool isName = false)
    {
        Color = color;
        Text = text;
        IsName = isName;
    }
}

/// <summary>
/// 物品悬浮提示文本生成，对应原工程 CDlgSuspend::GetItemInfo / AddPropertyList。
/// 只产出「颜色 + 文本」序列，与界面无关；界面层据此逐行着色渲染。
/// </summary>
public sealed partial class MetaDatabase
{
    /// <summary>
    /// 生成一件物品的悬浮提示行。
    /// <paramref name="iGems"/> 为镶嵌宝石数量（兼容旧调用，实际按已解析出的镶嵌物数量钳制）。
    /// <paramref name="pOwnedCodes"/> 为角色已拥有的套装部件 code（4 字节小端，含尾部空格），
    /// 用于像游戏一样列出整套部件并高亮已拥有者，可传 null。
    /// </summary>
    public List<TipLine> BuildItemTip(CD2Item pItem, int iGems, IReadOnlyCollection<uint> pOwnedCodes = null)
    {
        var msgs = new List<TipLine>();
        if (pItem == null) return msgs;

        void Add(TipColor c, string s)
        {
            if (!string.IsNullOrEmpty(s)) msgs.Add(new TipLine(c, s));
        }
        // 物品名称行：界面层据此加粗并居中显示
        void AddName(TipColor c, string s)
        {
            if (!string.IsNullOrEmpty(s)) msgs.Add(new TipLine(c, s, true));
        }

        if (pItem.Ear)
        {
            AddName(TipColor.White, CStringFormat(ItemSuspendUI(10), pItem.EarData.EarName));
            AddName(TipColor.White, ClassName(pItem.EarData.EarClass));
            AddName(TipColor.White, CStringFormat(ItemSuspendUI(11), pItem.EarData.EarLevel));
        }
        else if (pItem.IsUnknown)
        {
            AddName(TipColor.White, ItemName(pItem.MetaData.NameIndex));
        }
        else
        {
            var meta = pItem.MetaData;
            var quality = pItem.Quality();
            var color = meta.IsUnique ? TipColor.Unique
                : meta.IsCraft ? TipColor.Craft
                : quality <= 3 ? (pItem.Ethereal ? TipColor.Gray : TipColor.White)
                : (TipColor)(quality - 3);

            var name = new List<string> { ItemName(meta.NameIndex) };
            if (!pItem.Simple && pItem.ItemInfo != null && pItem.ItemInfo.ExtItemInfo != null)
            {
                var extInfo = pItem.ItemInfo.ExtItemInfo;

                // 个性化名字：按名字 + 's
                if (extInfo.PersonName != null)
                    AddName(color, D2Encoding.DecodeCharName(extInfo.PersonName) + "'s");

                // 前缀 / 后缀 / 名字
                switch (quality)
                {
                    case 1: // 劣质
                        name.Insert(0, ItemSuspendUI(0));
                        break;
                    case 2: // 普通
                        if (meta.HasMonsterID)
                            name.Insert(0, MonsterName(extInfo.MonsterId));
                        break;
                    case 3: // 优质
                        name.Insert(0, ItemSuspendUI(1));
                        break;
                    case 4: // 魔法
                        if (LangIndex == 0)
                        {
                            // 英文按「前缀 + 基名 + 后缀」
                            name.Insert(0, MagicPrefix(extInfo.Prefix));
                            name.Add(MagicSuffix(extInfo.Suffix));
                        }
                        else
                        {
                            // 中文（简/繁）按游戏端顺序「前缀 + 后缀 + 基名」
                            var sPref = MagicPrefix(extInfo.Prefix);
                            var sSuff = MagicSuffix(extInfo.Suffix);
                            var sBase = ItemName(meta.NameIndex);
                            name.Clear();
                            name.Add(sPref);
                            name.Add(sSuff);
                            name.Add(sBase);
                        }
                        break;
                    case 5: // 套装
                        AddName(color, SetItemName(extInfo.SetId));
                        break;
                    case 6: // 稀有
                        if (extInfo.RareName != null)
                            AddName(color, JoinTokens(RareCraftedName(extInfo.RareName.Name1),
                                                  RareCraftedName(extInfo.RareName.Name2)));
                        break;
                    case 7: // 暗金
                        {
                            var uni = UniqueName(extInfo.UniId);
                            if (!string.IsNullOrEmpty(uni)) AddName(color, uni);
                        }
                        break;
                    case 8: // 手工
                        if (extInfo.CraftName != null)
                            AddName(color, JoinTokens(RareCraftedName(extInfo.CraftName.Name1),
                                                  RareCraftedName(extInfo.CraftName.Name2)));
                        break;
                }
            }

            // 1.09：存档里的符文之语编号与 MOD 的 Runes.txt 行号不对应，
            // 改为用底材上「按顺序镶嵌的符文 code 序列」反查，命中即显示符文之语名。
            if (quality <= 3)
            {
                var vRuneCodes = new List<string>();
                foreach (var gem in pItem.GemItems)
                {
                    if (gem.Ear || gem.IsUnknown || gem.ItemInfo == null) continue;
                    var gc = gem.ItemInfo.TypeName;
                    var sCode = string.Concat((char)gc[0], (char)gc[1], (char)gc[2]).ToLowerInvariant();
                    if (sCode.Length == 3 && sCode[0] == 'r')
                    {
                        var nRune = SafeAtoi(sCode.Substring(1));
                        if (nRune >= 1 && nRune <= 33) vRuneCodes.Add(sCode);
                    }
                }
                var pRW = RunewordByRunes109(vRuneCodes);
                if (pRW != null)
                {
                    AddName(TipColor.Unique, RunewordDisplayName109(pRW));
                    color = TipColor.Gray;
                }
                else if (pItem.IsRuneWord() && pItem.ItemInfo != null)
                {
                    // 配方表缺失时回退到存档编号直查（至少留个名字）
                    var sName = RuneWordName((uint)pItem.ItemInfo.RuneWordId);
                    if (!string.IsNullOrEmpty(sName))
                    {
                        AddName(TipColor.Unique, sName);
                        color = TipColor.Gray;
                    }
                }
            }

            AddName(color, JoinTokens(name));

            // 符文（simple 物品，存档里不带属性）：像游戏一样查 gems.txt 动态渲染三组 mod
            if (pItem.Simple && pItem.ItemInfo != null)
            {
                var nLang = LangIndex >= 0 && LangIndex < 3 ? LangIndex : 1;
                var rc = pItem.ItemInfo.TypeName;
                // 存档 sTypeName 是 4 字节（符文为 "r26"+空格），gems.txt 的 code 只有 3 字节，
                // 这里只取低 3 字节，与建表键保持一致。
                var dwRuneCode = (uint)rc[0] | ((uint)rc[1] << 8) | ((uint)rc[2] << 16);
                var pRune = RuneByCode109(dwRuneCode);
                if (pRune != null)
                {
                    if (pRune.LevelReq > 0)
                        Add(TipColor.White, CStringFormat(aRReq[nLang], pRune.LevelReq));

                    void EmitGroup(GemMod109[] vMod, string[] ppTitle)
                    {
                        var vLine = new List<string>();
                        foreach (var m in vMod)
                        {
                            if (m.WStat == 0xFFFF) continue;
                            var sD = GemModDescription109(m);
                            if (!string.IsNullOrEmpty(sD)) vLine.Add(sD);
                        }
                        if (vLine.Count == 0) return;
                        Add(TipColor.Gray, ppTitle[nLang]);
                        foreach (var s in vLine) Add(TipColor.Blue, s);
                    }
                    EmitGroup(pRune.Weapon, aGrpW);
                    EmitGroup(pRune.Helm, aGrpH);
                    EmitGroup(pRune.Shield, aGrpS);
                }
            }

            // 总防御值 / 单手伤害 / 双手伤害
            var ts = pItem.ItemInfo?.TypeSpecificInfo;
            if (meta.HasDef && ts != null)
                Add(TipColor.White, CStringFormat(ItemSuspendUI(2), (uint)ts.GetDefence()));
            else if (meta.Damage1Min > 0)
                Add(TipColor.White, CStringFormat(ItemSuspendUI(3), meta.Damage1Min, meta.Damage1Max));
            else if (meta.Damage2Min > 0)
                Add(TipColor.White, CStringFormat(ItemSuspendUI(4), meta.Damage2Min, meta.Damage2Max));

            // 需求等级：暗金查 uniqueitems.txt；魔法/稀有/手工取底材与全部词缀 levelreq 的最大值
            if (pItem.ItemInfo != null && pItem.ItemInfo.ExtItemInfo != null)
            {
                var ext = pItem.ItemInfo.ExtItemInfo;
                var iReq = -1;
                var iQ = ext.Quality;
                if (iQ == 7)
                {
                    if (UniqueLevelReq109(ext.UniId, out var iU)) iReq = iU;
                }
                else if (iQ == 4 || iQ == 6 || iQ == 8)
                {
                    var bc = pItem.ItemInfo.TypeName;
                    var dwCode = (uint)bc[0] | ((uint)bc[1] << 8) | ((uint)bc[2] << 16) | ((uint)bc[3] << 24);
                    iReq = BaseLevelReq109(dwCode);
                    var vPref = new List<uint>();
                    var vSuff = new List<uint>();
                    if (iQ == 4)
                    {
                        if (ext.Prefix != 0) vPref.Add(ext.Prefix);
                        if (ext.Suffix != 0) vSuff.Add(ext.Suffix);
                    }
                    else
                    {
                        var nm = iQ == 6 ? ext.RareName : ext.CraftName;
                        if (nm != null)
                        {
                            if (nm.Pref1 && nm.Pref1Value != 0) vPref.Add(nm.Pref1Value);
                            if (nm.Suff1 && nm.Suff1Value != 0) vSuff.Add(nm.Suff1Value);
                            if (nm.Pref2 && nm.Pref2Value != 0) vPref.Add(nm.Pref2Value);
                            if (nm.Suff2 && nm.Suff2Value != 0) vSuff.Add(nm.Suff2Value);
                            if (nm.Pref3 && nm.Pref3Value != 0) vPref.Add(nm.Pref3Value);
                            if (nm.Suff3 && nm.Suff3Value != 0) vSuff.Add(nm.Suff3Value);
                        }
                    }
                    foreach (var id in vPref) { var r = AffixLevelReq109(id, true); if (r > iReq) iReq = r; }
                    foreach (var id in vSuff) { var r = AffixLevelReq109(id, false); if (r > iReq) iReq = r; }
                }
                if (iReq > 0)
                {
                    var nLang = LangIndex >= 0 && LangIndex < 3 ? LangIndex : 1;
                    Add(TipColor.White, CStringFormat(aReqFmt[nLang], iReq));
                }
            }

            // 数量
            if (meta.IsStacked && ts != null)
                Add(TipColor.White, CStringFormat(ItemSuspendUI(5), (uint)ts.Quantity));
            else if (pItem.ItemInfo != null && pItem.ItemInfo.IsGold() && pItem.ItemInfo.Gold != null)
                Add(TipColor.White, CStringFormat(ItemSuspendUI(5), (uint)pItem.ItemInfo.Gold.Quantity));

            // 耐久度 / 不可破坏
            if (meta.HasDur && ts != null)
            {
                if (!ts.IsIndestructible())
                    Add(TipColor.White, CStringFormat(ItemSuspendUI(6), ts.CurDur, ts.MaxDurability));
                else
                    Add(TipColor.Blue, ItemSuspendUI(7));
            }

            // 属性
            if (!pItem.Simple && pItem.ItemInfo != null && ts != null)
            {
                msgs.AddRange(BuildPropertyList(TipColor.Blue, pItem.DwVersion, ts.PropertyList));
                if (pItem.IsSet())
                {
                    var setProps = ts.SetProperty;
                    for (var i = 0; i < setProps.Length; ++i)
                        if (setProps[i] != null)
                            msgs.AddRange(BuildPropertyList(TipColor.Green, pItem.DwVersion, setProps[i]));
                }
                else if (pItem.IsRuneWord() && ts.RuneWordPropertyList != null)
                    AddPropertyListTo(msgs, TipColor.Blue, pItem.DwVersion, ts.RuneWordPropertyList);

                // 底材上实际镶嵌的符文/宝石（按镶嵌顺序）
                if (pItem.GemItems.Count > 0)
                {
                    var nLang = LangIndex >= 0 && LangIndex < 3 ? LangIndex : 1;
                    Add(TipColor.Gray, aSockTitle[nLang]);
                    foreach (var gem in pItem.GemItems)
                    {
                        string sGemName;
                        if (gem.IsUnknown) sGemName = nLang == 0 ? "(unknown socketed item)" : "（未知镶嵌物）";
                        else if (gem.Ear) sGemName = "ear";
                        else sGemName = ItemFullName(gem);
                        if (!string.IsNullOrEmpty(sGemName)) Add(TipColor.White, sGemName);
                    }
                }
            }

            // 套装：像游戏一样列出整套部件（已拥有绿色，未拥有暗红色）
            if (pItem.IsSet() && pItem.ItemInfo != null && pOwnedCodes != null)
            {
                var bc = pItem.ItemInfo.TypeName;
                var dwCurCode = (uint)bc[0] | ((uint)bc[1] << 8) | ((uint)bc[2] << 16) | ((uint)bc[3] << 24);
                var pGrp = SetGroupByPieceCode(dwCurCode);
                if (pGrp != null && pGrp.Pieces.Count > 0)
                {
                    var nLang = LangIndex >= 0 && LangIndex < 3 ? LangIndex : 1;
                    // 整套名（白金/暗金色）：优先 names109zh[SetGroup]，否则部件所属套装的英文名
                    var sSetTitle = "";
                    if (nLang == 2 && !string.IsNullOrEmpty(pGrp.SetTc)) sSetTitle = pGrp.SetTc;
                    else if (nLang == 1 && !string.IsNullOrEmpty(pGrp.SetSc)) sSetTitle = pGrp.SetSc;
                    if (string.IsNullOrEmpty(sSetTitle)) sSetTitle = pGrp.SetEng;
                    if (!string.IsNullOrEmpty(sSetTitle)) Add(TipColor.Unique, sSetTitle);

                    foreach (var pc in pGrp.Pieces)
                    {
                        var dwCode = 0u;
                        for (var k = 0; k < 4; ++k)
                        {
                            var ch = k < pc.Code.Length ? (byte)pc.Code[k] : (byte)' ';
                            dwCode |= (uint)ch << (8 * k);
                        }
                        var bOwned = pOwnedCodes.Contains(dwCode);
                        var sName = "";
                        if (nLang == 2 && !string.IsNullOrEmpty(pc.NameTc)) sName = pc.NameTc;
                        else if (nLang == 1 && !string.IsNullOrEmpty(pc.NameSc)) sName = pc.NameSc;
                        if (string.IsNullOrEmpty(sName)) sName = pc.NameEng;
                        if (string.IsNullOrEmpty(sName)) sName = pc.Code.ToUpperInvariant();
                        Add(bOwned ? TipColor.Green : TipColor.Red, sName);
                    }
                }
            }

            // 无形
            if (pItem.Ethereal)
                Add(TipColor.Blue, ItemSuspendUI(8));

            // 孔数（已镶嵌数以实际解析出的镶嵌物为准，容错钳制不崩溃）
            if (pItem.Socketed && pItem.ItemInfo != null)
            {
                var s = pItem.ItemInfo.Sockets;
                var iUsed = pItem.GemItems.Count;
                if (iUsed < 0) iUsed = 0;
                if (s > 0 && iUsed > s) iUsed = s;
                Add(TipColor.Blue, CStringFormat(ItemSuspendUI(9), (uint)iUsed, (uint)s));
            }
        }

        if (!pItem.Identified)
            Add(TipColor.Red, ItemSuspendUI(12));

        return msgs;
    }

    /// <summary>
    /// 复刻原工程 CD2Item::ItemName()：返回一件物品的完整名称字符串
    /// （含劣/优前缀、魔法「前缀+后缀+基名」、套/暗金/稀有/手工名、符文之语、ETH 标记）。
    /// 主物品在 BuildItemTip 里按「分行 + 高亮」结构单独处理；本方法用于镶嵌物等需要「一行完整名」的场合。
    /// </summary>
    public string ItemFullName(CD2Item pItem)
    {
        if (pItem == null) return string.Empty;

        // 未知物品：名字从 MOD 物品表里找，找不到就退化成「未知物品（code）」
        if (pItem.IsUnknown)
        {
            if (pItem.ItemInfo != null)
            {
                var code = pItem.ItemInfo.TypeName;
                var dwType = (uint)code[0] | ((uint)code[1] << 8) | ((uint)code[2] << 16) | ((uint)code[3] << 24);
                var sMod = Item109MetaOf(dwType)?.Name;
                if (!string.IsNullOrEmpty(sMod))
                    return CStringFormat("%s（未知物品 %c%c%c%c）", sMod, code[0], code[1], code[2], code[3]);
                return CStringFormat("未知物品（%c%c%c%c）", code[0], code[1], code[2], code[3]);
            }
            return "未知物品";
        }

        // 耳朵：只有一行「xxx的耳朵」
        if (pItem.Ear)
            return CStringFormat(ItemSuspendUI(10), pItem.EarData.EarName);

        var meta = pItem.MetaData;

        // 底材名：内置库物品照旧走 NameIndex；运行时补注册的 MOD 物品 NameIndex=0，改用 MOD 物品表名。
        string sBaseName;
        var bc = pItem.ItemInfo?.TypeName;
        if (bc != null)
        {
            var dwCode = (uint)bc[0] | ((uint)bc[1] << 8) | ((uint)bc[2] << 16) | ((uint)bc[3] << 24);
            if (IsMissingItem109(dwCode))
            {
                var m = Item109MetaOf(dwCode);
                sBaseName = (m != null && !string.IsNullOrEmpty(m.Name)) ? m.Name : ItemName(meta.NameIndex);
            }
            else sBaseName = ItemName(meta.NameIndex);
        }
        else sBaseName = ItemName(meta.NameIndex);

        var name = new List<string> { sBaseName };
        if (!pItem.Simple)
        {
            var extInfo = pItem.ItemInfo?.ExtItemInfo;
            if (extInfo != null)
            {
                switch (extInfo.Quality)
                {
                    case 1: // 劣质
                        name.Insert(0, ItemSuspendUI(0));
                        break;
                    case 3: // 优质
                        name.Insert(0, ItemSuspendUI(1));
                        break;
                    case 4: // 魔法
                        if (LangIndex == 0)
                        {
                            // 英文「前缀 + 基名 + 后缀」
                            name.Insert(0, MagicPrefix(extInfo.Prefix));
                            name.Add(MagicSuffix(extInfo.Suffix));
                        }
                        else
                        {
                            // 中文（简/繁）「前缀 + 后缀 + 基名」
                            var sPref = MagicPrefix(extInfo.Prefix);
                            var sSuff = MagicSuffix(extInfo.Suffix);
                            var sBase = ItemName(meta.NameIndex);
                            name.Clear();
                            name.Add(sPref);
                            name.Add(sSuff);
                            name.Add(sBase);
                        }
                        break;
                    case 5: // 套装
                        name.Insert(0, SetItemName(extInfo.SetId));
                        break;
                    case 6: // 稀有
                        name.InsertRange(0, new[]
                        {
                            RareCraftedName(extInfo.RareName.Name1),
                            RareCraftedName(extInfo.RareName.Name2)
                        });
                        break;
                    case 7: // 暗金
                        name.Insert(0, UniqueName(extInfo.UniId));
                        break;
                    case 8: // 手工
                        name.InsertRange(0, new[]
                        {
                            RareCraftedName(extInfo.CraftName.Name1),
                            RareCraftedName(extInfo.CraftName.Name2)
                        });
                        break;
                    default:
                        if (meta.HasMonsterID)
                            name.Insert(0, MonsterName(extInfo.MonsterId));
                        break;
                }
                // 符文之语（仅普通/优质底材）
                if (extInfo.Quality <= 3 && pItem.IsRuneWord())
                    name.Insert(0, RuneWordName((uint)pItem.ItemInfo.RuneWordId));
                // 无形标记
                if (pItem.Ethereal)
                    name.Add("(ETH)");
            }
        }
        return JoinTokens(name);
    }

    private static readonly string[] aRReq =
        { "Required Level: %d", "须要等级：%d", "須要等級：%d" };
    private static readonly string[] aReqFmt =
        { "Required Level: %d", "须要等级：%d", "須要等級：%d" };
    private static readonly string[] aGrpW =
        { "When Socketed in a Weapon:", "镶嵌在武器中时：", "鑲嵌在武器中時：" };
    private static readonly string[] aGrpH =
        { "When Socketed in Armor or Helm:", "镶嵌在盔甲或头盔中时：", "鑲嵌在盔甲或頭盔中時：" };
    private static readonly string[] aGrpS =
        { "When Socketed in a Shield:", "镶嵌在盾牌中时：", "鑲嵌在盾牌中時：" };
    private static readonly string[] aSockTitle =
        { "Socketed:", "已镶嵌：", "已鑲嵌：" };

    private static readonly string[] sAllSkillFmt =
        { "%+d to All Skills", "全部技能 %+d", "全部技能 %+d" };
    private static readonly string[] sAllResistFmt =
        { "All Resistances %+d%%", "所有抗性 %+d%%", "所有抗性 %+d%%" };
    private static readonly string[] sAddDamageFmt =
        { "Adds %d-%d Damage", "增加 %d-%d 伤害", "增加 %d-%d 傷害" };
    private static readonly string[] sAddDamageSingleFmt =
        { "Adds %d Damage", "增加 %d 伤害", "增加 %d 傷害" };

    private static readonly ushort[] s_aClassSkill109 = { 83, 84, 85, 86, 87, 179, 180 };
    private static readonly ushort[] s_aResist109 = { 39, 41, 43, 45 };

    /// <summary>把 tokens 里非空项用单个空格连接（对应原工程 CDlgSuspend 的 text()）。</summary>
    private static string JoinTokens(params string[] tokens) => JoinTokens((IEnumerable<string>)tokens);

    private static string JoinTokens(IEnumerable<string> tokens)
    {
        var sb = new System.Text.StringBuilder();
        foreach (var t in tokens)
        {
            if (string.IsNullOrEmpty(t)) continue;
            if (sb.Length > 0) sb.Append(' ');
            sb.Append(t);
        }
        return sb.ToString();
    }

    /// <summary>属性列表 → 提示行；1.09 的两类「属性组」按游戏端规则合并（对应 CDlgSuspend::AddPropertyList）。</summary>
    private List<TipLine> BuildPropertyList(TipColor color, uint version, CPropertyList propList)
    {
        var msgs = new List<TipLine>();
        if (propList == null) return msgs;
        AddPropertyListTo(msgs, color, version, propList);
        return msgs;
    }

    private void AddPropertyListTo(List<TipLine> msgs, TipColor color, uint version, CPropertyList propList)
    {
        if (propList == null) return;

        void Add(TipColor c, string s)
        {
            if (!string.IsNullOrEmpty(s)) msgs.Add(new TipLine(c, s));
        }

        var nLang = LangIndex >= 0 && LangIndex < 3 ? LangIndex : 1;

        // 七条职业技能是否齐全，取最小值
        var iAllSkill = 0;
        var bHasAllSkill = version <= 0x5C;
        for (var k = 0; k < s_aClassSkill109.Length && bHasAllSkill; ++k)
        {
            var bFound = false;
            foreach (var q in propList.Properties)
            {
                if (q.Id != s_aClassSkill109[k]) continue;
                bFound = true;
                if (k == 0 || (int)q.Value < iAllSkill) iAllSkill = (int)q.Value;
                break;
            }
            if (!bFound) bHasAllSkill = false;
        }

        // 四条抗性是否齐全，取最小值
        var iAllResist = 0;
        var bHasAllResist = version <= 0x5C;
        for (var k = 0; k < s_aResist109.Length && bHasAllResist; ++k)
        {
            var bFound = false;
            foreach (var q in propList.Properties)
            {
                if (q.Id != s_aResist109[k]) continue;
                bFound = true;
                if (k == 0 || (int)q.Value < iAllResist) iAllResist = (int)q.Value;
                break;
            }
            if (!bFound) bHasAllResist = false;
        }

        // 1.09：单手最小/最大(21/22) 与投掷最小/最大(159/160)，数值相同时合并成一句话
        var bHas21 = false; var bHas22 = false; var bHas159 = false; var bHas160 = false;
        var iDmg21 = 0; var iDmg22 = 0; var iDmg159 = 0; var iDmg160 = 0;
        if (version <= 0x5C)
        {
            foreach (var q in propList.Properties)
            {
                switch (q.Id)
                {
                    case 21: bHas21 = true; iDmg21 = (int)q.Value; break;
                    case 22: bHas22 = true; iDmg22 = (int)q.Value; break;
                    case 159: bHas159 = true; iDmg159 = (int)q.Value; break;
                    case 160: bHas160 = true; iDmg160 = (int)q.Value; break;
                }
            }
        }
        var bMergeAddDmg = bHas21 && bHas22 && bHas159 && bHas160
            && iDmg21 == iDmg159 && iDmg22 == iDmg160;
        var bShownAddDmg = false;
        var bShownAllSkill = false;
        var bShownAllResist = false;

        foreach (var p in propList.Properties)
        {
            if (p.Id == 194 || p.Id == 152) continue; // 额外孔 与 不可破坏
            var id = p.Id;
            var v = (int)p.Value;

            if (bMergeAddDmg && (id == 21 || id == 22 || id == 159 || id == 160))
            {
                if (!bShownAddDmg)
                {
                    bShownAddDmg = true;
                    if (iDmg21 == iDmg22)
                        Add(color, CStringFormat(sAddDamageSingleFmt[nLang], iDmg21));
                    else
                        Add(color, CStringFormat(sAddDamageFmt[nLang], iDmg21, iDmg22));
                }
                continue;
            }

            if (bHasAllSkill && (id == 83 || id == 84 || id == 85 || id == 86 || id == 87 || id == 179 || id == 180))
            {
                if (!bShownAllSkill)
                {
                    bShownAllSkill = true;
                    if (iAllSkill != 0) Add(color, CStringFormat(sAllSkillFmt[nLang], iAllSkill));
                }
                if (v != iAllSkill)
                    Add(color, PropertyDescription(version, id, unchecked((uint)(v - iAllSkill))));
                continue;
            }

            if (bHasAllResist && (id == 39 || id == 41 || id == 43 || id == 45))
            {
                if (!bShownAllResist)
                {
                    bShownAllResist = true;
                    if (iAllResist != 0) Add(color, CStringFormat(sAllResistFmt[nLang], iAllResist));
                }
                if (v != iAllResist)
                    Add(color, PropertyDescription(version, id, unchecked((uint)(v - iAllResist))));
                continue;
            }

            Add(color, PropertyDescription(version, id, p.Value));
        }
    }
}
