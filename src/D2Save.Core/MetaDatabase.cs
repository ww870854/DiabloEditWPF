using System.Globalization;
using System.Text;

namespace D2Save.Core;

/// <summary>语言表分段（顺序与索引必须和原工程 Diablo Edit2.h 的 LangSection 完全一致）。</summary>
public enum LangSection
{
    DUMMY_START,              // 0（占位，SectionSize 恒为 0）
    RUNE_WORD_NAME,           // 符文之语
    SET_ITEM_NAME,            // 套装名字
    UNIQUE_ITEM_NAME,         // 暗金装备名字
    RARE_CRAFTED_NAME,        // Rare 和 Crafted 装备名字
    MAGIC_SUFFIX,             // 魔法后缀
    MAGIC_PREFIX,             // 魔法前缀
    MONSTER_NAME,             // 怪物名称
    PROPERTY_NAME,            // 属性名称
    ITEM_NAME,                // 物品名称
    CLASS_NAME,               // 角色名字
    TIME_NAME,                // 时刻名字
    CLASS_SKILL_TAB_NAME,     // 角色技能树名字
    CLASS_SKILL_NAME,         // 角色技能名字
    NORMAL_SKILL_NAME,        // 通用技能名字
    QUEST_NAME,               // 任务名字
    WAY_POINT_NAME,           // 小站名字
    DIFFICULTY_NAME,          // 游戏难度
    ITEM_QUALITY_NAME,        // 物品质量名字
    ITEM_CATAGORY_NAME,       // 物品种类名字
    MERCENARY_TYPE_NAME,      // 雇佣兵类型名字
    MERCENARY_NAME_SCOUT,     // Rogue Scouts 类型雇佣兵名字
    MERCENARY_NAME_MERC,      // Desert Mercenary 类型雇佣兵名字
    MERCENARY_NAME_SOR,       // Eastern Sorceror 类型雇佣兵名字
    MERCENARY_NAME_BAR,       // Barbarian 类型雇佣兵名字
    MSG_BOX_INFO,             // 对话框消息
    CHAR_BASIC_INFO_UI,       // 角色基本信息 UI
    CHAR_ITEMS_UI,            // 角色装备信息 UI
    ITEM_SUSPEND_UI,          // 物品属性悬浮窗口 UI
    FOUNDRY_UI,               // 铸造台窗口 UI
    NEW_ITEM_UI,              // 创建物品窗口 UI
    OTHER_UI,                 // 其他窗口 UI
    SYSTEM_MENU,              // 系统菜单
    CHAR_ITEM_POPUP_MENU,     // 角色装备 UI 弹出菜单
    MENU_PROMPT,              // 菜单项的提示信息
    OTHER_MSG,                // 其他
}

/// <summary>三语名字（英文 / 简体 / 繁体），对应原工程 Name109。</summary>
public sealed class Name109
{
    public string[] V = { string.Empty, string.Empty, string.Empty };
    public bool IsEmpty => string.IsNullOrEmpty(V[0]) && string.IsNullOrEmpty(V[1]) && string.IsNullOrEmpty(V[2]);
}

/// <summary>MOD 物品代码 → 名字/类别，对应原工程 Item109Meta。</summary>
public sealed class Item109Meta
{
    public string Code = string.Empty;    // 原始 code（3 字符），供缺失物品按类别克隆时判定
    public string Name = string.Empty;    // 英文名（首次读到即固定）
    public bool NameSet;
    public int Category;                  // 0=armor 1=weapon 2=misc 3=gems
    public bool Compact;                  // compactsave
    public int Width = 1, Height = 1;     // invwidth / invheight
    public string Type = string.Empty;    // type 列
    public string InvFile = string.Empty; // invfile 列
    public int Component;                 // component 列
    public int LevelReq;                  // 底材需求等级
}

/// <summary>单个符文 mod（gems.txt 一组中的一项），对应原工程 GemMod109。</summary>
public sealed class GemMod109
{
    public ushort WStat = 0xFFFF;         // 映射到的属性 id；0xFFFF=无效
    public int NKind;                     // 0=普通单值，1=元素/毒素复合，2=偷命，3=偷法，4=全抗，5=增强伤害%，6=不可破坏
    public int Param, Min, Max;
}

/// <summary>符文条目，对应原工程 GemEntry109。</summary>
public sealed class GemEntry109
{
    public string Code = string.Empty;
    public string Letter = string.Empty;
    public int LevelReq;
    public GemMod109[] Weapon = { new(), new(), new() };
    public GemMod109[] Helm = { new(), new(), new() };
    public GemMod109[] Shield = { new(), new(), new() };
}

/// <summary>符文之语配方，对应原工程 RunewordEntry109。</summary>
public sealed class RunewordEntry109
{
    public string NameEng = string.Empty;
    public string NameSc = string.Empty;
    public string NameTc = string.Empty;
    public List<string> Runes = new();    // 按顺序的符文 code（rNN）
}

/// <summary>套装部件，对应原工程 SetPiece。</summary>
public sealed class SetPiece
{
    public string Code = string.Empty;
    public string NameEng = string.Empty;
    public string NameSc = string.Empty;
    public string NameTc = string.Empty;
}

/// <summary>套装组，对应原工程 SetGroup。</summary>
public sealed class SetGroup
{
    public string SetEng = string.Empty;
    public string SetSc = string.Empty;
    public string SetTc = string.Empty;
    public List<SetPiece> Pieces = new();
}

/// <summary>
/// 全局元数据数据库，对应原工程 CDiabloEdit2App 里的数据表。
/// 装载顺序与原工程 InitInstance 一致：语言表 → 物品表 → 属性表 → 新建人物模板。
/// </summary>
public sealed partial class MetaDatabase : IMetaProvider
{
    public const int CLASS_NAME_SIZE = 7;          // 角色数量
    public const int CLASS_SKILL_TAB_SIZE = 3;     // 每种角色技能树数量
    public const int CLASS_SKILL_NAME_SIZE = 30;   // 每种角色技能数量

    /// <summary>每种角色每个技能在语言段内的相对索引（原工程 Diablo Edit2.cpp CLASS_SKILL_INDEX）。</summary>
    public static readonly int[,] ClassSkillIndex =
    {
        { 0, 1,10,11,20, 2, 3,12,21,22, 4,13,14,23,24, 5, 6,15,25,26, 7, 8,16,17,27, 9,18,19,28,29 }, // Amazon
        { 0, 1,10,20,21, 2,11,12,22,23, 3, 4,13,14,24, 5, 6,15,16,25, 7,17,18,26,27, 8, 9,19,28,29 }, // Sorceress
        { 0,10,11,20,21, 1, 2,12,13,22, 3, 4,14,23,24, 5, 6,15,16,25, 7, 8,17,26,27, 9,18,19,28,29 }, // Necromancer
        { 0, 1,10,20,21, 2,11,12,22,23, 3, 4,13,24,25, 5, 6,14,15,26, 7, 8,16,17,27, 9,18,19,28,29 }, // Paladin
        { 0,10,11,12,20,21, 1, 2,13,14,15,22,23, 3, 4,16,24, 5, 6,17,25, 7,18,26,27, 8, 9,19,28,29 }, // Barbarian
        { 0, 1,10,11,20, 2, 3,12,21,22, 4,13,14,23,24, 5, 6,15,16,25, 7,17,18,26,27, 8, 9,18,19,29 }, // Druid
        { 0,10,11,20,21, 1, 2,12,22,23, 3, 4,13,14,24, 5,15,16,25,26, 6, 7,17,27,28, 8, 9,18,19,29 }, // Assassin
    };

    private readonly List<List<CItemMetaData>> _itemMetaData = new();
    private readonly Dictionary<uint, (int Section, int Index)> _idToMetaData = new();
    private readonly List<CPropertyMetaData> _propertyMetaData = new();
    private readonly List<List<string>> _saLanguage = new();
    private readonly List<uint> _aLangBases = new();

    /// <summary>语言表末尾「扩展界面 UI」补全段的起始行下标；未找到时为 uint.MaxValue。</summary>
    private uint _extUiBase = uint.MaxValue;

    /// <summary>扩展界面 UI 段的节标记（用于区别于语言表里其它节）。</summary>
    private const string ExtUiSection = "*=======================扩展界面UI";

    private static readonly CPropertyMetaDataItem EmptyPropItem = new(0, new List<CPropertyField>(), 0);

    /// <summary>当前语言列：0=英文 1=简体 2=繁体。</summary>
    public int LangIndex { get; set; } = 1;

    /// <summary>新建人物模板（new.dat 解析结果）。</summary>
    public CCharacter NewCharacter { get; } = new();

    /// <summary>装载过程中的警告信息（供上层日志显示）。</summary>
    public List<string> Warnings { get; } = new();

    // ---- MOD（1.09 文本表）覆盖表，由 MetaDatabase109 填充 ----
    public readonly Dictionary<uint, Item109Meta> MapItem109 = new();
    public readonly Dictionary<uint, Name109> MapUniqueName109 = new();
    public readonly Dictionary<uint, Name109> MapSetName109 = new();
    public readonly Dictionary<uint, int> MapUniqueLevelReq109 = new();
    public readonly Dictionary<uint, Name109> MapPropName109 = new();
    public readonly HashSet<uint> SetMissingItem109 = new();
    public readonly Dictionary<uint, uint> MapUniqueCode109 = new();
    public readonly List<SetGroup> SetGroups109 = new();
    public readonly Dictionary<uint, int> MapPieceToSet = new();
    public readonly Dictionary<uint, GemEntry109> MapRune109 = new();
    public readonly List<GemEntry109> ListRune109 = new();
    public readonly List<RunewordEntry109> Runewords109 = new();
    public List<short> PrefixReq109 = new();
    public List<short> SuffixReq109 = new();

    // ==================== 装载 ====================

    /// <summary>
    /// 从数据目录装载全部元数据。语言/物品/属性优先用目录里的 .dat（热加载），
    /// 没有 .dat 时回退程序内嵌资源（这里以传入的 fallback 目录再兜底）。
    /// </summary>
    public bool Load(string dataDir, bool loadOverrides = true)
    {
        if (!ReadLangRes(dataDir)) { Warnings.Add("语言表装载失败（缺少 language.dat）"); return false; }
        if (!ReadItemRes(dataDir)) { Warnings.Add("物品表装载失败（缺少 itemdata.dat）"); return false; }
        if (!ReadPropRes(dataDir)) { Warnings.Add("属性表装载失败（缺少 property.dat）"); return false; }
        if (loadOverrides)
            LoadModTables109(dataDir);
        GameContext.Meta = this;   // 新建人物模板含物品列表，解析前必须先注入元数据
        ReadNewChar(dataDir);
        return true;
    }

    // ---- 语言表 ----
    private bool ReadLangRes(string dataDir)
    {
        var decompressed = LoadDat(dataDir, "language.dat");
        if (decompressed == null) return false;

        // 剥 UTF-8 BOM，并按内嵌资源同款规则校验：首字节 '*'，其后 4 字节为 "LANG"
        var text = StripBomAndValidate(decompressed, "LANG");
        if (text == null) return false;

        var langs = new List<List<string>>();
        var bases = new List<uint>();
        uint baseOff = 0, idx = 0;

        using var reader = new StringReader(text);
        for (string line; (line = reader.ReadLine()) != null;)
        {
            if (line.Trim().Length == 0) continue;
            if (line[0] == '*')
            {
                baseOff = langs.Count == 0 ? 0u : (uint)langs[0].Count;
                idx = 0;
                // 文件末尾的「扩展界面 UI」补全段：只登记起始下标，不写入基线表。
                // 一旦写进去，基线会平白多出一节，其后全部节的索引都会整体挤错位。
                if (line.StartsWith(ExtUiSection))
                    _extUiBase = baseOff;
                else if (baseOff != 0)
                    bases.Add(baseOff);
                continue;
            }

            var tokens = SplitTab(line);
            if (tokens.Count == 0) continue;
            uint gidx = (uint)SafeAtoi(tokens[0]);
            var msgs = tokens.GetRange(1, tokens.Count - 1);

            if (gidx == 0) gidx = idx++;
            else idx = gidx + 1;
            gidx += baseOff;

            if (msgs.Count > langs.Count) { while (langs.Count < msgs.Count) langs.Add(new List<string>()); }
            for (var i = 0; i < msgs.Count; ++i)
            {
                var lang = langs[i];
                var msg = msgs[i];
                if (msg.Length > 2 && msg[0] == '"' && msg[^1] == '"') msg = msg.Substring(1, msg.Length - 2);
                msg = Unescape(msg);
                if (gidx < lang.Count)
                {
                    if (!string.IsNullOrEmpty(lang[(int)gidx]))
                        throw new D2ParseException("语言表：索引 " + gidx + " 重复出现，文件可能损坏。");
                    lang[(int)gidx] = msg;
                }
                else
                {
                    while (lang.Count < gidx) lang.Add(string.Empty);
                    lang.Add(msg);
                }
            }
        }

        // 尾部基线上界：存在补全段时取补全段的起点，保证原最后一节（符文之语）的大小不被撑大。
        if (langs.Count > 0)
            bases.Add(_extUiBase != uint.MaxValue ? _extUiBase : (uint)langs[0].Count);

        // 补齐：后列缺少的条目从前列逐级回填
        for (var i = 1; i < langs.Count; ++i)
        {
            var lang = langs[i];
            var prev = langs[i - 1];
            while (lang.Count < prev.Count) lang.Add(string.Empty);
            for (var j = 0; j < lang.Count; ++j)
                if (string.IsNullOrEmpty(lang[j])) lang[j] = prev[j];
        }

        bases.Reverse();
        bases.Add(0); // OTHER_MSG

        _saLanguage.Clear(); _saLanguage.AddRange(langs);
        _aLangBases.Clear(); _aLangBases.AddRange(bases);
        return true;
    }

    // ---- 物品表 ----
    private bool ReadItemRes(string dataDir)
    {
        var dec = LoadDat(dataDir, "itemdata.dat");
        if (dec == null) return false;
        var text = StripBomAndValidate(dec, "ITEM");
        if (text == null) return false;

        var sections = new List<List<CItemMetaData>>();
        var idMap = new Dictionary<uint, (int, int)>();
        var picOff = 0;

        using var reader = new StringReader(text);
        for (string raw; (raw = reader.ReadLine()) != null;)
        {
            var line = raw.TrimStart();
            if (line.Length == 0) continue;
            if (line.StartsWith("*ITEM")) continue;       // Magic
            if (line[0] == '*') { sections.Add(new List<CItemMetaData>()); continue; }

            var t = SplitTab(line);
            var p = new TokReader(t);
            var item = new CItemMetaData();
            var id = p.Str();
            var pic = p.Int();
            var nameIndex = p.Int();
            var range = p.Int();
            item.Equip = (byte)p.Int();
            item.Simple = p.Int() != 0;
            item.Normal = p.Int() != 0;
            item.White = p.Int() != 0;
            item.IsNew = p.Int() != 0;
            item.HasDef = p.Int() != 0;
            item.HasDur = p.Int() != 0;
            item.IsStacked = p.Int() != 0;
            item.HasMonsterID = p.Int() != 0;
            item.IsCharm = p.Int() != 0;
            item.SpellId = (uint)p.Int();
            item.IsUnique = p.Int() != 0;
            item.IsCraft = p.Int() != 0;
            item.IsGem = p.Int() != 0;
            item.Damage1Min = (uint)p.Int();
            item.Damage1Max = (uint)p.Int();
            item.Damage2Min = (uint)p.Int();
            item.Damage2Max = (uint)p.Int();
            item.iPadBits = (uint)p.Int();
            item.iPad = (byte)p.Int();

            if (id.Length != 3) return false;
            var id4 = id.PadRight(4, ' ').Substring(0, 4);
            for (var i = 0; i < 4; ++i) item.TypeName[i] = (byte)id4[i];

            if (pic < 0) picOff += pic;
            item.PicIndex = (ushort)(pic > 0 ? pic : (ushort)(idMap.Count + picOff));
            if (nameIndex == 0) item.NameIndex = (ushort)idMap.Count;
            else item.NameIndex = (ushort)nameIndex;
            item.Range = (byte)(range != 0 ? ((range / 10) << 4) + range % 10 : 0x11);

            if (sections.Count == 0) sections.Add(new List<CItemMetaData>());
            sections[^1].Add(item);
            idMap[item.TypeId] = (sections.Count - 1, sections[^1].Count - 1);
        }

        _itemMetaData.Clear(); _itemMetaData.AddRange(sections);
        _idToMetaData.Clear();
        foreach (var kv in idMap) _idToMetaData[kv.Key] = kv.Value;
        return true;
    }

    // ---- 属性表 ----
    private bool ReadPropRes(string dataDir)
    {
        var dec = LoadDat(dataDir, "property.dat");
        if (dec == null) return false;
        var text = StripBomAndValidate(dec, "PROP");
        if (text == null) return false;

        var props = new List<CPropertyMetaData>();
        using var reader = new StringReader(text);
        for (string raw; (raw = reader.ReadLine()) != null;)
        {
            // 对应 C++ trim()：只去前导空白，必须保留行尾的连续空 tab（它们是 min/max 的占位段），
            // 用 Trim() 两头砍会把占位 tab 删掉，导致最后一组真实字段被整组丢弃。
            var line = raw.TrimStart();
            if (line.Length == 0 || line[0] == '*') continue;
            // 属性表每行末尾带一长串空 tab，用于占位 min/max；必须保留尾部空段，
            // 否则最后一组真实字段会因提前越界被整组丢弃（对应 C++ getline('\t') 语义）。
            var t = SplitTabKeepEmpty(line);
            var p = new TokReader(t);
            var id = p.Int();
            var verMin = p.Int();
            var def = p.Int();
            if (id < 0) return false;

            // 严格对齐 C++：parse(bits)&&parse(base)&&parse(min)&&parse(max) 短路顺序读取。
            // 尾部空 tab 经 SafeAtoi 得 0 且仍成功，只有真正越过末段后下一次读取才失败终止；
            // 不能用对象初始化器把四次读取一次性求值，否则会把真实字段组一起丢弃。
            var fields = new List<CPropertyField>();
            for (;;)
            {
                var f = new CPropertyField();
                f.Bits = p.Int(); if (!p.LastOk) break;
                f.Base = p.Int(); if (!p.LastOk) break;
                f.Min  = p.Int(); if (!p.LastOk) break;
                f.Max  = p.Int(); if (!p.LastOk) break;
                fields.Add(f.Normalize());
            }

            while (props.Count <= id) props.Add(new CPropertyMetaData());
            props[id].AddData(new CPropertyMetaDataItem((uint)verMin, fields, (uint)def));
        }

        _propertyMetaData.Clear(); _propertyMetaData.AddRange(props);
        PropertyMetaData109.Inject(_propertyMetaData);
        LoadPropsOverride(_propertyMetaData, dataDir);
        return true;
    }

    // ---- 新建人物模板 ----
    private bool ReadNewChar(string dataDir)
    {
        var path = Path.Combine(dataDir, "new.dat");
        if (!File.Exists(path)) { Warnings.Add("缺少 new.dat，将没有新建人物模板"); return false; }
        var buf = File.ReadAllBytes(path);
        var bs = new BitReader(buf);
        NewCharacter.ReadData(bs);
        return true;
    }

    // ==================== IMetaProvider ====================

    public CItemMetaData ItemMetaData(uint typeId)
    {
        if (!_idToMetaData.TryGetValue(typeId, out var wh)) return null;
        if (wh.Section >= _itemMetaData.Count) return null;
        var s = _itemMetaData[wh.Section];
        if (wh.Index >= s.Count) return null;
        return s[wh.Index];
    }

    /// <summary>全部分类（对应原 theApp.ItemCatagories()：按 itemdata 分节顺序）。</summary>
    public IReadOnlyList<List<CItemMetaData>> ItemCatagories() => _itemMetaData;

    /// <summary>分类数量。</summary>
    public int ItemCatagoryCount() => _itemMetaData.Count;

    public CPropertyMetaDataItem PropertyMetaData(uint version, ushort id)
    {
        if (id >= _propertyMetaData.Count) return EmptyPropItem;
        return _propertyMetaData[id].FindData(version);
    }

    // ==================== 语言访问器 ====================

    private string String(uint index)
    {
        var lang = _saLanguage[LangIndex];
        if (index >= lang.Count) return string.Empty;
        return lang[(int)index] ?? string.Empty;
    }

    /// <summary>语言数量（对应原 theApp.LangCount）。</summary>
    public int LangCount() => _saLanguage.Count;

    /// <summary>语言标题（对应原 theApp.LangTitle，取该语言第 0 项）。</summary>
    public string LangTitle(uint index)
        => (index < _saLanguage.Count && _saLanguage[(int)index].Count > 0)
            ? (_saLanguage[(int)index][0] ?? string.Empty)
            : string.Empty;

    public uint SectionSize(LangSection section)
    {
        if (section <= LangSection.DUMMY_START || (int)section >= _aLangBases.Count) return 0;
        var a = _aLangBases[(int)section - 1];
        var b = _aLangBases[(int)section];
        return a >= b ? a - b : 0;
    }

    public uint SectionToIndex(LangSection section, uint index)
    {
        if (section <= LangSection.DUMMY_START || (int)section >= _aLangBases.Count) return 0;
        return (index < SectionSize(section) ? index : 0) + _aLangBases[(int)section];
    }

    public string Msg(uint index) => String(SectionToIndex(LangSection.OTHER_MSG, index));
    public string MenuPrompt(uint index) => String(SectionToIndex(LangSection.MENU_PROMPT, index));
    public string CharItemPopupMenu(uint index) => String(SectionToIndex(LangSection.CHAR_ITEM_POPUP_MENU, index));
    public string SystemMenu(uint index) => String(SectionToIndex(LangSection.SYSTEM_MENU, index));
    public string OtherUI(uint index) => String(SectionToIndex(LangSection.OTHER_UI, index));
    public string NewItemUI(uint index) => String(SectionToIndex(LangSection.NEW_ITEM_UI, index));
    public string FoundryUI(uint index) => String(SectionToIndex(LangSection.FOUNDRY_UI, index));
    public string ItemSuspendUI(uint index) => String(SectionToIndex(LangSection.ITEM_SUSPEND_UI, index));
    public string CharItemsUI(uint index) => String(SectionToIndex(LangSection.CHAR_ITEMS_UI, index));
    public string CharBasicInfoUI(uint index) => String(SectionToIndex(LangSection.CHAR_BASIC_INFO_UI, index));

    /// <summary>语言表末尾「扩展界面 UI」补全段的条目数（0 表示该段不存在）。</summary>
    public uint ExtUiSize
    {
        get
        {
            if (_extUiBase == uint.MaxValue || LangIndex < 0 || LangIndex >= _saLanguage.Count) return 0u;
            var n = _saLanguage[LangIndex].Count - (int)_extUiBase;
            return n > 0 ? (uint)n : 0u;
        }
    }

    /// <summary>扩展界面 UI 段第 index 条文本；语言表未提供时返回空串，由界面层兜底。</summary>
    public string ExtUi(uint index)
    {
        if (_extUiBase == uint.MaxValue || LangIndex < 0 || LangIndex >= _saLanguage.Count) return string.Empty;
        var lang = _saLanguage[LangIndex];
        var i = (int)_extUiBase + (int)index;
        return i >= 0 && i < lang.Count ? (lang[i] ?? string.Empty) : string.Empty;
    }
    public string MsgBoxInfo(uint index) => String(SectionToIndex(LangSection.MSG_BOX_INFO, index));
    public string MercenaryBarbarianName(uint index) => String(SectionToIndex(LangSection.MERCENARY_NAME_BAR, index));
    public string MercenarySorcerorName(uint index) => String(SectionToIndex(LangSection.MERCENARY_NAME_SOR, index));
    public string MercenaryMercName(uint index) => String(SectionToIndex(LangSection.MERCENARY_NAME_MERC, index));
    public string MercenaryScoutName(uint index) => String(SectionToIndex(LangSection.MERCENARY_NAME_SCOUT, index));
    public string MercenaryTypeName(uint index) => String(SectionToIndex(LangSection.MERCENARY_TYPE_NAME, index));
    public string ItemCatagoryName(uint index) => String(SectionToIndex(LangSection.ITEM_CATAGORY_NAME, index));
    public string ItemQualityName(uint index) => String(SectionToIndex(LangSection.ITEM_QUALITY_NAME, index));
    public string DifficultyName(uint index) => String(SectionToIndex(LangSection.DIFFICULTY_NAME, index));
    public string WayPointName(uint index) => String(SectionToIndex(LangSection.WAY_POINT_NAME, index));
    public string QuestName(uint index) => String(SectionToIndex(LangSection.QUEST_NAME, index));
    public string NormalSkillName(uint index) => String(SectionToIndex(LangSection.NORMAL_SKILL_NAME, index));
    public string TimeName(uint index) => String(SectionToIndex(LangSection.TIME_NAME, index));
    public string ClassName(uint index) => String(SectionToIndex(LangSection.CLASS_NAME, index));
    public string MonsterName(uint index) => String(SectionToIndex(LangSection.MONSTER_NAME, index));
    public string MagicPrefix(uint index) => String(SectionToIndex(LangSection.MAGIC_PREFIX, index));
    public string MagicSuffix(uint index) => String(SectionToIndex(LangSection.MAGIC_SUFFIX, index));
    public string RareCraftedName(uint index) => String(SectionToIndex(LangSection.RARE_CRAFTED_NAME, index));

    public string ClassSkillName(uint index, uint classId)
    {
        if (index >= CLASS_SKILL_NAME_SIZE || classId >= CLASS_NAME_SIZE) return string.Empty;
        return String(SectionToIndex(LangSection.CLASS_SKILL_NAME, classId * CLASS_SKILL_NAME_SIZE + index));
    }

    /// <summary>根据绝对技能索引得到技能名字与角色 id（对应原 ClassSkillName(UINT)），classId=-1 表示非职业技能。</summary>
    public (string Name, int ClassId) ClassSkillName(uint skillId)
    {
        if (skillId >= 6 && skillId < 156)
        {
            var s = skillId - 6;
            var cid = (int)(s / 30);
            var index = ClassSkillIndex[cid, (int)(s % 30)];
            return (ClassSkillName((uint)index, (uint)cid), cid);
        }
        if (skillId >= 221 && skillId < 281)
        {
            var s = skillId - 221;
            var cid = (int)(s / 30) + 5;
            var index = ClassSkillIndex[cid, (int)(s % 30)];
            return (ClassSkillName((uint)index, (uint)cid), cid);
        }
        var name = skillId < 1024 ? NormalSkillName(skillId) : string.Empty;
        if (string.IsNullOrEmpty(name)) name = NormalSkillName(1023);
        return (name, -1);
    }

    public string ClassSkillTabName(uint tab, uint classId)
    {
        if (tab >= CLASS_SKILL_TAB_SIZE || classId >= CLASS_NAME_SIZE) return string.Empty;
        return String(SectionToIndex(LangSection.CLASS_SKILL_TAB_NAME, classId * CLASS_SKILL_TAB_SIZE + tab));
    }

    /// <summary>物品名（简体下修正三档护身符错名）。</summary>
    public string ItemName(uint index)
    {
        var s = String(SectionToIndex(LangSection.ITEM_NAME, index));
        if (LangIndex == 1)
        {
            if (s == "小护符") s = "小护身符";
            else if (s == "大型护符") s = "大型护身符";
            else if (s == "超大型护符") s = "超大型护身符";
        }
        return s;
    }

    /// <summary>属性名（优先返回 propsnames109.txt 覆盖名）。</summary>
    public string PropertyName(ushort index)
    {
        if (MapPropName109.TryGetValue(index, out var n)) return PickLang109(n);
        return String(SectionToIndex(LangSection.PROPERTY_NAME, index));
    }

    public string PropertyName(uint index) => PropertyName((ushort)index);

    public string UniqueName(uint index)
    {
        if (MapUniqueName109.TryGetValue(index, out var n)) return PickLang109(n);
        if (index >= SectionSize(LangSection.UNIQUE_ITEM_NAME)) return string.Empty;
        return String(SectionToIndex(LangSection.UNIQUE_ITEM_NAME, index));
    }

    public string SetItemName(uint index)
    {
        if (MapSetName109.TryGetValue(index, out var n)) return PickLang109(n);
        if (index >= SectionSize(LangSection.SET_ITEM_NAME)) return string.Empty;
        return String(SectionToIndex(LangSection.SET_ITEM_NAME, index));
    }

    public string RuneWordName(uint index)
        => index < SectionSize(LangSection.RUNE_WORD_NAME)
            ? String(SectionToIndex(LangSection.RUNE_WORD_NAME, index))
            : string.Empty;

    public uint ItemQualityNameSize => SectionSize(LangSection.ITEM_QUALITY_NAME);
    public uint PropertyNameSize => SectionSize(LangSection.PROPERTY_NAME);
    public uint TimeNameSize => SectionSize(LangSection.TIME_NAME);
    public uint DifficultyNameSize => SectionSize(LangSection.DIFFICULTY_NAME);
    public uint MagicPrefixSize => SectionSize(LangSection.MAGIC_PREFIX);
    public uint MagicSuffixSize => SectionSize(LangSection.MAGIC_SUFFIX);
    public uint RareCraftedNameSize => SectionSize(LangSection.RARE_CRAFTED_NAME);
    public uint UniqueNameSize => SectionSize(LangSection.UNIQUE_ITEM_NAME);
    public uint SetItemNameSize => SectionSize(LangSection.SET_ITEM_NAME);

    /// <summary>暗金总数（含 MOD 覆盖表里行号超出内置段的新暗金）。</summary>
    public uint UniqueNameFullSize()
    {
        var n = SectionSize(LangSection.UNIQUE_ITEM_NAME);
        foreach (var kv in MapUniqueName109) if (kv.Key + 1 > n) n = kv.Key + 1;
        return n;
    }

    /// <summary>套装总数（含 MOD 覆盖表里行号超出内置段的新套装）。</summary>
    public uint SetItemNameFullSize()
    {
        var n = SectionSize(LangSection.SET_ITEM_NAME);
        foreach (var kv in MapSetName109) if (kv.Key + 1 > n) n = kv.Key + 1;
        return n;
    }

    public uint MonsterNameSize() => SectionSize(LangSection.MONSTER_NAME);

    /// <summary>暗金固定底材 code（uniqueitems.txt 的 code 列）；无映射返回 false。</summary>
    public bool UniqueBaseCode109(uint uid, out uint code)
    {
        if (MapUniqueCode109.TryGetValue(uid, out code)) return true;
        code = 0;
        return false;
    }

    /// <summary>三语名按当前语言取值：简体/繁体缺失时逐级回退英文。</summary>
    public string PickLang109(Name109 n)
    {
        var li = LangIndex >= 0 && LangIndex < 3 ? LangIndex : 1;
        if (!string.IsNullOrEmpty(n.V[li])) return n.V[li];
        if (li == 2 && !string.IsNullOrEmpty(n.V[1])) return n.V[1];
        return n.V[0];
    }

    // ---- MOD 覆盖查询 ----
    public bool UniqueLevelReq109(uint uid, out int req)
    {
        if (MapUniqueLevelReq109.TryGetValue(uid, out req)) return true;
        req = 0; return false;
    }

    public bool Item109MetaOf(uint code, out Item109Meta meta) => MapItem109.TryGetValue(code, out meta);

    public Item109Meta Item109MetaOf(uint code) => MapItem109.TryGetValue(code, out var m) ? m : null;

    public bool IsMissingItem109(uint code) => SetMissingItem109.Contains(code);

    // ==================== 文本工具 ====================

    /// <summary>读取 .dat（QuickLZ 压缩）并解压；文件不存在或解压失败返回 null。</summary>
    private static byte[] LoadDat(string dir, string name)
    {
        var path = Path.Combine(dir, name);
        if (!File.Exists(path)) return null;
        try { return QuickLZ.Decompress(File.ReadAllBytes(path)); }
        catch { return null; }
    }

    /// <summary>剥离 UTF-8 BOM 并校验前 4 字节 magic；不符返回 null。</summary>
    private static string StripBomAndValidate(byte[] data, string magic)
    {
        var off = 0;
        if (data.Length >= 3 && data[0] == 0xEF && data[1] == 0xBB && data[2] == 0xBF) off = 3;
        if (data.Length - off < 5) return null;
        var head = Encoding.ASCII.GetString(data, off + 1, 4);
        if (head != magic) return null;
        return Encoding.UTF8.GetString(data, off, data.Length - off);
    }

    /// <summary>按 '\t' 切分，复刻 C++ getline(…,'\t') 语义：末尾空字段会被丢弃。</summary>
    public static List<string> SplitTab(string s)
    {
        var res = new List<string>();
        var i = 0;
        // 去掉行尾的 \r
        while (s.Length > 0 && (s[^1] == '\r')) s = s.Substring(0, s.Length - 1);
        for (;;)
        {
            if (i >= s.Length) break;
            var j = s.IndexOf('\t', i);
            if (j < 0) { res.Add(s.Substring(i)); break; }
            res.Add(s.Substring(i, j - i));
            i = j + 1;
        }
        return res;
    }

    /// <summary>按 '\t' 切分并保留所有空段（含末尾连续空段）。对应 C++ 用 getline('\t')
    /// 逐个读取——尾部空 tab 会产生空 token（解析为 0），只有真正越过末段后下一次读取才失败。
    /// property.dat 的属性行依赖这些尾部空 tab 占位 min/max，不能像 SplitTab 那样丢弃。</summary>
    public static List<string> SplitTabKeepEmpty(string s)
    {
        var res = new List<string>();
        while (s.Length > 0 && s[^1] == '\r') s = s.Substring(0, s.Length - 1);
        var start = 0;
        for (var i = 0; i < s.Length; ++i)
        {
            if (s[i] != '\t') continue;
            res.Add(s.Substring(start, i - start));
            start = i + 1;
        }
        res.Add(s.Substring(start)); // 最后一个 tab 之后（含空串）
        return res;
    }

    /// <summary>转义还原：\\ → '\'，\n → 换行。</summary>
    public static string Unescape(string str)
    {
        if (str.IndexOf('\\') < 0) return str;
        var sb = new StringBuilder(str.Length);
        for (var p = 0; p < str.Length;)
        {
            var i = str.IndexOf('\\', p);
            if (i < 0) { sb.Append(str, p, str.Length - p); break; }
            sb.Append(str, p, i - p);
            var q = i + 1;
            if (q < str.Length)
            {
                var c = str[q];
                if (c == 'n') { sb.Append('\n'); p = q + 1; continue; }
                if (c == '\\') { sb.Append('\\'); p = q + 1; continue; }
            }
            sb.Append('\\');
            p = i + 1;
        }
        return sb.ToString();
    }

    /// <summary>宽松整数解析：取开头的可选符号与数字，失败返回 0（对应 safeAtoi109）。</summary>
    public static int SafeAtoi(string s)
    {
        if (string.IsNullOrEmpty(s)) return 0;
        var i = 0;
        // 对齐 MFC safeAtoi109 的空白字符集（空格/制表/回车/换行/纵向制表/换页）。
        while (i < s.Length && (s[i] == ' ' || s[i] == '\t' || s[i] == '\r'
            || s[i] == '\n' || s[i] == '\v' || s[i] == '\f')) ++i;
        var sign = 1;
        if (i < s.Length && (s[i] == '+' || s[i] == '-')) { if (s[i] == '-') sign = -1; ++i; }
        // 对齐 MFC：识别 0x / 0X 前缀，按十六进制解析。属性表版本列含 "0x63" 这类值，
        // 若不识别会读成 0，导致同 ID 的版本行排序/命中错乱、位流错位。
        var @base = 10;
        if (i + 1 < s.Length && s[i] == '0' && (s[i + 1] == 'x' || s[i + 1] == 'X'))
        { @base = 16; i += 2; }
        long v = 0;
        var any = false;
        while (i < s.Length)
        {
            int d;
            if (s[i] >= '0' && s[i] <= '9') d = s[i] - '0';
            else if (@base == 16 && s[i] >= 'a' && s[i] <= 'f') d = s[i] - 'a' + 10;
            else if (@base == 16 && s[i] >= 'A' && s[i] <= 'F') d = s[i] - 'A' + 10;
            else break; // 容忍尾部非数字（如行尾 \r），与 std::stoi / safeAtoi109 行为一致
            v = v * @base + d;
            any = true;
            ++i;
        }
        return any ? (int)(sign * v) : 0;
    }

    /// <summary>物品表/属性表的逐字段读取游标（模拟 istringstream + getline('\t')）。</summary>
    private sealed class TokReader
    {
        private readonly List<string> _t;
        private int _i;
        public bool LastOk { get; private set; } = true;
        public TokReader(List<string> t) { _t = t; }

        public string Str()
        {
            LastOk = _i < _t.Count;
            return LastOk ? _t[_i++] : string.Empty;
        }

        public int Int()
        {
            LastOk = _i < _t.Count;
            return LastOk ? SafeAtoi(_t[_i++]) : 0;
        }
    }
}
