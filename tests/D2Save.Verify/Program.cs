using System;
using System.Linq;
using D2Save.Core;

var dir = args.Length > 0 ? args[0] : (Environment.GetEnvironmentVariable("D2DATA") ?? "testdata");
var db = new MetaDatabase();
var ok = db.Load(dir);
Console.WriteLine($"Load = {ok}");
foreach (var w in db.Warnings) Console.WriteLine("  WARN: " + w);
Console.WriteLine($"物品段数 = 未知（通过查询统计）");
Console.WriteLine($"MOD 物品条目 = {db.MapItem109.Count}");
Console.WriteLine($"MOD 前/后缀需求等级行数 = P:{db.PrefixReq109.Count} S:{db.SuffixReq109.Count}");
Console.WriteLine($"符文条目 = {db.MapRune109.Count}");
Console.WriteLine($"符文之语 = {db.Runewords109.Count}");
Console.WriteLine($"套装组 = {db.SetGroups109.Count}");
Console.WriteLine($"属性名覆盖 = {db.MapPropName109.Count}");
Console.WriteLine($"暗金名覆盖 = {db.MapUniqueName109.Count}  套装名覆盖 = {db.MapSetName109.Count}");
Console.WriteLine($"缺失注册物品 = {db.SetMissingItem109.Count}");

// 多语言段抽样
Console.WriteLine($"属性名[0..3] = {db.PropertyName(0)} | {db.PropertyName(1)} | {db.PropertyName(2)} | {db.PropertyName(3)}");
Console.WriteLine($"物品名[0..4] = {string.Join(", ", Enumerable.Range(0, 5).Select(i => db.ItemName((uint)i)))}");
Console.WriteLine($"角色名[0..6] = {string.Join(", ", Enumerable.Range(0, 7).Select(i => db.ClassName((uint)i)))}");
Console.WriteLine($"暗金名[0..2] = {db.UniqueName(0)} | {db.UniqueName(1)} | {db.UniqueName(2)}");
Console.WriteLine($"MSG 1/2/3 = {db.Msg(1)} / {db.Msg(2)} / {db.Msg(3)}");

// 物品元数据抽样
foreach (var code in new[] { "elx ", "hpo ", "cwp ", "gld ", "cm1 ", "3cv " })
{
    var m = db.ItemMetaData(Cn2(code));
    Console.WriteLine($"ItemMeta['{code}'] = " + (m == null ? "null"
        : $"Pic={m.PicIndex} Name={m.NameIndex}({db.ItemName(m.NameIndex)}) Range=0x{m.Range:X} Equip={m.Equip} Gem={m.IsGem} Def={m.HasDef} Dur={m.HasDur}"));
}

// MOD 物品查询
var gfo = db.Item109MetaOf(Cn2("gfo "));
Console.WriteLine($"MOD['gfo'] = " + (gfo == null ? "null" : $"{gfo.Name} cat={gfo.Category} w={gfo.Width} h={gfo.Height} type={gfo.Type}"));
var registered = db.ItemMetaData(Cn2("gfo "));
Console.WriteLine($"Registered gfo InDB = {registered != null} missing={db.IsMissingItem109(Cn2("gfo "))}");

// 符文查询
var r01 = db.MapRune109.TryGetValue(Code3("r01"), out var rr) ? rr : null;
Console.WriteLine($"r01 lvl={r01?.LevelReq} 武器stat={r01?.Weapon[0].WStat} 头stat={r01?.Helm[0].WStat} 盾stat={r01?.Shield[0].WStat}");

// 符文之语成品查询
var rw = db.Runewords109.FirstOrDefault();
if (rw != null)
    Console.WriteLine($"首条符文之语 = {rw.NameEng} | 简:{rw.NameSc} | 繁:{rw.NameTc} | runes={string.Join("-", rw.Runes)}");

// 套装组
var sg = db.SetGroups109.FirstOrDefault();
if (sg != null)
    Console.WriteLine($"首套装 = {sg.SetEng}/{sg.SetSc} 部件={string.Join(",", sg.Pieces.Select(p => p.Code + ":" + p.NameEng))}");

// 属性解析抽样（1.09）
uint ver = 0x5C;
foreach (var id in new ushort[] { 0, 16, 39, 48, 57, 83, 107 })
{
    var mi = db.PropertyMetaData(ver, id);
    Console.WriteLine($"prop[{id}] bits={mi.Bits} def={mi.DefaultValue}");
}

Console.WriteLine("--- 属性描述抽样 (v=0x5C) ---");
foreach (var (id, val) in new (ushort, uint)[] { (16, 30), (48, 0x0810), (17, (uint)(0x7FF << 9)), (83, 3), (107, 1 | (5 << 5)), (39, 25), (0, 20) })
{
    Console.WriteLine($"desc[{id}]=0x{val:X} -> {db.PropertyDescription(0x5C, id, val)}");
}
Console.WriteLine("cand[188] = " + db.PropertyCandidateName(0x5C, 188));
Console.WriteLine("cand[39] = " + db.PropertyCandidateName(0x5C, 39));
Console.WriteLine("fmt test = " + MetaDatabase.CStringFormat("%+d%% 增强伤害 %d-%d", 30, 5, 10));

static uint Cn2(string s)
{
    uint d = 0;
    for (var k = 0; k < 4; ++k) d |= (uint)(k < s.Length ? s[k] : ' ') << (8 * k);
    return d;
}

// 3 字节键：用于 Runes.txt / gems.txt 等以“去掉尾部空格后的 3 字节”建表的映射
static uint Code3(string s)
{
    uint d = 0;
    for (var k = 0; k < 3; ++k) d |= (uint)(k < s.Length ? s[k] : ' ') << (8 * k);
    return d;
}
