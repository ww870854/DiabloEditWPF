using System;
using System.Collections.Generic;

namespace D2Save.Core;

/// <summary>存档 CRC 算法，对应原工程 ComputCRC / ValidateCrc。</summary>
public static class D2Crc
{
    public static uint Comput(byte[] source, int len, uint init)
    {
        for (var i = 0; i < len; ++i)
        {
            var add = ((init & 0x80000000u) != 0 ? 1u : 0u) + source[i];
            init = (init << 1) + add;
        }
        return init;
    }

    /// <summary>校验并"清零 CRC 字段"（会改动 data 内容），与原实现一致。</summary>
    public static bool Validate(byte[] data, uint dwCrc, int off)
    {
        if (off + 4 > data.Length) return false;
        data[off] = 0;
        data[off + 1] = 0;
        data[off + 2] = 0;
        data[off + 3] = 0;
        return dwCrc == Comput(data, data.Length, 0);
    }
}

/// <summary>任务完成信息，对应 CQuestInfoData。</summary>
public sealed class CQuestInfoData
{
    public ushort WIntroduced1;
    public ushort[] WActI = new ushort[6];
    public ushort WTraval1;
    public ushort WIntroduced2;
    public ushort[] WActII = new ushort[6];
    public ushort WTraval2;
    public ushort WIntroduced3;
    public ushort[] WActIII = new ushort[6];
    public ushort WTraval3;
    public ushort WIntroduced4;
    public ushort[] WActIV = new ushort[3];
    public ushort WTraval4;
    public ushort[] Unknown1 = new ushort[3];
    public ushort WIntroduced5;
    public ushort[] Unknown2 = new ushort[2];
    public ushort[] WActV = new ushort[6];
    public byte BResetStats;
    public byte Unknown3;
    public ushort[] Unknown4 = new ushort[6];

    public void ReadData(BitReader bs)
    {
        WIntroduced1 = bs.ReadU16(); bs.ReadArray(WActI); WTraval1 = bs.ReadU16();
        WIntroduced2 = bs.ReadU16(); bs.ReadArray(WActII); WTraval2 = bs.ReadU16();
        WIntroduced3 = bs.ReadU16(); bs.ReadArray(WActIII); WTraval3 = bs.ReadU16();
        WIntroduced4 = bs.ReadU16(); bs.ReadArray(WActIV); WTraval4 = bs.ReadU16();
        bs.ReadArray(Unknown1); WIntroduced5 = bs.ReadU16(); bs.ReadArray(Unknown2);
        bs.ReadArray(WActV); BResetStats = bs.ReadU8(); Unknown3 = bs.ReadU8();
        bs.ReadArray(Unknown4);
    }

    public void WriteData(BitWriter bs)
    {
        bs.WriteU16(WIntroduced1); bs.WriteArray(WActI); bs.WriteU16(WTraval1);
        bs.WriteU16(WIntroduced2); bs.WriteArray(WActII); bs.WriteU16(WTraval2);
        bs.WriteU16(WIntroduced3); bs.WriteArray(WActIII); bs.WriteU16(WTraval3);
        bs.WriteU16(WIntroduced4); bs.WriteArray(WActIV); bs.WriteU16(WTraval4);
        bs.WriteArray(Unknown1); bs.WriteU16(WIntroduced5); bs.WriteArray(Unknown2);
        bs.WriteArray(WActV); bs.WriteU8(BResetStats); bs.WriteU8(Unknown3);
        bs.WriteArray(Unknown4);
    }
}

/// <summary>任务信息块，对应 CQuestInfo。</summary>
public sealed class CQuestInfo
{
    public uint DwMajic;
    public uint DwActs;
    public ushort WSize;
    public CQuestInfoData[] QIData = { new(), new(), new() };

    public void Reset() { }

    public void ReadData(BitReader bs)
    {
        DwMajic = bs.ReadU32();
        DwActs = bs.ReadU32();
        WSize = bs.ReadU16();
        if (DwMajic != 0x216F6F57 || WSize != 0x12A)
            throw new D2ParseException($"任务信息块标志错误（Majic=0x{DwMajic:X8}，Size=0x{WSize:X}），文件可能不是有效的暗黑2存档。");
        foreach (var p in QIData) p.ReadData(bs);
    }

    public void WriteData(BitWriter bs)
    {
        bs.WriteU32(0x216F6F57);
        bs.WriteU32(DwActs);
        bs.WriteU16(0x12A);
        foreach (var p in QIData) p.WriteData(bs);
    }
}

/// <summary>小站数据，对应 CWaypointData。</summary>
public sealed class CWaypointData
{
    public ushort Unkown;
    public byte[] Waypoints = new byte[5];
    public byte[] Unkown2 = new byte[17];

    public void ReadData(BitReader bs)
    {
        Unkown = bs.ReadU16();
        bs.ReadArray(Waypoints);
        bs.ReadArray(Unkown2);
    }

    public void WriteData(BitWriter bs)
    {
        bs.WriteU16(Unkown);
        bs.WriteArray(Waypoints);
        bs.WriteArray(Unkown2);
    }
}

/// <summary>小站信息块，对应 CWaypoints。</summary>
public sealed class CWaypoints
{
    public ushort WMajic;
    public uint Unkown;
    public ushort WSize;
    public CWaypointData[] Wp = { new(), new(), new() };

    public void Reset() { }

    public void ReadData(BitReader bs)
    {
        WMajic = bs.ReadU16();
        Unkown = bs.ReadU32();
        WSize = bs.ReadU16();
        if (WMajic != 0x5357 || WSize != 0x50)
            throw new D2ParseException($"小站信息块标志错误（Majic=0x{WMajic:X4}，Size=0x{WSize:X}），文件可能已损坏。");
        foreach (var p in Wp) p.ReadData(bs);
    }

    public void WriteData(BitWriter bs)
    {
        bs.WriteU16(0x5357);
        bs.WriteU32(Unkown);
        bs.WriteU16(0x50);
        foreach (var p in Wp) p.WriteData(bs);
    }
}

/// <summary>人物属性，对应 CPlayerStats。</summary>
public sealed class CPlayerStats
{
    public const int ArraySize = 0x10;

    private static readonly int[] BitsCount =
    {
        10, 10, 10, 10, 10, 8,
        21, 21, 21, 21, 21, 21,
        7, 32, 25, 25,
    };

    public ushort WMajic; // 0x6667
    public uint[] AdwValue = new uint[ArraySize];
    public ushort IEnd;   // 0x1FF

    public void Reset() { }

    public void ReadData(BitReader bs, uint dwVersion)
    {
        WMajic = bs.ReadU16();
        if (WMajic != 0x6667) throw new D2ParseException("人物属性块标志错误（应为 0x6667）。");
        Array.Clear(AdwValue, 0, AdwValue.Length);
        if (dwVersion < 0x5F)
        {
            var wMask = bs.ReadU16();
            for (var i = 0; i < ArraySize; ++i)
                if ((wMask & (1 << i)) != 0)
                    AdwValue[i] = bs.ReadU32();
        }
        else
        {
            IEnd = (ushort)bs.ReadBits(9);
            while (bs.Good && IEnd < ArraySize)
            {
                AdwValue[IEnd] = bs.ReadBits(BitsCount[IEnd]);
                IEnd = (ushort)bs.ReadBits(9);
            }
            bs.AlignByte();
        }
    }

    public void WriteData(BitWriter bs, uint dwVersion)
    {
        bs.WriteU16(0x6667);
        if (dwVersion < 0x5F)
        {
            ushort wMask = 0;
            for (var i = 0; i < ArraySize; ++i)
                if (AdwValue[i] != 0) wMask |= (ushort)(1 << i);
            bs.WriteU16(wMask);
            for (var i = 0; i < ArraySize; ++i)
                if (AdwValue[i] != 0) bs.WriteU32(AdwValue[i]);
        }
        else
        {
            for (var i = 0; bs.Good && i < ArraySize; ++i)
            {
                if (AdwValue[i] == 0) continue;
                bs.WriteBits((ushort)i, 9);
                bs.WriteBits(AdwValue[i], BitsCount[i]);
            }
            bs.WriteBits(0x1FF, 9);
            bs.AlignByte();
        }
    }
}

/// <summary>人物技能，对应 CCharSkills。</summary>
public sealed class CCharSkills
{
    public ushort WMagic; // 0x6669
    public byte[] BSkillLevel = new byte[30];

    public void Reset() { }

    public void ReadData(BitReader bs)
    {
        WMagic = bs.ReadU16();
        if (WMagic != 0x6669) throw new D2ParseException("人物技能块标志错误（应为 0x6669）。");
        bs.ReadArray(BSkillLevel);
    }

    public void WriteData(BitWriter bs)
    {
        bs.WriteU16(0x6669);
        bs.WriteArray(BSkillLevel);
    }
}

/// <summary>尸体数据，对应 CCorpseData。</summary>
public sealed class CCorpseData
{
    public byte[] Unknown = new byte[12];
    public CItemList StItems = new();

    public void ReadData(BitReader bs, uint version)
    {
        bs.ReadArray(Unknown);
        StItems.ReadData(bs, version);
    }

    public void WriteData(BitWriter bs, uint version)
    {
        bs.WriteArray(Unknown);
        StItems.WriteData(bs, version);
    }
}

/// <summary>尸体，对应 CCorpse。</summary>
public sealed class CCorpse
{
    public ushort WMagic; // 0x4D4A
    public ushort WCount; // 0 or 1
    public CCorpseData PCorpseData;

    public bool HasCorpse() => WCount > 0 && PCorpseData != null;

    public void Reset() { PCorpseData = null; WCount = 0; }

    public void ReadData(BitReader bs, uint version)
    {
        var raw = bs.Data;
        if (!bs.Good || bs.BytePos + 2 > raw.Length)
            throw new D2ParseException($"尸体段 @ 字节 {bs.BytePos}：流已到文件尾，读不到尸体段头（JM）。文件可能被截断。");
        WMagic = bs.ReadU16();
        WCount = bs.ReadU16();
        if (WMagic != 0x4D4A || WCount > 1)
            throw new D2ParseException($"尸体段标志错误（Majic=0x{WMagic:X4}，Count={WCount}）。");
        if (WCount != 0)
        {
            PCorpseData = new CCorpseData();
            PCorpseData.ReadData(bs, version);
        }
    }

    public void WriteData(BitWriter bs, uint version)
    {
        bs.WriteU16(0x4D4A);
        if (PCorpseData != null)
        {
            bs.WriteU16(1);
            PCorpseData.WriteData(bs, version);
        }
        else
        {
            bs.WriteU16(0);
        }
    }
}

/// <summary>雇佣兵，对应 CMercenary。</summary>
public sealed class CMercenary
{
    public ushort WMagic = 0x666A; // "jf"
    public CItemList StItems;

    /// <summary>雇佣兵段是否带有物品清单子段。
    /// 以文件里紧随其后的实际段头（"JM"）判定，不能只看 wMercName：
    /// 存在"未雇佣（wMercName=0）但文件仍写了一段空清单"的存档。</summary>
    public bool HasItems;

    public void Reset() { StItems = null; HasItems = false; }

    public void ReadData(BitReader bs, bool hasMercenary, uint version)
    {
        WMagic = bs.ReadU16();
        if (WMagic != 0x666A) throw new D2ParseException($"雇佣兵段标志错误（Majic=0x{WMagic:X4}，应为 0x666A）。");
        // 物品清单子段是否存在，以文件里实际的 "JM" 头为准：
        // 只按 wMercName>0 判断会在上述存档上少读 4 字节，导致其后石魔段整体错位
        // （表现为"钢铁石魔段标志错误（Majic=0x4D4A）"）。
        HasItems = hasMercenary || bs.PeekU16() == 0x4D4A;
        if (HasItems)
        {
            StItems = new CItemList();
            StItems.ReadData(bs, version);
        }
    }

    public void WriteData(BitWriter bs, bool hasMercenary, uint version)
    {
        bs.WriteU16(0x666A);
        if (HasItems || hasMercenary)
        {
            StItems ??= new CItemList();
            StItems.WriteData(bs, version);
        }
    }
}

/// <summary>钢铁石魔，对应 CGolem。</summary>
public sealed class CGolem
{
    public ushort WMagic = 0x666B; // "kf"
    public byte BHasGolem;
    public CD2Item PItem;

    public void Reset() { BHasGolem = 0; PItem = null; }

    public void ReadData(BitReader bs, uint version)
    {
        WMagic = bs.ReadU16();
        BHasGolem = bs.ReadU8();
        if (WMagic != 0x666B) throw new D2ParseException($"钢铁石魔段标志错误（Majic=0x{WMagic:X4}，应为 0x666B）。");
        if (BHasGolem != 0)
        {
            PItem = new CD2Item();
            PItem.ReadData(bs, version);
        }
    }

    public void WriteData(BitWriter bs, uint version)
    {
        bs.WriteU16(0x666B);
        bs.WriteU8(BHasGolem);
        if (BHasGolem != 0) PItem.WriteData(bs, version);
    }
}

/// <summary>完整人物存档，对应 CD2S_Struct。</summary>
public sealed class CCharacter
{
    // 人物信息
    public uint DwMajic;      // 0xAA55AA55
    public uint DwVersion;    // 0x5C=1.09 / 0x60=1.10 / 0x61=D2R / 0x62=PTR2.4 / 0x63=PTR2.5
    public uint DwSize;
    public uint DwCRC;
    public uint DwWeaponSet;
    public byte[] Name = new byte[16];
    public byte CharType;
    public byte CharTitle;
    public ushort Unkown1;
    public byte CharClass;
    public ushort Unkown2;
    public byte CharLevel;
    public uint Unkown3;
    public uint DwTime;
    public uint Unkown4;
    public uint[] DwSkillKey = new uint[16];
    public uint DwLeftSkill1;
    public uint DwRightSkill1;
    public uint DwLeftSkill2;
    public uint DwRightSkill2;
    public byte[] Outfit = new byte[16];
    public byte[] Colors = new byte[16];
    public byte[] Town = new byte[3];
    public uint DwMapSeed;
    public ushort Unkown5;
    public byte BMercDead;
    public byte Unkown6;
    public uint DwMercControl;
    public ushort WMercName;
    public ushort WMercType;
    public uint DwMercExp;
    public byte[] Unkown7 = new byte[0x4C];
    public byte[] NamePtr = new byte[0x40];
    public uint Unkown8;

    public CQuestInfo QuestInfo = new();
    public CWaypoints Waypoints = new();
    public byte[] Npc = new byte[0x34];
    public CPlayerStats PlayerStats = new();
    public CCharSkills Skills = new();
    public CItemList ItemList = new();
    public CCorpse StCorpse = new();
    public CMercenary StMercenary = new();
    public CGolem StGolem = new();

    public bool IsPtr24 => D2Version.IsPtr24AndAbove(DwVersion);
    public bool HasCorpse() => StCorpse.HasCorpse();
    /// <summary>是否持有雇佣兵。
    /// 以 dwMercControl（雇佣时生成的随机 seed）为准：未雇佣时为 0，雇佣后非 0。
    /// 不能用 wMercName &gt; 0 作为唯一依据：雇佣兵名字表是 0 基的，
    /// 索引 0 是合法名字（例：Rogue 的 "Aliza"），存在“雇佣兵名字索引恰为 0”的存档
    /// （本工程的实例存档即如此：雇佣兵已死亡、可复活，wMercName=0 但 dwMercControl≠0）。
    /// 仍一并认可 wMercName &gt; 0，以兼容旧版编辑器写出的存档（那种存档只填名字、未填 control）。</summary>
    public bool HasMercenary() => DwMercControl != 0 || WMercName > 0;
    public bool IsLadder() => (CharType & 0x40) != 0;
    public bool IsExpansion() => (CharType & 0x20) != 0;
    public bool IsDiedBefore() => (CharType & 0x08) != 0;
    public bool IsHardcore() => (CharType & 0x04) != 0;

    public string GetName() => D2Encoding.DecodeCharName(IsPtr24 ? NamePtr : Name);

    public void SetName(string name)
    {
        var utf8 = D2Encoding.EncodeCharName(name);
        var dest = IsPtr24 ? NamePtr : Name;
        Array.Clear(dest, 0, dest.Length);
        Array.Copy(utf8, dest, Math.Min(utf8.Length, dest.Length));
    }

    public void Reset()
    {
        QuestInfo.Reset();
        Waypoints.Reset();
        PlayerStats.Reset();
        Skills.Reset();
        ItemList.Reset();
        StCorpse.Reset();
        StMercenary.Reset();
        StGolem.Reset();
    }

    public void ReadData(BitReader bs)
    {
        Reset();
        DwMajic = bs.ReadU32();
        if (DwMajic != 0xAA55AA55)
            throw new D2ParseException($"存档文件头标志错误（Majic=0x{DwMajic:X8}，应为 0xAA55AA55）。这不像是暗黑破坏神2的人物存档。");
        DwVersion = bs.ReadU32();
        DwSize = bs.ReadU32();
        if (bs.DataSize != DwSize)
            throw new D2ParseException($"存档长度不符：文件头记录 {DwSize} 字节，实际 {bs.DataSize} 字节。文件可能被截断或损坏。");
        var offCrc = bs.BytePos;
        DwCRC = bs.ReadU32();
        if (!D2Crc.Validate(bs.Data, DwCRC, offCrc))
            throw new D2ParseException("存档 CRC 校验失败，文件可能已损坏或被外部程序修改过。");

        DwWeaponSet = bs.ReadU32();
        bs.ReadArray(Name);
        CharType = bs.ReadU8();
        CharTitle = bs.ReadU8();
        Unkown1 = bs.ReadU16();
        CharClass = bs.ReadU8();
        Unkown2 = bs.ReadU16();
        CharLevel = bs.ReadU8();
        Unkown3 = bs.ReadU32();
        DwTime = bs.ReadU32();
        Unkown4 = bs.ReadU32();
        bs.ReadArray(DwSkillKey);
        DwLeftSkill1 = bs.ReadU32();
        DwRightSkill1 = bs.ReadU32();
        DwLeftSkill2 = bs.ReadU32();
        DwRightSkill2 = bs.ReadU32();
        bs.ReadArray(Outfit);
        bs.ReadArray(Colors);
        bs.ReadArray(Town);
        DwMapSeed = bs.ReadU32();
        Unkown5 = bs.ReadU16();
        BMercDead = bs.ReadU8();
        Unkown6 = bs.ReadU8();
        DwMercControl = bs.ReadU32();
        WMercName = bs.ReadU16();
        WMercType = bs.ReadU16();
        DwMercExp = bs.ReadU32();
        bs.ReadArray(Unkown7);
        bs.ReadArray(NamePtr);
        Unkown8 = bs.ReadU32();

        QuestInfo.ReadData(bs);
        Waypoints.ReadData(bs);
        bs.ReadArray(Npc);
        PlayerStats.ReadData(bs, DwVersion);
        Skills.ReadData(bs);
        ItemList.ReadData(bs, DwVersion);
        StCorpse.ReadData(bs, DwVersion);
        if (IsExpansion())
        {
            StMercenary.ReadData(bs, HasMercenary(), DwVersion);
            StGolem.ReadData(bs, DwVersion);
        }
        bs.AlignByte();
        if (!bs.Good || bs.DataSize != bs.BytePos)
            throw new D2ParseException("存档解析结束位置与文件长度不符：文件中可能残留了无法识别的多余数据。");
    }

    public bool WriteData(BitWriter bs)
    {
        bs.WriteU32(0xAA55AA55);
        bs.WriteU32(DwVersion);
        var offSize = bs.BytePos;
        bs.WriteU32(0);
        var offCrc = bs.BytePos;
        bs.WriteU32(0);
        bs.WriteU32(DwWeaponSet);
        bs.WriteArray(Name);
        bs.WriteU8(CharType);
        bs.WriteU8(CharTitle);
        bs.WriteU16(Unkown1);
        bs.WriteU8(CharClass);
        bs.WriteU16(Unkown2);
        bs.WriteU8(CharLevel);
        bs.WriteU32(Unkown3);
        bs.WriteU32(DwTime);
        bs.WriteU32(Unkown4);
        bs.WriteArray(DwSkillKey);
        bs.WriteU32(DwLeftSkill1);
        bs.WriteU32(DwRightSkill1);
        bs.WriteU32(DwLeftSkill2);
        bs.WriteU32(DwRightSkill2);
        bs.WriteArray(Outfit);
        bs.WriteArray(Colors);
        bs.WriteArray(Town);
        bs.WriteU32(DwMapSeed);
        bs.WriteU16(Unkown5);
        bs.WriteU8(BMercDead);
        bs.WriteU8(Unkown6);
        bs.WriteU32(DwMercControl);
        bs.WriteU16(WMercName);
        bs.WriteU16(WMercType);
        bs.WriteU32(DwMercExp);
        bs.WriteArray(Unkown7);
        bs.WriteArray(NamePtr);
        bs.WriteU32(Unkown8);

        QuestInfo.WriteData(bs);
        Waypoints.WriteData(bs);
        bs.WriteArray(Npc);
        PlayerStats.WriteData(bs, DwVersion);
        Skills.WriteData(bs);
        ItemList.WriteData(bs, DwVersion);
        StCorpse.WriteData(bs, DwVersion);
        if (IsExpansion())
        {
            StMercenary.WriteData(bs, HasMercenary(), DwVersion);
            StGolem.WriteData(bs, DwVersion);
        }
        bs.AlignByte();
        bs.WriteAt(offSize, (uint)bs.BytePos);
        var data = bs.ToArray();
        var crc = D2Crc.Comput(data, data.Length, 0);
        bs.WriteAt(offCrc, crc);
        return bs.Good;
    }

    public static CCharacter ReadFile(string path)
    {
        var bytes = System.IO.File.ReadAllBytes(path);
        var bs = new BitReader(bytes);
        var c = new CCharacter();
        c.ReadData(bs);
        return c;
    }

    public void WriteFile(string path)
    {
        var bs = new BitWriter();
        if (!WriteData(bs)) return;
        System.IO.File.WriteAllBytes(path, bs.ToArray());
    }
}
