namespace D2Save.Core;

/// <summary>属性参数（一个属性值可拆成多个字段）。</summary>
public struct PropParam
{
    public int Value;
    public int Min;
    public int Max;
}

/// <summary>物品元数据，对应原工程 CItemMetaData。</summary>
public sealed class CItemMetaData
{
    public byte[] TypeName = new byte[4];      // 物品名字（唯一 ID），如 "elx "
    public ushort PicIndex;                    // 物品在 Bitmap 资源中相对第一张图片的索引偏移
    public ushort NameIndex;                   // 物品在 ItemName 列表中的名字索引
    public byte Equip;                         // 可穿戴位置
    public byte Range;                         // 物品自身占用网格大小
    public bool Simple;
    public bool Normal;                        // 质量只能 normal（除 Simple）
    public bool White;                         // 质量 low/normal/high
    public bool IsNew;                         // bNew 是否为 1（目前只有黄金鸟）
    public bool HasDef;
    public bool HasDur;
    public bool IsStacked;
    public bool HasMonsterID;
    public bool IsCharm;
    public uint SpellId;                       // 0：无 SpellId 域；其他：SpellId + 1（存在时）
    public bool IsUnique;
    public bool IsCraft;
    public bool IsGem;
    public uint Damage1Min;
    public uint Damage1Max;
    public uint Damage2Min;
    public uint Damage2Max;
    public uint iPadBits;
    public byte iPad;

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

    public string TypeNameString => System.Text.Encoding.ASCII.GetString(TypeName);
}

/// <summary>属性的参数位定义。</summary>
public sealed class CPropertyField
{
    public int Bits;
    public int Base;
    public int Min;
    public int Max;

    /// <summary>若 Max 未指定则按位数取满量程。</summary>
    public CPropertyField Normalize()
    {
        if (Max == 0) Max = (1 << Bits) - 1;
        return this;
    }
}

/// <summary>指定版本的属性元数据项。</summary>
public sealed class CPropertyMetaDataItem
{
    public readonly List<CPropertyField> Fields;
    public readonly uint Def;
    public readonly uint VerMin;
    public readonly int BitsSum;

    public CPropertyMetaDataItem(uint verMin, List<CPropertyField> fields, uint def)
    {
        Fields = fields;
        Def = def;
        VerMin = verMin;
        BitsSum = fields.Sum(f => f.Bits);
    }

    public int Bits => BitsSum;
    public uint DefaultValue => Def;
    public bool MatchVersion(uint version) => VerMin <= version;

    public List<int> Parse(uint value)
    {
        var ret = new List<int>(Fields.Count);
        foreach (var f in Fields)
        {
            var mask = f.Bits >= 32 ? uint.MaxValue : (1u << f.Bits) - 1u;
            ret.Add((int)(value & mask) + f.Base);
            value >>= f.Bits;
        }
        return ret;
    }

    public void Normalise(List<int> parameters)
    {
        while (parameters.Count < Fields.Count) parameters.Add(0);
        parameters.RemoveRange(Fields.Count, parameters.Count - Fields.Count);
        for (var i = 0; i < Fields.Count; ++i) parameters[i] -= Fields[i].Base;
    }

    public List<(int Value, int Min, int Max)> GetParams(uint value)
    {
        var ret = new List<(int, int, int)>();
        foreach (var f in Fields)
        {
            if (f.Bits < 1) break;
            var mask = f.Bits >= 32 ? uint.MaxValue : (1u << f.Bits) - 1u;
            ret.Add(((int)(value & mask), f.Min, f.Max));
            value >>= f.Bits;
        }
        return ret;
    }

    public (bool Ok, uint Value) GetValue(IReadOnlyList<int> parameters)
    {
        var i = 0;
        var s = 0;
        uint r = 0;
        foreach (var f in Fields)
        {
            var v = i < parameters.Count ? parameters[i] : 0;
            if (v < f.Min || f.Max < v) return (false, 0);
            r += (uint)v << s;
            s += f.Bits;
            ++i;
        }
        return (true, r);
    }
}

/// <summary>属性元数据（按版本命中的多行）。</summary>
public sealed class CPropertyMetaData
{
    private readonly List<CPropertyMetaDataItem> _data = new();
    private static readonly CPropertyMetaDataItem EmptyItem = new(0, new List<CPropertyField>(), 0);

    public bool Empty => _data.Count == 0;

    /// <summary>按 verMin 递减顺序插入。</summary>
    public void AddData(CPropertyMetaDataItem item)
    {
        var idx = 0;
        while (idx < _data.Count && item.VerMin < _data[idx].VerMin) ++idx;
        _data.Insert(idx, item);
    }

    /// <summary>返回匹配版本的行；空表/无匹配返回位宽 0 的兜底对象（永不返回 null）。</summary>
    public CPropertyMetaDataItem FindData(uint version)
    {
        foreach (var item in _data)
            if (item.MatchVersion(version))
                return item;
        return EmptyItem;
    }

    /// <summary>把"verFrom 命中的现行行"复制一份钉到 verTo。</summary>
    public void PinVersion(uint verFrom, uint verTo)
    {
        foreach (var item in _data)
        {
            if (item.MatchVersion(verFrom))
            {
                AddData(new CPropertyMetaDataItem(verTo, item.Fields, item.Def));
                return;
            }
        }
    }
}

/// <summary>1.09 属性补丁表与注入逻辑，对应 MetaData.cpp 的 s_aProperty109 / AddPropertyMetaData109。</summary>
public static class PropertyMetaData109
{
    private readonly struct LF { public readonly int Bits, Base; public LF(int b, int @base) { Bits = b; Base = @base; } }
    private readonly struct LS { public readonly ushort Id; public readonly LF[] F; public LS(ushort id, params LF[] f) { Id = id; F = f; } }

    private static readonly LS[] Table =
    {
        new(0, new LF(7,-32)), new(1, new LF(7,-32)), new(2, new LF(7,-32)), new(3, new LF(7,-32)),
        new(7, new LF(8,-32)), new(9, new LF(8,-32)), new(11, new LF(8,-32)), new(16, new LF(9,0)),
        new(17, new LF(9,0), new LF(9,0)), new(18, new LF(9,0)), new(19, new LF(10,0)),
        new(20, new LF(6,0)), new(21, new LF(6,0)), new(22, new LF(7,0)), new(23, new LF(6,0)),
        new(24, new LF(7,0)), new(27, new LF(8,0)), new(28, new LF(8,0)), new(31, new LF(10,-10)),
        new(32, new LF(8,-10)), new(33, new LF(8,-10)), new(34, new LF(6,0)), new(35, new LF(6,0)),
        new(36, new LF(8,0)), new(37, new LF(8,0)), new(38, new LF(5,0)), new(39, new LF(8,0)),
        new(40, new LF(5,0)), new(41, new LF(8,0)), new(42, new LF(5,0)), new(43, new LF(8,0)),
        new(44, new LF(5,0)), new(45, new LF(8,0)), new(46, new LF(5,0)),
        new(48, new LF(8,0), new LF(8,0)), new(49, new LF(8,0)),
        new(50, new LF(6,0), new LF(9,0)), new(51, new LF(9,0)),
        new(52, new LF(6,0), new LF(7,0)), new(53, new LF(7,0)),
        new(54, new LF(6,0), new LF(8,0), new LF(8,0)), new(55, new LF(8,0)), new(56, new LF(8,0)),
        new(57, new LF(9,0), new LF(9,0), new LF(8,0)), new(58, new LF(9,0)), new(59, new LF(8,0)),
        new(60, new LF(7,0)), new(62, new LF(7,0)),
        new(73, new LF(8,-30)), new(74, new LF(6,-30)), new(75, new LF(7,-20)),
        new(76, new LF(6,-10)), new(77, new LF(6,-10)), new(78, new LF(7,0)),
        new(79, new LF(9,-100)), new(80, new LF(8,-100)), new(81, new LF(7,0)),
        new(83, new LF(3,0)), new(84, new LF(3,0)), new(85, new LF(3,0)), new(86, new LF(3,0)), new(87, new LF(3,0)),
        new(89, new LF(4,-4)), new(90, new LF(5,0)), new(91, new LF(8,-100)),
        new(92, new LF(6,-20)), new(93, new LF(7,-20)), new(94, new LF(7,-20)),
        new(95, new LF(6,-20)), new(96, new LF(7,-20)), new(97, new LF(7,-20)),
        new(98, new LF(6,-20)), new(99, new LF(7,-20)), new(100, new LF(7,-20)),
        new(101, new LF(6,-20)), new(102, new LF(7,-20)), new(103, new LF(7,-20)),
        new(104, new LF(6,-20)), new(105, new LF(7,-20)), new(106, new LF(7,-20)),
        new(107, new LF(9,0), new LF(5,0)), new(108, new LF(9,0), new LF(5,0)), new(109, new LF(9,0), new LF(5,0)),
        new(110, new LF(8,-20)), new(111, new LF(7,-20)), new(112, new LF(7,0)), new(113, new LF(7,0)),
        new(114, new LF(6,0)), new(115, new LF(1,0)), new(116, new LF(7,0)), new(117, new LF(7,0)),
        new(118, new LF(1,0)), new(119, new LF(9,-20)), new(120, new LF(7,-128)), new(121, new LF(9,-20)),
        new(122, new LF(9,-20)), new(123, new LF(10,-128)), new(124, new LF(10,-128)),
        new(126, new LF(4,0)), new(127, new LF(3,0)), new(128, new LF(5,0)),
        new(134, new LF(5,0)), new(135, new LF(7,0)), new(136, new LF(7,0)), new(137, new LF(7,0)),
        new(138, new LF(7,0)), new(139, new LF(7,0)), new(140, new LF(7,0)), new(141, new LF(7,0)),
        new(142, new LF(7,0)), new(143, new LF(7,0)), new(144, new LF(7,0)), new(145, new LF(7,0)),
        new(146, new LF(7,0)), new(147, new LF(7,0)), new(148, new LF(7,0)), new(149, new LF(7,0)),
        new(150, new LF(7,0)), new(151, new LF(7,0)), new(152, new LF(7,0)), new(153, new LF(1,0)),
        new(154, new LF(7,0)), new(155, new LF(7,0)), new(156, new LF(7,0)), new(157, new LF(7,0)),
        new(158, new LF(7,0)), new(159, new LF(6,0)), new(160, new LF(7,0)),
        new(179, new LF(3,0)), new(180, new LF(3,0)),
        new(181, new LF(9,0), new LF(5,0)), new(182, new LF(9,0), new LF(5,0)), new(183, new LF(9,0), new LF(5,0)),
        new(184, new LF(9,0), new LF(5,0)), new(185, new LF(9,0), new LF(5,0)), new(186, new LF(9,0), new LF(5,0)),
        new(187, new LF(9,0), new LF(5,0)),
        new(188, new LF(5,0), new LF(5,0)), new(189, new LF(5,0), new LF(5,0)), new(190, new LF(5,0), new LF(5,0)),
        new(191, new LF(5,0), new LF(5,0)), new(192, new LF(5,0), new LF(5,0)), new(193, new LF(5,0), new LF(5,0)),
        new(194, new LF(4,0)),
        new(195, new LF(9,0), new LF(5,0), new LF(7,0)), new(196, new LF(9,0), new LF(5,0), new LF(7,0)),
        new(197, new LF(9,0), new LF(5,0), new LF(7,0)), new(198, new LF(9,0), new LF(5,0), new LF(7,0)),
        new(199, new LF(9,0), new LF(5,0), new LF(7,0)), new(200, new LF(9,0), new LF(5,0), new LF(7,0)),
        new(201, new LF(9,0), new LF(5,0), new LF(7,0)), new(202, new LF(9,0), new LF(5,0), new LF(7,0)),
        new(203, new LF(9,0), new LF(5,0), new LF(7,0)),
        new(204, new LF(9,0), new LF(5,0), new LF(8,0), new LF(8,0)),
        new(205, new LF(9,0), new LF(5,0), new LF(8,0), new LF(8,0)),
        new(206, new LF(9,0), new LF(5,0), new LF(8,0), new LF(8,0)),
        new(207, new LF(9,0), new LF(5,0), new LF(8,0), new LF(8,0)),
        new(208, new LF(9,0), new LF(5,0), new LF(8,0), new LF(8,0)),
        new(209, new LF(9,0), new LF(5,0), new LF(8,0), new LF(8,0)),
        new(210, new LF(9,0), new LF(5,0), new LF(8,0), new LF(8,0)),
        new(211, new LF(9,0), new LF(5,0), new LF(8,0), new LF(8,0)),
        new(212, new LF(9,0), new LF(5,0), new LF(8,0), new LF(8,0)),
        new(213, new LF(9,0), new LF(5,0), new LF(8,0), new LF(8,0)),
        new(214, new LF(6,0)), new(215, new LF(6,0)), new(216, new LF(6,0)), new(217, new LF(6,0)),
        new(218, new LF(6,0)), new(219, new LF(6,0)), new(220, new LF(6,0)), new(221, new LF(6,0)),
        new(222, new LF(6,0)), new(223, new LF(6,0)), new(224, new LF(6,0)), new(225, new LF(6,0)),
        new(226, new LF(6,0)), new(227, new LF(6,0)), new(228, new LF(6,0)), new(229, new LF(6,0)),
        new(230, new LF(6,0)), new(231, new LF(6,0)), new(232, new LF(6,0)), new(233, new LF(6,0)),
        new(234, new LF(6,0)), new(235, new LF(6,0)), new(236, new LF(6,0)), new(237, new LF(6,0)),
        new(238, new LF(6,0)), new(239, new LF(6,0)), new(240, new LF(6,0)), new(241, new LF(6,0)),
        new(243, new LF(6,0)), new(244, new LF(6,0)), new(245, new LF(6,0)), new(246, new LF(6,0)),
        new(247, new LF(6,0)), new(248, new LF(6,0)), new(249, new LF(6,0)), new(250, new LF(6,0)),
        new(252, new LF(5,0)), new(253, new LF(5,0)), new(254, new LF(8,0)),
        new(268, new LF(2,0), new LF(10,0), new LF(10,0)), new(269, new LF(2,0), new LF(10,0), new LF(10,0)),
        new(270, new LF(2,0), new LF(10,0), new LF(10,0)), new(271, new LF(2,0), new LF(10,0), new LF(10,0)),
        new(272, new LF(2,0), new LF(10,0), new LF(10,0)), new(273, new LF(2,0), new LF(10,0), new LF(10,0)),
        new(274, new LF(2,0), new LF(10,0), new LF(10,0)), new(275, new LF(2,0), new LF(10,0), new LF(10,0)),
        new(276, new LF(2,0), new LF(10,0), new LF(10,0)), new(277, new LF(2,0), new LF(10,0), new LF(10,0)),
        new(278, new LF(2,0), new LF(10,0), new LF(10,0)), new(279, new LF(2,0), new LF(10,0), new LF(10,0)),
        new(280, new LF(2,0), new LF(10,0), new LF(10,0)), new(281, new LF(2,0), new LF(10,0), new LF(10,0)),
        new(282, new LF(2,0), new LF(10,0), new LF(10,0)), new(283, new LF(2,0), new LF(10,0), new LF(10,0)),
        new(284, new LF(2,0), new LF(10,0), new LF(10,0)), new(285, new LF(2,0), new LF(10,0), new LF(10,0)),
        new(286, new LF(2,0), new LF(10,0), new LF(10,0)), new(287, new LF(2,0), new LF(10,0), new LF(10,0)),
        new(288, new LF(2,0), new LF(10,0), new LF(10,0)), new(289, new LF(2,0), new LF(10,0), new LF(10,0)),
        new(290, new LF(2,0), new LF(10,0), new LF(10,0)), new(291, new LF(2,0), new LF(10,0), new LF(10,0)),
        new(292, new LF(2,0), new LF(10,0), new LF(10,0)), new(293, new LF(2,0), new LF(10,0), new LF(10,0)),
        new(294, new LF(2,0), new LF(10,0), new LF(10,0)), new(295, new LF(2,0), new LF(10,0), new LF(10,0)),
        new(296, new LF(2,0), new LF(10,0), new LF(10,0)), new(297, new LF(2,0), new LF(10,0), new LF(10,0)),
        new(298, new LF(2,0), new LF(10,0), new LF(10,0)), new(299, new LF(2,0), new LF(10,0), new LF(10,0)),
        new(300, new LF(2,0), new LF(10,0), new LF(10,0)), new(301, new LF(2,0), new LF(10,0), new LF(10,0)),
        new(302, new LF(2,0), new LF(10,0), new LF(10,0)), new(303, new LF(2,0), new LF(10,0), new LF(10,0)),
    };

    /// <summary>在装载完现行数据之后调用一次。</summary>
    public static void Inject(List<CPropertyMetaData> props)
    {
        foreach (var s in Table)
        {
            if (s.Id >= props.Count) continue; // 资源里没有这个属性 ID，不注入
            var pm = props[s.Id];
            pm.PinVersion(0x62, 0x5D); // 先把现行行钉到 >=0x5D，防止 0x5C 行向上穿透
            var bSpeedTier = s.Id >= 92 && s.Id <= 106;
            var def = bSpeedTier ? 0u : pm.FindData(0x62).DefaultValue;
            var fields = new List<CPropertyField>();
            for (var i = 0; i < s.F.Length; ++i)
            {
                var f = new CPropertyField { Bits = s.F[i].Bits, Base = s.F[i].Base, Min = 0, Max = 0 };
                fields.Add(f.Normalize());
            }
            pm.AddData(new CPropertyMetaDataItem(0x5C, fields, def));
        }
    }
}
