using System;
using System.Collections.Generic;
using System.Linq;

namespace D2Save.Core;

/// <summary>
/// 游戏元数据访问接口，对应原工程里全局单例 ::theApp 的物品/属性表查询能力。
/// Core 层不依赖具体实现，由宿主（WPF 应用）注入。
/// </summary>
public interface IMetaProvider
{
    /// <summary>按 4 字节类型代码查物品元数据；找不到返回 null。</summary>
    CItemMetaData ItemMetaData(uint typeId);

    /// <summary>按版本与属性 ID 查命中的属性元数据行；无命中返回位宽 0 的兜底项（不返回 null）。</summary>
    CPropertyMetaDataItem PropertyMetaData(uint version, ushort id);

    /// <summary>属性 ID 的显示名（用于错误链日志）。</summary>
    string PropertyName(ushort id);
}

/// <summary>全局元数据上下文（相当于原工程的 ::theApp）。</summary>
public static class GameContext
{
    public static IMetaProvider Meta { get; set; }
}

/// <summary>物品代码的 Huffman 编解码树，对应原工程 HuffmanTree。</summary>
public sealed class HuffmanTree
{
    private sealed class Node
    {
        public Node Left;
        public Node Right;
        public byte Data;
    }

    /// <summary>
    /// D2R 物品代码 Huffman 树扁平化编码（内部=1、叶子=ASCII、空=0，叶子后跟两个空子）。
    /// 序列顺序与 d07riv/dschu012 权威解码树一致：先 bit=0 子树(Left)，再 bit=1 子树(Right)。
    /// 旧表在 j 节点多了一个空内部节点，使右下半树 r/l/a/i/o 与 0/1/4 码字错位。
    public static readonly byte[] Table =
    {
        1,1,1,1,1,119,0,0,117,0,0,1,1,56,0,0,
        1,121,0,0,1,53,0,0,1,106,0,0,0,104,0,0,
        1,115,0,0,1,1,50,0,0,110,0,0,120,0,0,1,
        1,1,99,0,0,1,107,0,0,102,0,0,98,0,0,1,
        1,116,0,0,109,0,0,1,57,0,0,55,0,0,1,32,
        0,0,1,1,1,1,101,0,0,100,0,0,112,0,0,1,
        103,0,0,1,1,1,122,0,0,113,0,0,51,0,0,1,
        118,0,0,54,0,0,1,1,114,0,0,108,0,0,1,97,
        0,0,1,1,49,0,0,1,52,0,0,48,0,0,1,105,
        0,0,111,0,0
    };

    private readonly Node _root;
    private readonly Dictionary<byte, (uint Code, int Bits)> _codes = new();

    /// <summary>
    /// 读取时的比特→子树映射开关。原工程源码写作 b?right:left（与写入的 codes 表不互逆，
    /// 仅 D2R 的霍夫曼代码用到）。经真实存档实测若与游戏解码不符，可置 true 切换。
    /// </summary>
    public static bool FlipRead = false;

    public HuffmanTree(byte[] table)
    {
        var index = 0;
        _root = Construct(table, ref index, 0, 0);
    }

    private Node Construct(byte[] table, ref int index, int bits, uint code)
    {
        if (index >= table.Length) return null;
        var c = table[index++];
        if (c == 0) return null;
        var node = new Node();
        if (c > 1)
        {
            node.Data = c;
            _codes[c] = (code, bits);
        }
        // 编码必须与 ReadData 的选边严格互逆：ReadData 中 bit=1 走 Right、bit=0 走 Left，
        // 且 WriteBits 按低位先写。因此路径上 Right 这一位为 1（加 1<<bits），Left 为 0。
        node.Left = Construct(table, ref index, bits + 1, code);
        node.Right = Construct(table, ref index, bits + 1, code + (1u << bits));
        return node;
    }

    public byte ReadData(BitReader bs)
    {
        var node = _root;
        while (bs.Good)
        {
            if (node == null) return 0;
            if (node.Data != 0) return node.Data;
            var b = bs.ReadBits(1) != 0;
            node = (b ^ FlipRead) ? node.Right : node.Left;
        }
        return 0;
    }

    public void WriteData(BitWriter bs, byte ch)
    {
        if (_codes.TryGetValue(ch, out var v)) bs.WriteBits(v.Code, v.Bits);
    }
}

/// <summary>共享 Huffman 树实例。</summary>
public static class HuffmanShared
{
    public static readonly HuffmanTree Tree = new(HuffmanTree.Table);
}

// ===== 物品子结构 =====

/// <summary>耳朵（PvP 战利品），对应 CEar。</summary>
public sealed class CEar
{
    public byte EarClass;      // 3 bits
    public byte EarLevel = 1;  // 7 bits
    public string EarName = ""; // 变长 UTF8 字符串

    public void ReadData(BitReader bs, uint version)
    {
        EarClass = (byte)bs.ReadBits(3);
        EarLevel = (byte)bs.ReadBits(7);
        var b = D2Version.IsPtr24AndAbove(version) ? 8 : 7;
        var buf = new byte[0x40];
        for (var i = 0; i < buf.Length; ++i)
        {
            buf[i] = (byte)bs.ReadBits(b);
            if (!bs.Good || buf[i] == 0) break;
        }
        EarName = D2Encoding.DecodeCharName(buf);
    }

    public void WriteData(BitWriter bs, uint version)
    {
        bs.WriteBits(EarClass, 3);
        bs.WriteBits(EarLevel, 7);
        var buf = D2Encoding.EncodeCharName(EarName);
        var isPtr24 = D2Version.IsPtr24AndAbove(version);
        var b = isPtr24 ? 8 : 7;
        var len = isPtr24 ? 60 : 15;
        for (var i = 0; i < buf.Length && i < len; ++i)
        {
            var c = buf[i];
            bs.WriteBits(c, b);
            if (!bs.Good || c == 0) break;
        }
        bs.WriteBits(0, b);
    }
}

/// <summary>长名字（稀有/合成物品的前后缀），对应 CLongName。</summary>
public sealed class CLongName
{
    public byte Name1;
    public byte Name2;
    public bool Pref1;
    public ushort Pref1Value;
    public bool Suff1;
    public ushort Suff1Value;
    public bool Pref2;
    public ushort Pref2Value;
    public bool Suff2;
    public ushort Suff2Value;
    public bool Pref3;
    public ushort Pref3Value;
    public bool Suff3;
    public ushort Suff3Value;

    public void ReadData(BitReader bs)
    {
        Name1 = (byte)bs.ReadBits(8);
        Name2 = (byte)bs.ReadBits(8);
        Pref1 = bs.ReadBool(); if (Pref1) Pref1Value = (ushort)bs.ReadBits(11);
        Suff1 = bs.ReadBool(); if (Suff1) Suff1Value = (ushort)bs.ReadBits(11);
        Pref2 = bs.ReadBool(); if (Pref2) Pref2Value = (ushort)bs.ReadBits(11);
        Suff2 = bs.ReadBool(); if (Suff2) Suff2Value = (ushort)bs.ReadBits(11);
        Pref3 = bs.ReadBool(); if (Pref3) Pref3Value = (ushort)bs.ReadBits(11);
        Suff3 = bs.ReadBool(); if (Suff3) Suff3Value = (ushort)bs.ReadBits(11);
    }

    public void WriteData(BitWriter bs)
    {
        bs.WriteBits(Name1, 8);
        bs.WriteBits(Name2, 8);
        bs.WriteBool(Pref1); if (Pref1) bs.WriteBits(Pref1Value, 11);
        bs.WriteBool(Suff1); if (Suff1) bs.WriteBits(Suff1Value, 11);
        bs.WriteBool(Pref2); if (Pref2) bs.WriteBits(Pref2Value, 11);
        bs.WriteBool(Suff2); if (Suff2) bs.WriteBits(Suff2Value, 11);
        bs.WriteBool(Pref3); if (Pref3) bs.WriteBits(Pref3Value, 11);
        bs.WriteBool(Suff3); if (Suff3) bs.WriteBits(Suff3Value, 11);
    }
}

/// <summary>金币数量域，对应 CGoldQuantity。</summary>
public sealed class CGoldQuantity
{
    public bool NotGold;
    public ushort Quantity;

    public void ReadData(BitReader bs)
    {
        NotGold = bs.ReadBool();
        Quantity = (ushort)bs.ReadBits(12);
    }

    public void WriteData(BitWriter bs)
    {
        bs.WriteBool(NotGold);
        bs.WriteBits(Quantity, 12);
    }
}

/// <summary>物品属性列表，对应 CPropertyList。</summary>
public sealed class CPropertyList
{
    public readonly List<(ushort Id, uint Value)> Properties = new();
    public ushort EndFlag;
    private uint _dwVersion;

    /// <summary>
    /// 该列表是按哪个存档版本读出（或在此版本下构造）的；写盘时据此判断是否需要把值从
    /// 旧版本的 SaveAdd 偏置归一到目标版本。锻造台新建的列表必须显式设为当前存档版本，
    /// 否则会被误按版本 0 归一、数值错位。
    /// </summary>
    public uint DwVersion
    {
        get => _dwVersion;
        set => _dwVersion = value;
    }

    public void ReadData(BitReader bs, uint version)
    {
        _dwVersion = version;
        EndFlag = (ushort)bs.ReadBits(9);
        while (bs.Good && EndFlag < 0x1FF)
        {
            int b;
            try
            {
                b = GameContext.Meta.PropertyMetaData(version, EndFlag).Bits;
            }
            catch (D2ParseException)
            {
                if (EndFlag >= 317)
                    throw new UnknownItemException { TypeId = 0 };
                throw new D2ParseException(
                    $"属性流错位 @ 字节 {bs.BytePos}：读到非法属性ID {EndFlag}。\r\n" +
                    "→ 链中越靠后的属性嫌疑越大：其中一行位宽配错，消耗的位数不对，其后全部错位。");
            }
            if (b == 0)
            {
                throw new UnknownItemException { TypeId = 0 };
            }
            if (b > 0)
            {
                var val = bs.ReadBits(b);
                Properties.Add((EndFlag, val));
            }
            EndFlag = (ushort)bs.ReadBits(9);
        }
    }

    public void WriteData(BitWriter bs, uint version)
    {
        foreach (var p in Properties)
        {
            var item = GameContext.Meta.PropertyMetaData(version, p.Id);
            var b = item.Bits;
            if (b > 0)
            {
                var value = p.Value;
                if (version != _dwVersion)
                {
                    var oldItem = GameContext.Meta.PropertyMetaData(_dwVersion, p.Id);
                    if (!ReferenceEquals(item, oldItem))
                    {
                        var v = oldItem.Parse(value);
                        item.Normalise(v);
                        value = item.GetValue(v).Value;
                    }
                }
                bs.WriteBits(p.Id, 9);
                bs.WriteBits(value, b);
            }
        }
        bs.WriteBits(0x1FF, 9);
    }

    /// <summary>属性列表里的额外孔数。</summary>
    public int ExtSockets()
    {
        var r = 0;
        foreach (var p in Properties)
            if (p.Id == 194) r += (int)p.Value;
        return r;
    }

    public bool IsIndestructible()
    {
        foreach (var p in Properties)
            if (p.Id == 152 && p.Value != 0) return true;
        return false;
    }
}

/// <summary>扩展物品信息，对应 CExtItemInfo。</summary>
public sealed class CExtItemInfo
{
    public byte NGems;       // 3 bits
    public uint Guid;        // 32 bits
    public byte DropLevel = 99; // 7 bits
    public byte Quality = 2; // 4 bits
    public bool VarGfx;
    public byte VarGfxIndex; // 3 bits
    public bool ClassFlag;
    public ushort ClassValue; // 11 bits
    public byte LoQual;       // 3 bits（quality==1）
    public ushort Charm;      // 12 bits（quality==2 且 charm）
    public byte HiQual;       // 3 bits（quality==3）
    public ushort Prefix;     // 11 bits（quality==4）
    public ushort Suffix;     // 11 bits（quality==4）
    public ushort SetId;      // 12 bits（quality==5）
    public CLongName RareName;  // quality==6
    public ushort UniId;      // 12 bits（quality==7）
    public CLongName CraftName; // quality==8
    public ushort Rune;       // 16 bits（runeWord）
    public byte[] PersonName; // 每人名字符 7/8 bits，以 0x00 结束（最多 16 字节）
    public ushort MonsterId;  // 10 bits
    public byte SpellId;      // 5 bits

    public bool IsSet => Quality == 5;
    public int RuneWordId => Rune & 0xFFF;
    public int Gems => NGems;

    public CExtItemInfo() { }

    public CExtItemInfo(CItemMetaData meta)
    {
        if (meta != null)
        {
            Guid = D2Random.NextUInt();
            if (meta.HasMonsterID) MonsterId = 0;
            if (meta.IsCharm) Charm = 0;
            if (meta.SpellId > 0) SpellId = (byte)(meta.SpellId - 1);
        }
    }

    public void ReadData(BitReader bs, uint version, bool isCharm, bool runeWord, bool personalized, bool hasMonsterId, bool hasSpellId)
    {
        NGems = (byte)bs.ReadBits(3);
        Guid = bs.ReadBits(32);
        DropLevel = (byte)bs.ReadBits(7);
        Quality = (byte)bs.ReadBits(4);
        VarGfx = bs.ReadBool();
        if (VarGfx) VarGfxIndex = (byte)bs.ReadBits(3);
        ClassFlag = bs.ReadBool();
        if (ClassFlag) ClassValue = (ushort)bs.ReadBits(11);
        switch (Quality)
        {
            case 1: LoQual = (byte)bs.ReadBits(3); break;
            case 2: if (isCharm) Charm = (ushort)bs.ReadBits(12); break;
            case 3: HiQual = (byte)bs.ReadBits(3); break;
            case 4: Prefix = (ushort)bs.ReadBits(11); Suffix = (ushort)bs.ReadBits(11); break;
            case 5: SetId = (ushort)bs.ReadBits(12); break;
            case 6: RareName = new CLongName(); RareName.ReadData(bs); break;
            case 7: UniId = (ushort)bs.ReadBits(12); break;
            case 8: CraftName = new CLongName(); CraftName.ReadData(bs); break;
            default: throw new D2ParseException($"无效的物品质量 {Quality}。");
        }
        if (runeWord) Rune = (ushort)bs.ReadBits(16);
        if (personalized)
        {
            var b = D2Version.IsPtr24AndAbove(version) ? 8 : 7;
            var buf = new byte[16];
            for (var i = 0; i < buf.Length; ++i)
            {
                buf[i] = (byte)bs.ReadBits(b);
                if (!bs.Good || buf[i] == 0) break;
            }
            PersonName = buf;
        }
        if (hasMonsterId) MonsterId = (ushort)bs.ReadBits(10);
        else if (hasSpellId) SpellId = (byte)bs.ReadBits(5);
    }

    public void WriteData(BitWriter bs, uint version, bool isCharm, bool runeWord, bool personalized, bool hasMonsterId, bool hasSpellId)
    {
        bs.WriteBits(NGems, 3);
        bs.WriteBits(Guid, 32);
        bs.WriteBits(DropLevel, 7);
        bs.WriteBits(Quality, 4);
        bs.WriteBool(VarGfx);
        if (VarGfx) bs.WriteBits(VarGfxIndex, 3);
        bs.WriteBool(ClassFlag);
        if (ClassFlag) bs.WriteBits(ClassValue, 11);
        switch (Quality)
        {
            case 1: bs.WriteBits(LoQual, 3); break;
            case 2: if (isCharm) bs.WriteBits(Charm, 12); break;
            case 3: bs.WriteBits(HiQual, 3); break;
            case 4: bs.WriteBits(Prefix, 11); bs.WriteBits(Suffix, 11); break;
            case 5: bs.WriteBits(SetId, 12); break;
            case 6: RareName?.WriteData(bs); break;
            case 7: bs.WriteBits(UniId, 12); break;
            case 8: CraftName?.WriteData(bs); break;
        }
        if (runeWord) bs.WriteBits(Rune, 16);
        if (personalized && PersonName != null)
            foreach (var c in PersonName)
            {
                bs.WriteBits(c, D2Version.IsPtr24AndAbove(version) ? 8 : 7);
                if (!bs.Good || c == 0) break;
            }
        if (hasMonsterId) bs.WriteBits(MonsterId, 10);
        else if (hasSpellId) bs.WriteBits(SpellId, 5);
    }
}

/// <summary>类型特定信息（防御/耐久/孔/数量/属性），对应 CTypeSpecificInfo。</summary>
public sealed class CTypeSpecificInfo
{
    public const int MaxSockets = 7;

    public ushort Defence;       // 10/11 bits，实际值+10
    public ushort MaxDurability; // 8 bits
    public ushort CurDur;        // 8/9 bits
    public bool HasDurability;   // 耐久字段是否真实存在（对应 MFC MayExist<iMaxDurability>.exist()）；无耐久物品为 false
    public byte Socket;          // 4 bits
    public ushort Quantity;      // 9 bits
    public bool[] HasSetPropList = Array.Empty<bool>(); // 5 bits
    public CPropertyList PropertyList = new();
    public readonly CPropertyList[] SetProperty = new CPropertyList[5];
    public CPropertyList RuneWordPropertyList;

    public CTypeSpecificInfo() { }

    public CTypeSpecificInfo(CItemMetaData meta)
    {
        if (meta != null)
        {
            if (meta.HasDef) Defence = 0;
            // 对齐 MFC：新建有耐久物品时 iMaxDurability.ensure(10)、iCurDur.ensure(10)，
            // 默认 10 点耐久而非 0，否则铸造台会误勾“无法破坏”。
            if (meta.HasDur) { HasDurability = true; MaxDurability = 10; CurDur = 10; }
            if (meta.IsStacked) Quantity = 0;
        }
    }

    public void ReadData(BitReader bs, uint version, bool hasDef, bool hasDur, bool socketed, bool isStacked, bool isSet, bool runeWord)
    {
        if (hasDef) Defence = (ushort)bs.ReadBits(version < 0x60 ? 10 : 11);
        if (hasDur)
        {
            HasDurability = true;
            MaxDurability = (ushort)bs.ReadBits(8);
            if (MaxDurability != 0) CurDur = (ushort)bs.ReadBits(version < 0x60 ? 8 : 9);
        }
        if (socketed)
        {
            Socket = (byte)bs.ReadBits(4);
            if (Socket < 1) Socket = 1;
        }
        if (isStacked) Quantity = (ushort)bs.ReadBits(9);
        if (isSet)
        {
            HasSetPropList = new bool[5];
            for (var i = 0; i < HasSetPropList.Length; ++i)
                if (bs.Good) HasSetPropList[i] = bs.ReadBool();
        }
        PropertyList.ReadData(bs, version);
        if (isSet)
            for (var i = 0; bs.Good && i < HasSetPropList.Length; ++i)
                if (HasSetPropList[i])
                {
                    SetProperty[i] = new CPropertyList();
                    SetProperty[i].ReadData(bs, version);
                }
        if (runeWord)
        {
            RuneWordPropertyList = new CPropertyList();
            RuneWordPropertyList.ReadData(bs, version);
        }
    }

    public void WriteData(BitWriter bs, uint version, bool hasDef, bool hasDur, bool socketed, bool isStacked, bool isSet, bool runeWord)
    {
        if (hasDef) bs.WriteBits(Defence, version < 0x60 ? 10 : 11);
        if (hasDur)
        {
            bs.WriteBits(MaxDurability, 8);
            if (MaxDurability != 0) bs.WriteBits(CurDur, version < 0x60 ? 8 : 9);
        }
        if (socketed) bs.WriteBits(Socket, 4);
        if (isStacked) bs.WriteBits(Quantity, 9);
        if (isSet)
            foreach (var b in HasSetPropList)
                if (bs.Good) bs.WriteBool(b);
        PropertyList.WriteData(bs, version);
        if (isSet)
            for (var i = 0; bs.Good && i < HasSetPropList.Length; ++i)
                if (HasSetPropList[i]) SetProperty[i]?.WriteData(bs, version);
        if (runeWord) RuneWordPropertyList?.WriteData(bs, version);
    }

    public (int Base, int Ext) Sockets()
    {
        var b = Math.Min(MaxSockets, (int)Socket);
        var e = PropertyList.ExtSockets();
        foreach (var p in SetProperty) if (p != null) e += p.ExtSockets();
        if (RuneWordPropertyList != null) e += RuneWordPropertyList.ExtSockets();
        e = Math.Min(MaxSockets - b, e);
        return (b, e);
    }

    public int TotalSockets() { var s = Sockets(); return s.Base + s.Ext; }

    /// <summary>总防御值的显示值：存档里存的是实际值 + 10，读 UI 时减回 10（对应原 CTypeSpecificInfo::GetDefence）。</summary>
    public int GetDefence() => Defence - 10;

    /// <summary>把实际防御值写回存档（+ 10 偏置，对应原 CTypeSpecificInfo::SetDefence）。</summary>
    public void SetDefence(int def) => Defence = (ushort)(def + 10);

    public bool IsIndestructible()
    {
        // 对齐 MFC：只有“耐久字段存在且最大耐久为 0”才算无法破坏；
        // 无耐久物品（如戒指、护符）字段不存在，不得判定为无法破坏。
        if ((HasDurability && MaxDurability == 0) || PropertyList.IsIndestructible()) return true;
        foreach (var p in SetProperty) if (p != null && p.IsIndestructible()) return true;
        if (RuneWordPropertyList != null && RuneWordPropertyList.IsIndestructible()) return true;
        return false;
    }
}

/// <summary>物品信息，对应 CItemInfo。</summary>
public sealed class CItemInfo
{
    public byte[] TypeName = new byte[4]; // bit 76-107
    public CExtItemInfo ExtItemInfo;
    public CGoldQuantity Gold;
    public bool HasRand;
    public uint[] TimeStampFlag; // 4×32 bits
    public CTypeSpecificInfo TypeSpecificInfo;
    public byte Pad;

    public uint TypeId
    {
        get => (uint)(TypeName[0] | (TypeName[1] << 8) | (TypeName[2] << 16) | (TypeName[3] << 24));
        set
        {
            TypeName[0] = (byte)value;
            TypeName[1] = (byte)(value >> 8);
            TypeName[2] = (byte)(value >> 16);
            TypeName[3] = (byte)(value >> 24);
        }
    }

    public CItemInfo() { }

    public CItemInfo(CItemMetaData meta)
    {
        if (meta != null)
        {
            TypeId = meta.TypeId;
            if (IsGold()) Gold = new CGoldQuantity();
            if (!meta.Simple) { ExtItemInfo = new CExtItemInfo(meta); TypeSpecificInfo = new CTypeSpecificInfo(meta); }
            Pad = meta.iPad;
        }
    }

    public bool IsGold() => TypeName[0] == (byte)'g' && TypeName[1] == (byte)'l' && TypeName[2] == (byte)'d' && TypeName[3] == (byte)' ';
    public bool IsBox() => TypeName[0] == (byte)'b' && TypeName[1] == (byte)'o' && TypeName[2] == (byte)'x' && TypeName[3] == (byte)' ';
    public bool IsSet() => ExtItemInfo != null && ExtItemInfo.IsSet;
    public int RuneWordId => ExtItemInfo?.RuneWordId ?? 0;
    public int Gems => ExtItemInfo?.Gems ?? 0;
    public int Sockets => TypeSpecificInfo?.TotalSockets() ?? 0;

    public bool IsNameValid()
    {
        foreach (var c in TypeName)
        {
            var ch = (char)c;
            if (ch != ' ' && !char.IsLetterOrDigit(ch)) return false;
        }
        return true;
    }

    public CItemMetaData ReadData(BitReader bs, uint version, bool simple, bool runeWord, bool personalized, bool socketed)
    {
        var isD2R = D2Version.IsD2R(version);
        for (var i = 0; i < 4; ++i)
            TypeName[i] = isD2R ? HuffmanShared.Tree.ReadData(bs) : (byte)bs.ReadBits(8);

        var meta = GameContext.Meta.ItemMetaData(TypeId);
        if (meta == null)
        {
            if (!IsNameValid())
                throw new D2ParseException($"物品数据已错位（非法物品代码）@ 字节 {bs.BytePos}。");
            throw new UnknownItemException { TypeId = TypeId };
        }
        if (!simple)
        {
            ExtItemInfo = new CExtItemInfo();
            ExtItemInfo.ReadData(bs, version, meta.IsCharm, runeWord, personalized, meta.HasMonsterID, meta.SpellId > 0);
        }
        if (IsGold())
        {
            Gold = new CGoldQuantity();
            Gold.ReadData(bs);
        }
        HasRand = bs.ReadBool();
        if (!simple)
        {
            if (HasRand)
            {
                TimeStampFlag = new uint[4];
                for (var i = 0; i < 4; ++i)
                    if (bs.Good) TimeStampFlag[i] = bs.ReadBits(32);
            }
            TypeSpecificInfo = new CTypeSpecificInfo();
            TypeSpecificInfo.ReadData(bs, version, meta.HasDef, meta.HasDur, socketed, meta.IsStacked, ExtItemInfo.IsSet, runeWord);
        }
        else if (isD2R && meta.iPadBits > 0)
        {
            Pad = (byte)bs.ReadBits((int)meta.iPadBits);
        }
        return meta;
    }

    public void WriteData(BitWriter bs, CItemMetaData itemData, uint version, bool simple, bool runeWord, bool personalized, bool socketed)
    {
        var isD2R = D2Version.IsD2R(version);
        foreach (var b in TypeName)
        {
            if (isD2R) HuffmanShared.Tree.WriteData(bs, b);
            else bs.WriteBits(b, 8);
        }
        if (!simple)
            ExtItemInfo.WriteData(bs, version, itemData.IsCharm, runeWord, personalized, itemData.HasMonsterID, itemData.SpellId > 0);
        if (IsGold()) Gold.WriteData(bs);
        bs.WriteBool(HasRand);
        if (HasRand && TimeStampFlag != null)
            foreach (var i in TimeStampFlag)
                if (bs.Good) bs.WriteBits(i, 32);
        if (!simple)
            TypeSpecificInfo.WriteData(bs, version, itemData.HasDef, itemData.HasDur, socketed, itemData.IsStacked, ExtItemInfo.IsSet, runeWord);
        else if (isD2R && itemData.iPadBits > 0)
            bs.WriteBits(Pad, (int)itemData.iPadBits);
    }
}

/// <summary>单件物品，对应 CD2Item。</summary>
public sealed class CD2Item
{
    public static readonly CItemMetaData EmptyMeta = new();

    public uint DwVersion;
    public ushort Majic = 0x4D4A;
    public bool Quest;
    public byte Unknown01;
    public bool Identified = true;
    public byte Unknown02;
    public bool Disabled;
    public byte Unknown10;
    public bool Socketed;
    public bool Unknown03;
    public bool IsNew;
    public bool BadEquipped;
    public bool Unknown04;
    public bool Ear;
    public bool Newbie;
    public byte Unknown05;
    public bool Simple = true;
    public bool Ethereal;
    public bool Unknown06 = true;
    public bool Personalized;
    public bool Unknown07;
    public bool RuneWord;
    public byte Unknown08;
    public ushort WVersion = 101;
    public byte Unknown09 = 0xA0;
    public byte Location;
    public byte Position;
    public byte Column;
    public byte Row;
    public byte StoredIn = 1;
    public CEar EarData;
    public CItemInfo ItemInfo;
    public List<CD2Item> GemItems = new();

    public List<byte> UnknownItem = new(); // 未知物品：类型代码之后的原始位序列（0/1）
    public CItemMetaData ItemData;

    public bool IsUnknown => UnknownItem.Count > 0;
    public bool IsReadable => ItemData != null;
    public bool IsEditable => !IsUnknown && IsReadable;

    /// <summary>
    /// 把底材切换成指定物品 code（对应 CD2Item::SwitchBaseType）。
    /// 必须同时重绑 ItemData、同步 Simple/IsNew 与类型名，否则会按旧底材的位结构写盘。
    /// 目标 code 不在物品库时返回 false（调用方放弃切换、保留原底材）。
    /// </summary>
    public bool SwitchBaseType(uint newType)
    {
        if (newType == 0) return false;
        var meta = GameContext.Meta?.ItemMetaData(newType);
        if (meta == null) return false;
        if (Ear) return false;
        ItemData = meta;
        Simple = meta.Simple;
        IsNew = meta.IsNew;
        if (ItemInfo == null) ItemInfo = new CItemInfo(meta);
        Array.Copy(meta.TypeName, ItemInfo.TypeName, meta.TypeName.Length);
        return true;
    }

    public CD2Item() { }

    public CD2Item(uint type)
    {
        if (type > 0)
        {
            ItemData = GameContext.Meta.ItemMetaData(type);
            if (ItemData != null)
            {
                IsNew = ItemData.IsNew;
                Simple = ItemData.Simple;
                if (type == 0x20726165) // "ear "
                {
                    Ear = true;
                    EarData = new CEar { EarName = "unknown" };
                }
                else
                {
                    ItemInfo = new CItemInfo(ItemData);
                }
            }
        }
    }

    public CItemMetaData MetaData => ItemData;

    public byte Quality()
    {
        if (IsUnknown) return 2;
        return !Ear && !Simple ? ItemInfo.ExtItemInfo.Quality : (ItemData.IsUnique ? (byte)7 : (byte)2);
    }

    public bool IsSet() => ItemInfo != null && ItemInfo.IsSet();
    public bool IsRuneWord() => RuneWord;
    public int GemCount() => ItemInfo?.Gems ?? 0;
    public bool IsBox() => ItemInfo != null && ItemInfo.IsBox();

    public int GemIndexMax()
    {
        var r = -1;
        foreach (var i in GemItems) r = Math.Max(r, i.Column);
        return r;
    }

    public void MarkUnknown(List<byte> bitsBlob)
    {
        UnknownItem = bitsBlob;
        ItemData = EmptyMeta;
        GemItems.Clear();
    }

    public void ReadData(BitReader bs, uint version)
    {
        var raw = bs.Data;
        var isD2R = D2Version.IsD2R(version);
        if (isD2R)
        {
            // D2R（狱火重生，0x61+）物品头不写 "JM" 魔数，也不写每件物品的版本 DWORD：
            // 列表头之后直接是 23 位标志位。版本统一取文件头版本。
            Majic = 0x4D4A;
            DwVersion = version;
        }
        else
        {
            Majic = bs.ReadU16();
            if (Majic != 0x4D4A)
            {
                if (version != 0)
                    throw new D2ParseException($"物品起始标志错误（应为 JM）@ 字节 {bs.BytePos - 2}：它前面的某件物品属性位宽配置有误。");
                bs.SeekBack(2);
                Majic = 0x4D4A;
            }
            DwVersion = bs.ReadU32();
            if (!D2Version.IsValidVersion(DwVersion))
            {
                bs.SeekBack(4);
                DwVersion = version;
            }
        }
        Quest = bs.ReadBool();
        Unknown01 = (byte)bs.ReadBits(3);
        Identified = bs.ReadBool();
        Unknown02 = (byte)bs.ReadBits(3);
        Disabled = bs.ReadBool();
        Unknown10 = (byte)bs.ReadBits(2);
        Socketed = bs.ReadBool();
        Unknown03 = bs.ReadBool();
        IsNew = bs.ReadBool();
        BadEquipped = bs.ReadBool();
        Unknown04 = bs.ReadBool();
        Ear = bs.ReadBool();
        Newbie = bs.ReadBool();
        Unknown05 = (byte)bs.ReadBits(3);
        Simple = bs.ReadBool();
        Ethereal = bs.ReadBool();
        Unknown06 = bs.ReadBool();
        Personalized = bs.ReadBool();
        Unknown07 = bs.ReadBool();
        RuneWord = bs.ReadBool();
        if (D2Version.IsD2R(DwVersion))
        {
            // D2R（0x61+）标志位仍是 32 位：b27_31 共 5 位未知，随后版本字段仅 3 位
            // （经典版为 5 位未知 + 10 位 WVersion）。版本号无意义，统一存档版本即可。
            Unknown09 = (byte)bs.ReadBits(5);
            WVersion = (ushort)bs.ReadBits(3);
        }
        else { Unknown08 = (byte)bs.ReadBits(5); WVersion = (ushort)bs.ReadBits(10); }
        Location = (byte)bs.ReadBits(3);
        Position = (byte)bs.ReadBits(4);
        Column = (byte)bs.ReadBits(4);
        Row = (byte)bs.ReadBits(4);
        StoredIn = (byte)bs.ReadBits(3);
        if (Ear)
        {
            EarData = new CEar();
            EarData.ReadData(bs, DwVersion);
            ItemData = GameContext.Meta.ItemMetaData(0x20726165); // "ear "
        }
        else
        {
            ItemInfo = new CItemInfo();
            ItemData = ItemInfo.ReadData(bs, DwVersion, Simple, RuneWord, Personalized, Socketed);
        }
        bs.AlignByte();
        GemItems = new List<CD2Item>();
        var gems = GemCount();
        for (var g = 0; g < gems && bs.Good; ++g)
        {
            if (bs.BytePos + 2 > raw.Length) break;
            var gemStart = bs.BytePos;
            var gem = new CD2Item();
            try
            {
                gem.ReadData(bs, DwVersion);
            }
            catch (UnknownItemException)
            {
                var bitsBlob = new List<byte>();
                if (!CaptureItemBits(bs, raw, gemStart, 0, bitsBlob, DwVersion))
                    throw new D2ParseException($"未知镶嵌物 @ 字节 {gemStart}：找不到结束边界（下一个物品头/尸体段头）。");
                gem.MarkUnknown(bitsBlob);
            }
            GemItems.Add(gem);
        }
    }

    public void WriteData(BitWriter bs, uint version)
    {
        var bExport = version == 0;
        if (bExport) version = DwVersion;
        var isD2R = D2Version.IsD2R(version);

        // 未识别物品：头部按字段写回 + 类型代码 + 之后的原始位
        if (UnknownItem.Count > 0)
        {
            if (!isD2R || bExport) bs.WriteU16(0x4D4A);
            if (bExport && isD2R) bs.WriteU32(version);
            WriteHeader(bs, isD2R);
            if (ItemInfo != null)
                foreach (var b in ItemInfo.TypeName)
                    bs.WriteBits(b, 8);
            foreach (var b in UnknownItem)
                bs.WriteBits(b, 1);
            return; // 原始位里已含对齐填充与镶嵌物数据
        }

        if (!isD2R || bExport) bs.WriteU16(0x4D4A);
        if (bExport && isD2R) bs.WriteU32(version);
        WriteHeader(bs, isD2R);
        if (Ear) EarData.WriteData(bs, version);
        else ItemInfo.WriteData(bs, ItemData, version, Simple, RuneWord, Personalized, Socketed);
        bs.AlignByte();
        foreach (var item in GemItems)
        {
            if (!bs.Good) break;
            if (!item.IsUnknown && !item.Ear && item.ItemInfo == null) break;
            item.WriteData(bs, version);
        }
    }

    private void WriteHeader(BitWriter bs, bool isD2R)
    {
        bs.WriteBool(Quest);
        bs.WriteBits(Unknown01, 3);
        bs.WriteBool(Identified);
        bs.WriteBits(Unknown02, 3);
        bs.WriteBool(false); // 总是重置 bDisabled
        bs.WriteBits(Unknown10, 2);
        bs.WriteBool(Socketed);
        bs.WriteBool(Unknown03);
        bs.WriteBool(IsNew);
        bs.WriteBool(BadEquipped);
        bs.WriteBool(Unknown04);
        bs.WriteBool(Ear);
        bs.WriteBool(Newbie);
        bs.WriteBits(Unknown05, 3);
        bs.WriteBool(Simple);
        bs.WriteBool(Ethereal);
        bs.WriteBool(Unknown06);
        bs.WriteBool(Personalized);
        bs.WriteBool(Unknown07);
        bs.WriteBool(RuneWord);
        if (isD2R) { bs.WriteBits(Unknown09, 5); bs.WriteBits(WVersion, 3); }
        else { bs.WriteBits(Unknown08, 5); bs.WriteBits(WVersion, 10); }
        bs.WriteBits(Location, 3);
        bs.WriteBits(Position, 4);
        bs.WriteBits(Column, 4);
        bs.WriteBits(Row, 4);
        bs.WriteBits(StoredIn, 3);
    }

    // ===== 未知道具边界定位（与原工程一致） =====

    internal static bool IsItemHeaderAt(byte[] raw, int i) =>
        i + 5 <= raw.Length && raw[i] == 0x4A && raw[i + 1] == 0x4D && (raw[i + 4] & 0x80) != 0;

    internal static bool IsCorpseHeaderAt(byte[] raw, int i) =>
        i + 5 <= raw.Length && raw[i] == 0x4A && raw[i + 1] == 0x4D && raw[i + 2] <= 1 && raw[i + 3] == 0;

    internal static int FindItemEndByte(byte[] raw, int from, int skip)
    {
        var found = 0;
        for (var i = from; i + 5 <= raw.Length; ++i)
        {
            if (IsItemHeaderAt(raw, i))
            {
                if (found++ < skip) continue;
                return i;
            }
            if (IsCorpseHeaderAt(raw, i)) return i;
        }
        return raw.Length;
    }

    internal static bool AdvanceStreamToByte(BitReader bs, int endByte)
    {
        bs.AlignByte();
        while (bs.Good && bs.BytePos < endByte)
            bs.ReadBits(8);
        return bs.Good && bs.BytePos == endByte;
    }

    /// <summary>捕获物品"类型代码之后"的原始位序列，供 MarkUnknown / WriteData 原样写回。</summary>
    public static bool CaptureItemBits(BitReader bs, byte[] raw, int uStart, int uGems, List<byte> bitsOut, uint ver)
    {
        var endByte = FindItemEndByte(raw, uStart + 6, uGems);
        if (endByte <= uStart || endByte > raw.Length) return false;
        bitsOut.Clear();
        if (!D2Version.IsD2R(ver))
        {
            var startBit = uStart * 8 + 108; // 跳过头部 76 位 + 类型代码 32 位
            if (endByte * 8 <= startBit) return false;
            if (bs.BytePos > endByte)
            {
                bs.AlignByte();
                var cur = bs.BytePos;
                if (cur > endByte)
                {
                    bs.SeekBack(cur - endByte);
                    if (!bs.Good || bs.BytePos != endByte) return false;
                }
            }
            else if (!AdvanceStreamToByte(bs, endByte))
            {
                return false;
            }
            for (var bit = startBit; bit < endByte * 8; ++bit)
                bitsOut.Add((byte)((raw[bit >> 3] >> (bit & 7)) & 1));
            return true;
        }
        // D2R：类型代码是霍夫曼变长码，数据起点 = 流当前位置（未实测）
        bs.AlignByte();
        while (bs.Good && bs.BytePos < endByte)
            bitsOut.Add((byte)bs.ReadBits(1));
        return bs.Good && bs.BytePos == endByte;
    }
}

/// <summary>物品列表，对应 CItemList。</summary>
public sealed class CItemList
{
    public ushort Majic; // 0x4D4A
    public List<CD2Item> Items = new();

    /// <summary>解析过程中按原始字节保留的物品说明（UI 汇总提示用）。</summary>
    public List<string> PreservedNotes = new();

    public void Reset() { Items.Clear(); PreservedNotes.Clear(); }

    public void ReadData(BitReader bs, uint version)
    {
        var raw = bs.Data;
        if (!bs.Good || bs.BytePos + 4 > raw.Length)
            throw new D2ParseException($"物品清单 @ 字节 {bs.BytePos}：流已到文件尾，读不到清单头（JM+数量）。文件可能被截断。");
        Majic = bs.ReadU16();
        var nItems = bs.ReadU16();
        if (Majic != 0x4D4A)
            throw new D2ParseException("物品清单起始标志错误（应为 JM）。");
        var declared = nItems;
        Items = new List<CD2Item>();
        PreservedNotes.Clear();
        var preserved = new List<string>();

        for (var i = 0; i < declared; ++i)
        {
            if (!bs.Good || bs.BytePos + 4 > raw.Length)
                throw new D2ParseException(
                    $"第 {i + 1} 件物品 @ 字节 {bs.BytePos}：流已到文件尾，但物品计数是 {declared}——数据比计数短。" +
                    "文件可能被截断，或前面某件物品的边界判定吞掉了后面的数据。");
            var startByte = bs.BytePos;
            if (!CD2Item.IsItemHeaderAt(raw, startByte) && CD2Item.IsCorpseHeaderAt(raw, startByte))
            {
                // 尸体段头：物品计数大于实际数量，真正丢弃尚未读取的空槽位
                // （TrimExcess 只收缩容量、不删元素，会在写回时产生垃圾数据）
                if (Items.Count > i) Items.RemoveRange(i, Items.Count - i);
                break;
            }
            if (bs.BytePos + 8 > raw.Length)
                throw new D2ParseException($"第 {i + 1} 件物品 @ 字节 {startByte}：只剩 {raw.Length - startByte} 字节，不足以容纳一件完整物品——数据比计数短。");

            var item = new CD2Item();
            try
            {
                item.ReadData(bs, version);
            }
            catch (UnknownItemException e)
            {
                // 镶嵌数兜底：属性流失败时 nGems 可能没解析出来
                var uGems = 0;
                if (item.Socketed)
                {
                    if (item.ItemInfo?.ExtItemInfo != null)
                        uGems = item.ItemInfo.ExtItemInfo.NGems;
                    else if (!D2Version.IsD2R(version) && startByte + 13 < raw.Length)
                        uGems = (raw[startByte + 13] >> 4) & 0x07;
                }
                var bitsBlob = new List<byte>();
                if (!CD2Item.CaptureItemBits(bs, raw, startByte, uGems, bitsBlob, version))
                    throw new D2ParseException($"第 {i + 1} 件物品 @ 字节 {startByte} 无法兜底：找不到它的结束边界（下一个物品头/尸体段头）。");
                item.MarkUnknown(bitsBlob);
                var note = $"第 {i + 1} 件 @ 字节 {startByte}，保留原始数据 {bitsBlob.Count / 8} 字节：" +
                    (e.TypeId != 0 ? "物品代码不在数据库（未知物品）" : "属性流无法解析");
                preserved.Add(note);
            }
            catch (D2ParseException e)
            {
                throw new D2ParseException($"第 {i + 1} 件物品 @ 起始字节 {startByte} 解析失败：\r\n{e.Message}");
            }
            Items.Add(item);
        }

        if (Items.Count != declared)
            preserved.Add($"物品计数({declared})与实际物品数({Items.Count})不符：原文件可能在此处被截断或损坏，" +
                "多余的空物品已丢弃，保存时将写入正确计数。");

        PreservedNotes = preserved;
        // 注意：这里不读任何"结束标志"——物品清单之后紧跟尸体段的 "JM" 头，由尸体段自己读取。
    }

    public void WriteData(BitWriter bs, uint version)
    {
        bs.WriteU16(0x4D4A);
        bs.WriteU16((ushort)Items.Count);
        foreach (var item in Items)
        {
            if (!bs.Good) break;
            if (!item.IsUnknown && !item.Ear && item.ItemInfo == null) break;
            item.WriteData(bs, version);
        }
    }
}
