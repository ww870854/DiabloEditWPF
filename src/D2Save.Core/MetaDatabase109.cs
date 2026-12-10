using System.Globalization;
using System.Text;

namespace D2Save.Core;

/// <summary>
/// MetaDatabase 的 MOD（1.09 文本表）覆盖部分，对应原工程 CDiabloEdit2App 的
/// LoadItems109 / LoadAffixLevelReq109 / RegisterMissingItems109 / LoadUniqueNames109 /
/// LoadSetGroups109 / LoadRunes109 / LoadRunewords109 / Patch109ItemMeta /
/// LoadMagicNames109 / LoadPropNames109 / LoadProps109Override。
/// 所有文件都在数据目录下，缺失即静默跳过。
/// </summary>
public sealed partial class MetaDatabase
{
    /// <summary>按原工程 InitInstance 的顺序装载全部 MOD 覆盖表。</summary>
    private void LoadModTables109(string dir)
    {
        LoadItems109(dir);
        LoadAffixLevelReq109(dir);
        RegisterMissingItems109();
        LoadUniqueNames109(dir);
        LoadSetGroups109(dir);
        LoadRunes109(dir);
        LoadRunewords109(dir);
        Patch109ItemMeta();
        LoadMagicNames109(dir);
        LoadPropNames109(dir);
    }

    // ==================== props109.txt（属性位宽热校准） ====================

    private static void LoadPropsOverride(List<CPropertyMetaData> props, string dir)
    {
        var path = Path.Combine(dir, "props109.txt");
        if (!File.Exists(path)) return;
        foreach (var raw in File.ReadLines(path, Encoding.UTF8))
        {
            try
            {
                var line = raw;
                var cut = FirstIndexOfAny(line, new[] { '#', ';' });
                if (cut >= 0) line = line.Substring(0, cut);
                cut = line.IndexOf("//", StringComparison.Ordinal);
                if (cut >= 0) line = line.Substring(0, cut);
                line = line.Replace(' ', '\t');
                var p = FirstNotOf(line, " \t\r\n");
                if (p < 0) continue;
                var tokens = SplitTab(line.Substring(p));
                var tr = new TokReader2(tokens);
                var id = tr.Int();
                if (id < 0) continue;
                var fields = new List<CPropertyField>();
                for (;;)
                {
                    var bits = tr.Int();
                    var bse = tr.Int();
                    if (!tr.Ok) break;
                    fields.Add(new CPropertyField { Bits = bits, Base = bse, Min = 0, Max = 0 }.Normalize());
                }
                if (fields.Count == 0) continue;
                while (props.Count <= id) props.Add(new CPropertyMetaData());
                var pm = props[id];
                uint def = 0;
                if (!pm.Empty)
                {
                    pm.PinVersion(0x62, 0x5D);
                    def = pm.FindData(0x62).DefaultValue;
                }
                pm.AddData(new CPropertyMetaDataItem(0x5C, fields, def));
            }
            catch { /* 格式错误的行直接忽略 */ }
        }
    }

    // ==================== armor/weapons/misc/gems.txt ====================

    private bool LoadItems109(string dir)
    {
        LoadItems109Txt(Path.Combine(dir, "armor.txt"), 0);
        LoadItems109Txt(Path.Combine(dir, "weapons.txt"), 1);
        LoadItems109Txt(Path.Combine(dir, "misc.txt"), 2);
        LoadItems109Txt(Path.Combine(dir, "gems.txt"), 3);
        return true;
    }

    private bool LoadItems109Txt(string path, int iCat)
    {
        if (!File.Exists(path)) return false; // 没有这个文件就跳过
        var lines = File.ReadAllLines(path, Encoding.UTF8);
        if (lines.Length < 1) return false;
        var header = SplitTabRaw(lines[0]);
        int iCode = -1, iName = -1, iCompact = -1, iW = -1, iH = -1,
            iType = -1, iInv = -1, iComp = -1, iBaseReq = -1;
        for (var i = 0; i < header.Count; ++i)
        {
            var s = header[i].Trim();
            if (Eq(s, "code")) iCode = i;
            else if (Eq(s, "name")) iName = i;
            else if (Eq(s, "compactsave")) iCompact = i;
            else if (Eq(s, "invwidth")) iW = i;
            else if (Eq(s, "invheight")) iH = i;
            else if (Eq(s, "type")) iType = i;
            else if (Eq(s, "invfile")) iInv = i;
            else if (Eq(s, "component")) iComp = i;
            else if (Eq(s, "levelreq")) iBaseReq = i;
        }
        if (iCode < 0) return false;

        for (var li = 1; li < lines.Length; ++li)
        {
            var a = SplitTabRaw(lines[li]);
            if (iCode >= a.Count) continue;
            var sCode = a[iCode].Trim();
            if (sCode.Length == 0 || sCode.Length > 4) continue;
            var sName = (iName >= 0 && iName < a.Count) ? a[iName].Trim() : string.Empty;

            var dwType = CodeToDword(sCode);
            if (!MapItem109.TryGetValue(dwType, out var m)) { m = new Item109Meta(); MapItem109[dwType] = m; }
            m.Code = sCode;
            if (!m.NameSet) { m.Name = sName; m.NameSet = true; }
            m.Category = iCat;
            if (iW >= 0 && iW < a.Count) { var v = SafeAtoi(a[iW]); if (v > 0) m.Width = v; }
            if (iH >= 0 && iH < a.Count) { var v = SafeAtoi(a[iH]); if (v > 0) m.Height = v; }
            if (iCompact >= 0 && iCompact < a.Count) m.Compact = SafeAtoi(a[iCompact]) != 0;
            if (iType >= 0 && iType < a.Count) m.Type = a[iType].Trim();
            if (iInv >= 0 && iInv < a.Count) m.InvFile = a[iInv].Trim();
            if (iComp >= 0 && iComp < a.Count) { var v = SafeAtoi(a[iComp]); if (v > 0) m.Component = v; }
            if (iBaseReq >= 0 && iBaseReq < a.Count) m.LevelReq = SafeAtoi(a[iBaseReq]);
        }
        return true;
    }

    // ==================== MagicPrefix/Suffix.txt（词缀需求等级） ====================

    private bool LoadAffixLevelReq109(string dir)
    {
        var bP = LoadOne(Path.Combine(dir, "MagicPrefix.txt"), PrefixReq109);
        var bS = LoadOne(Path.Combine(dir, "MagicSuffix.txt"), SuffixReq109);
        return bP || bS;

        static bool LoadOne(string path, List<short> outV)
        {
            outV.Clear();
            if (!File.Exists(path)) return false;
            var lines = File.ReadAllLines(path, Encoding.UTF8);
            if (lines.Length < 1) return false;
            var header = SplitTabRaw(lines[0]);
            var iReq = -1;
            for (var i = 0; i < header.Count; ++i)
                if (Eq(header[i].Trim(), "levelreq")) { iReq = i; break; }
            if (iReq < 0) return false;
            for (var li = 1; li < lines.Length; ++li)
            {
                var a = SplitTabRaw(lines[li]);
                short req = 0;
                if (iReq < a.Count) req = (short)SafeAtoi(a[iReq]);
                outV.Add(req); // 按物理行序（0 基），含空 Name 行
            }
            return true;
        }
    }

    // ==================== 把缺失 code 注册进物品库 ====================

    private void RegisterMissingItems109()
    {
        if (_itemMetaData.Count == 0) _itemMetaData.Add(new List<CItemMetaData>());
        var uSec = _itemMetaData.Count - 1;

        foreach (var kv in MapItem109)
        {
            var dwType = kv.Key;
            if (_idToMetaData.ContainsKey(dwType)) continue; // 内置库已有，不覆盖
            var m = kv.Value;

            var sInv = m.InvFile ?? string.Empty;
            var bCharmCat = m.Component == 7 || sInv.Contains("mss") || sInv.Contains("ssd")
                            || sInv.Contains("lsd") || m.Type.Contains("cha");
            var bHeadCat = m.Type.Contains("head") || sInv.Contains("ne2");
            var bGemCat = m.Category == 3 || m.Type.Contains("gem")
                          || (m.Code.Length > 0 && m.Code[^1] == 'z');

            string sTpl = string.Empty;
            if (bCharmCat)
            {
                if (m.Height >= 3) sTpl = "cm3 ";
                else if (m.Height == 2) sTpl = "cm2 ";
                else sTpl = "cm1 ";
            }
            else if (bHeadCat) sTpl = "ne2 ";
            else if (bGemCat)
            {
                var cMid = m.Code.Length >= 2 ? m.Code[1] : 'r';
                if (cMid == 'd') sTpl = "gsw ";
                else if (cMid == 'h') sTpl = "gsb ";
                else if (cMid == 'q') sTpl = "gsg ";
                else sTpl = "gsr ";
            }

            var tpl = sTpl.Length == 0 ? null : ItemMetaData(CodeToDword(sTpl));
            var item = tpl != null ? CloneItem(tpl) : new CItemMetaData();
            item.TypeId = dwType;          // 覆盖成新 code
            item.NameIndex = 0;            // 底材名由 D2Item 走 MOD 表名
            item.Range = (byte)(((m.Width & 0x0F) << 4) | (m.Height & 0x0F));
            if (tpl == null)
            {
                item.PicIndex = 0; item.Equip = 0;
                item.Simple = m.Compact; item.Normal = false; item.White = false; item.IsNew = false;
                item.HasDef = m.Category == 0;
                item.HasDur = m.Category == 0 || m.Category == 1;
                item.IsStacked = false; item.HasMonsterID = false; item.IsCharm = false;
                item.SpellId = 0; item.IsUnique = false; item.IsCraft = false; item.IsGem = false;
                item.Damage1Min = item.Damage1Max = item.Damage2Min = item.Damage2Max = 0;
                item.iPadBits = 0; item.iPad = 0;
            }

            _itemMetaData[uSec].Add(item);
            _idToMetaData[dwType] = (uSec, _itemMetaData[uSec].Count - 1);
            SetMissingItem109.Add(dwType);
        }
    }

    // ==================== uniqueitems.txt / setitems.txt 名 ====================

    private bool LoadUniqueNames109(string dir)
    {
        // 1) names109zh.txt：tag -> { uid -> (英,简,繁) }
        var mapZhUnique = new Dictionary<uint, Name109>();
        var mapZhSet = new Dictionary<uint, Name109>();
        var zhPath = Path.Combine(dir, "names109zh.txt");
        if (File.Exists(zhPath))
        {
            var secSel = -1;
            foreach (var raw0 in ReadLinesNoBom(zhPath))
            {
                var raw = raw0;
                var a0 = FirstNotOf(raw, " \t");
                if (a0 < 0) continue;
                if (raw[a0] == '[')
                {
                    var tag = raw.Substring(a0);
                    if (tag == "[Unique]") secSel = 0;
                    else if (tag == "[Set]") secSel = 1;
                    continue;
                }
                if (secSel < 0) continue;
                var col = raw.Split('\t');
                if (col.Length < 2) continue;
                var uid = (uint)SafeAtoi(col[0]);
                var tr = new Name109();
                tr.V[0] = col.Length > 1 ? col[1] : string.Empty;
                tr.V[1] = col.Length > 2 ? col[2] : string.Empty;
                tr.V[2] = col.Length > 3 ? col[3] : string.Empty;
                if (secSel == 0) mapZhUnique[uid] = tr; else mapZhSet[uid] = tr;
            }
        }

        var tabs = new[]
        {
            ("uniqueitems.txt", LangSection.UNIQUE_ITEM_NAME),
            ("setitems.txt",    LangSection.SET_ITEM_NAME),
        };
        foreach (var (file, sec) in tabs)
        {
            var path = Path.Combine(dir, file);
            if (!File.Exists(path)) continue;
            var lines = File.ReadAllLines(path, Encoding.UTF8);
            if (lines.Length < 1) continue;
            var aCol = SplitTabRaw(lines[0]);
            int iName = -1, iLevelReq = -1, iCode = -1;
            for (var i = 0; i < aCol.Count; ++i)
            {
                var hdr = aCol[i].Trim();
                if (Eq(hdr, "name") && iName < 0) iName = i;
                if (Eq(hdr, "LevelReq")) iLevelReq = i;
                if (Eq(hdr, "code") && iCode < 0) iCode = i;
            }
            if (iName < 0) continue;

            var nSec = SectionSize(sec);
            var zh = sec == LangSection.UNIQUE_ITEM_NAME ? mapZhUnique : mapZhSet;
            uint idx = 0;
            for (var li = 1; li < lines.Length; ++li)
            {
                var cols = SplitTabRaw(lines[li]);
                var sName = iName < cols.Count ? cols[iName].Trim() : string.Empty;

                if (sec == LangSection.UNIQUE_ITEM_NAME && iLevelReq >= 0 && iLevelReq < cols.Count)
                {
                    var sReq = cols[iLevelReq].Trim();
                    var allDigit = sReq.Length > 0 && sReq.All(ch => ch >= '0' && ch <= '9');
                    if (allDigit) MapUniqueLevelReq109[idx] = (int)SafeAtoi(sReq);
                }
                if (sec == LangSection.UNIQUE_ITEM_NAME && iCode >= 0 && iCode < cols.Count)
                {
                    var sCode = cols[iCode].Trim();
                    if (sCode.Length == 3) MapUniqueCode109[idx] = CodeToDword(sCode);
                }
                if (Eq(sName, "Expansion")) continue; // 分节标记，不占行号

                if (sName.Length != 0)
                {
                    string sc = string.Empty, tc = string.Empty;
                    if (zh.TryGetValue(idx, out var z)) { sc = z.V[1]; tc = z.V[2]; }
                    var nm = new Name109 { V = { [0] = sName, [1] = sc, [2] = tc } };
                    if (idx < nSec)
                    {
                        var gi = (int)SectionToIndex(sec, idx);
                        if (gi < _saLanguage[0].Count) _saLanguage[0][gi] = nm.V[0];
                        if (!string.IsNullOrEmpty(nm.V[1]) && _saLanguage.Count > 1 && gi < _saLanguage[1].Count)
                            _saLanguage[1][gi] = nm.V[1];
                        if (!string.IsNullOrEmpty(nm.V[2]) && _saLanguage.Count > 2 && gi < _saLanguage[2].Count)
                            _saLanguage[2][gi] = nm.V[2];
                    }
                    else
                    {
                        if (sec == LangSection.UNIQUE_ITEM_NAME) MapUniqueName109[idx] = nm;
                        else MapSetName109[idx] = nm;
                    }
                }
                ++idx;
            }
        }
        return true;
    }

    // ==================== setitems.txt（整套汇总） ====================

    private bool LoadSetGroups109(string dir)
    {
        SetGroups109.Clear();
        MapPieceToSet.Clear();

        var mapGroupZh = new Dictionary<string, Name109>(StringComparer.OrdinalIgnoreCase);
        var mapPieceZh = new Dictionary<string, Name109>(StringComparer.OrdinalIgnoreCase);
        var zhPath = Path.Combine(dir, "names109zh.txt");
        if (File.Exists(zhPath))
        {
            var secSel = -1;
            foreach (var raw in ReadLinesNoBom(zhPath))
            {
                var a0 = FirstNotOf(raw, " \t");
                if (a0 < 0) continue;
                if (raw[a0] == '[')
                {
                    var tag = raw.Substring(a0);
                    secSel = tag switch
                    {
                        "[SetGroup]" => 2,
                        "[SetItem]" => 3,
                        "[Unique]" => 0,
                        "[Set]" => 1,
                        _ => -1,
                    };
                    continue;
                }
                if (secSel != 2 && secSel != 3) continue;
                var col = raw.Split('\t');
                if (col.Length < 2) continue;
                var key = col[0];
                var nm = new Name109 { V = { [0] = key, [1] = col.Length > 1 ? col[1] : string.Empty, [2] = col.Length > 2 ? col[2] : string.Empty } };
                if (secSel == 2) mapGroupZh[key] = nm; else mapPieceZh[key] = nm;
            }
        }

        var path = Path.Combine(dir, "setitems.txt");
        if (!File.Exists(path)) return false;
        var lines = File.ReadAllLines(path, Encoding.UTF8);
        var pieceCol = new[] { 6, 41, 76, 111, 146, 181 };
        var nameCol = new[] { 7, 42, 77, 112, 147, 182 };
        for (var li = 1; li < lines.Length; ++li)
        {
            var aCol = SplitTabRaw(lines[li]);
            if (aCol.Count < 1) continue;
            var sSetName = aCol[0].Trim();
            if (sSetName.Length == 0) continue;
            var grp = new SetGroup { SetEng = sSetName };
            if (mapGroupZh.TryGetValue(sSetName, out var gz)) { grp.SetSc = gz.V[1]; grp.SetTc = gz.V[2]; }
            for (var k = 0; k < 6; ++k)
            {
                if (pieceCol[k] >= aCol.Count) continue;
                var sCode = aCol[pieceCol[k]].Trim();
                if (sCode.Length != 3) continue;
                var pc = new SetPiece { Code = sCode };
                if (nameCol[k] < aCol.Count) pc.NameEng = aCol[nameCol[k]].Trim();
                if (mapPieceZh.TryGetValue(pc.NameEng, out var pz)) { pc.NameSc = pz.V[1]; pc.NameTc = pz.V[2]; }
                grp.Pieces.Add(pc);
            }
            if (grp.Pieces.Count == 0) continue;
            SetGroups109.Add(grp);
            var uGroupIdx = SetGroups109.Count - 1;
            foreach (var pc in grp.Pieces)
                MapPieceToSet[CodeToDword(pc.Code)] = uGroupIdx;
        }
        return true;
    }

    // ==================== gems.txt（符文属性） ====================

    private readonly struct GemCodeMap
    {
        public readonly string Code; public readonly ushort Stat; public readonly int Kind;
        public GemCodeMap(string c, ushort s, int k) { Code = c; Stat = s; Kind = k; }
    }

    private static readonly GemCodeMap[] GemCodeMapTable =
    {
        new("ac",31,0), new("ac%",16,0), new("ac-miss",32,0), new("att",19,0), new("att%",119,0),
        new("att-demon",123,0), new("att-undead",124,0), new("balance2",99,0), new("block",20,0),
        new("block2",102,0), new("crush",136,0), new("deadly",141,0), new("dex",2,0), new("enr",1,0),
        new("str",0,0), new("vit",3,0), new("hp",7,0), new("mana",9,0), new("hp%",76,0), new("mana%",77,0),
        new("ease",91,0), new("freeze",134,0), new("gold%",79,0), new("mag%",80,0), new("howl",112,0),
        new("light",89,0), new("knock",81,0), new("mana-kill",138,0), new("nofreeze",153,0),
        new("noheal",117,0), new("openwounds",135,0), new("red-dmg",34,0), new("red-mag",35,0),
        new("red-dmg%",36,0), new("reduce-ac",116,0), new("ignore-ac",115,0), new("dmg-to-mana",114,0),
        new("stamdrain",154,0), new("stupidity",113,0), new("swing2",93,0), new("res-cold",43,0),
        new("res-fire",39,0), new("res-ltng",41,0), new("res-pois",45,0), new("res-cold-max",44,0),
        new("res-fire-max",40,0), new("res-ltng-max",42,0), new("res-pois-max",46,0),
        new("dmg-demon",121,0), new("dmg-undead",122,0), new("dmg-min",21,0), new("dmg-max",22,0),
        new("dmg-fire",48,1), new("dmg-ltng",50,1), new("dmg-cold",54,1), new("dmg-pois",57,1),
        new("lifesteal",60,2), new("manasteal",62,3), new("res-all",33,4), new("dmg%",17,5),
        new("thorns",78,0), new("regen",7,0), new("regen-mana",27,0), new("indestruct",152,6),
    };

    private bool LoadRunes109(string dir)
    {
        ListRune109.Clear();
        MapRune109.Clear();

        var path = Path.Combine(dir, "gems.txt");
        if (!File.Exists(path)) return false;
        var lines = File.ReadAllLines(path, Encoding.UTF8);
        if (lines.Length < 1) return false;
        var header = SplitTabRaw(lines[0]);
        int iName = -1, iLetter = -1, iCode = -1;
        for (var i = 0; i < header.Count; ++i)
        {
            var s = header[i].Trim();
            if (Eq(s, "name")) iName = i;
            else if (Eq(s, "letter")) iLetter = i;
            else if (Eq(s, "code")) iCode = i;
        }
        if (iCode < 0) return false;

        for (var li = 1; li < lines.Length; ++li)
        {
            var a = SplitTabRaw(lines[li]);
            if (iCode >= a.Count) continue;
            var sCode = a[iCode].Trim();
            if (sCode.Length != 3 || sCode[0] != 'r') continue;
            var num = SafeAtoi(sCode.Substring(1));
            if (num < 1 || num > 33) continue;

            var e = new GemEntry109 { Code = sCode };
            if (iLetter >= 0 && iLetter < a.Count) e.Letter = a[iLetter].Trim();
            ReadGroup(a, 5, e.Weapon);
            ReadGroup(a, 17, e.Helm);
            ReadGroup(a, 29, e.Shield);

            ListRune109.Add(e);
            MapRune109[Code3Dword(sCode)] = e;
        }

        // 需求等级：misc.txt 的 levelreq
        var misc = Path.Combine(dir, "misc.txt");
        if (File.Exists(misc))
        {
            var ml = File.ReadAllLines(misc, Encoding.UTF8);
            if (ml.Length >= 1)
            {
                var mh = SplitTabRaw(ml[0]);
                int iCodeC = -1, iReqC = -1;
                for (var i = 0; i < mh.Count; ++i)
                {
                    var hc = mh[i].Trim();
                    if (Eq(hc, "code")) iCodeC = i;
                    else if (Eq(hc, "levelreq")) iReqC = i;
                }
                if (iCodeC >= 0 && iReqC >= 0)
                {
                    for (var li = 1; li < ml.Length; ++li)
                    {
                        var mc = SplitTabRaw(ml[li]);
                        if (iCodeC >= mc.Count) continue;
                        var sRC = mc[iCodeC].Trim();
                        if (sRC.Length != 3 || sRC[0] != 'r') continue;
                        if (MapRune109.TryGetValue(Code3Dword(sRC), out var rune) && iReqC < mc.Count)
                            rune.LevelReq = SafeAtoi(mc[iReqC]);
                    }
                }
            }
        }
        return true;

        void ReadGroup(List<string> col, int baseOff, GemMod109[] outMods)
        {
            for (var m = 0; m < 3; ++m)
            {
                var ic = baseOff + m * 4;
                if (ic >= col.Count) continue;
                var sCode = col[ic].Trim();
                if (sCode.Length == 0) continue;
                GemCodeMap? hit = null;
                var lc = sCode.ToLowerInvariant();
                foreach (var g in GemCodeMapTable) if (g.Code == lc) { hit = g; break; }
                if (hit == null) continue;
                var g2 = hit.Value;
                var gm = outMods[m];
                gm.WStat = g2.Stat; gm.NKind = g2.Kind;
                gm.Param = ic + 1 < col.Count ? SafeAtoi(col[ic + 1]) : 0;
                gm.Min = ic + 2 < col.Count ? SafeAtoi(col[ic + 2]) : 0;
                gm.Max = ic + 3 < col.Count ? SafeAtoi(col[ic + 3]) : 0;
            }
        }
    }

    // ==================== Runes.txt（符文之语） ====================

    private bool LoadRunewords109(string dir)
    {
        Runewords109.Clear();
        var path = Path.Combine(dir, "Runes.txt");
        if (!File.Exists(path)) return false;
        var lines = File.ReadAllLines(path, Encoding.UTF8);
        if (lines.Length < 1) return false;
        var header = SplitTabRaw(lines[0]);
        var iRune = new[] { -1, -1, -1, -1, -1, -1 };
        for (var i = 0; i < header.Count; ++i)
        {
            var s = header[i].Trim();
            for (var r = 0; r < 6; ++r)
                if (Eq(s, "Rune" + (r + 1))) iRune[r] = i;
        }

        for (var li = 1; li < lines.Length; ++li)
        {
            var a = SplitTabRaw(lines[li]);
            if (a.Count < 2) continue;
            var sName = a[1].Trim();
            if (sName.Length == 0) continue;
            var e = new RunewordEntry109 { NameEng = sName };
            for (var r = 0; r < 6; ++r)
                if (iRune[r] >= 0 && iRune[r] < a.Count)
                {
                    var sR = a[iRune[r]].Trim();
                    if (sR.Length != 0) e.Runes.Add(sR);
                }
            if (e.Runes.Count == 0) continue;
            Runewords109.Add(e);
        }

        // 中文名：英文<TAB>繁体<TAB>简体
        var zh = Path.Combine(dir, "runewords109zh.txt");
        if (File.Exists(zh))
        {
            foreach (var raw in ReadLinesNoBom(zh))
            {
                var p0 = FirstNotOf(raw, " \t");
                if (p0 < 0 || raw[p0] == '#') continue;
                var col = raw.Split('\t');
                if (col.Length == 0) continue;
                var eng = col[0];
                if (eng.Length == 0) continue;
                foreach (var rw in Runewords109)
                    if (Eq(rw.NameEng, eng))
                    {
                        if (col.Length >= 2) rw.NameTc = col[1];
                        if (col.Length >= 3) rw.NameSc = col[2];
                        break;
                    }
            }
        }
        return true;
    }

    /// <summary>按底材上已按顺序镶嵌的符文 code 序列反查符文之语。</summary>
    public RunewordEntry109 RunewordByRunes109(IReadOnlyList<string> codes)
    {
        if (codes == null || codes.Count == 0) return null;
        foreach (var rw in Runewords109)
        {
            if (rw.Runes.Count != codes.Count) continue;
            var same = true;
            for (var i = 0; i < codes.Count; ++i)
                if (!Eq(rw.Runes[i], codes[i])) { same = false; break; }
            if (same) return rw;
        }
        return null;
    }

    /// <summary>符文之语显示名：简体环境优先简体，否则繁体，最后英文。</summary>
    public string RunewordDisplayName109(RunewordEntry109 p)
    {
        if (p == null) return string.Empty;
        var cul = CultureInfo.CurrentUICulture;
        var isZh = cul.TwoLetterISOLanguageName == "zh";
        var traditional = isZh && (cul.Name.Contains("TW") || cul.Name.Contains("HK")
                                   || cul.Name.Contains("MO") || cul.Name.Contains("Hant"));
        // 非中文环境直接英文；简体优先简体名，繁体优先繁体名，缺失逐级回退，最终英文
        if (!isZh) return p.NameEng;
        if (traditional)
        {
            if (!string.IsNullOrEmpty(p.NameTc)) return p.NameTc;
            if (!string.IsNullOrEmpty(p.NameSc)) return p.NameSc;
            return p.NameEng;
        }
        if (!string.IsNullOrEmpty(p.NameSc)) return p.NameSc;
        if (!string.IsNullOrEmpty(p.NameTc)) return p.NameTc;
        return p.NameEng;
    }

    /// <summary>按 code（3 字节小端，不含尾部空格）取符文条目；找不到返回 null。对应原 RuneByCode109。</summary>
    public GemEntry109 RuneByCode109(uint code)
        => MapRune109.TryGetValue(code, out var e) ? e : null;

    /// <summary>底材需求等级；无该物品或未填时返回 -1（对应原 BaseLevelReq109）。</summary>
    public int BaseLevelReq109(uint code)
        => Item109MetaOf(code)?.LevelReq ?? -1;

    /// <summary>魔法前缀/后缀需求等级；id==0 或越界返回 -1（对应原 AffixLevelReq109）。</summary>
    public int AffixLevelReq109(uint id, bool prefix)
    {
        var tbl = prefix ? PrefixReq109 : SuffixReq109;
        if (id == 0 || id >= tbl.Count) return -1;
        return tbl[(int)id];
    }

    /// <summary>按部件 code（4 字节小端，含尾部空格）反查所属套装组；找不到返回 null。</summary>
    public SetGroup SetGroupByPieceCode(uint code)
        => MapPieceToSet.TryGetValue(code, out var i) && i < SetGroups109.Count ? SetGroups109[i] : null;

    // ==================== 1.09 物品图标/名字索引修正 ====================

    private void Patch109ItemMeta()
    {
        FixByCode(CodeToDword("0cw"), CodeToDword("3cv"));

        void FixByCode(uint want, uint reference)
        {
            if (!_idToMetaData.TryGetValue(want, out var iw)) return;
            if (!_idToMetaData.TryGetValue(reference, out var ir)) return;
            var w = _itemMetaData[iw.Section][iw.Index];
            var r = _itemMetaData[ir.Section][ir.Index];
            w.PicIndex = r.PicIndex;
            w.NameIndex = r.NameIndex;
        }
    }

    // ==================== magicnames109.txt（魔法前/后缀中文） ====================

    private bool LoadMagicNames109(string dir)
    {
        var path = Path.Combine(dir, "magicnames109.txt");
        if (!File.Exists(path)) return false;

        var mpPre = new Dictionary<string, (string Sc, string Tc)>(StringComparer.Ordinal);
        var mpSuf = new Dictionary<string, (string Sc, string Tc)>(StringComparer.Ordinal);
        var iSec = 0;
        foreach (var raw in ReadLinesNoBom(path))
        {
            var p = FirstNotOf(raw, " \t");
            if (p < 0) continue;
            if (raw[p] == '#') continue;
            if (string.CompareOrdinal(raw, p, "[Prefix]", 0, 8) == 0) { iSec = 1; continue; }
            if (string.CompareOrdinal(raw, p, "[Suffix]", 0, 8) == 0) { iSec = 2; continue; }
            if (iSec == 0) continue;
            var tab = raw.IndexOf('\t', p);
            if (tab < 0) continue;
            var e = tab; while (e > p && (raw[e - 1] == ' ' || raw[e - 1] == '\t')) --e;
            var q2 = tab + 1; while (q2 < raw.Length && (raw[q2] == ' ' || raw[q2] == '\t')) ++q2;
            var tab2 = raw.IndexOf('\t', q2);
            string segSC, segTC;
            if (tab2 < 0) { segSC = raw.Substring(q2); segTC = segSC; }
            else
            {
                segSC = raw.Substring(q2, tab2 - q2);
                var q3 = tab2 + 1; while (q3 < raw.Length && (raw[q3] == ' ' || raw[q3] == '\t')) ++q3;
                var tab3 = raw.IndexOf('\t', q3);
                segTC = raw.Substring(q3, tab3 < 0 ? raw.Length - q3 : tab3 - q3);
                if (segTC.Length == 0) segTC = segSC;
                if (segSC.Length == 0) segSC = segTC;
            }
            var sEn = raw.Substring(p, e - p).Trim();
            if (sEn.Length == 0 || (segSC.Length == 0 && segTC.Length == 0)) continue;
            if (iSec == 1) mpPre[sEn] = (segSC, segTC); else mpSuf[sEn] = (segSC, segTC);
        }

        Apply(LangSection.MAGIC_PREFIX, mpPre);
        Apply(LangSection.MAGIC_SUFFIX, mpSuf);
        return true;

        void Apply(LangSection sec, Dictionary<string, (string Sc, string Tc)> mp)
        {
            if (mp.Count == 0) return;
            var n = SectionSize(sec);
            for (uint idx = 0; idx < n; ++idx)
            {
                var gi = (int)SectionToIndex(sec, idx);
                if (gi >= _saLanguage[0].Count) continue;
                var sEn = _saLanguage[0][gi];
                if (!mp.TryGetValue(sEn, out var zh)) continue;
                for (var li = 1; li < _saLanguage.Count && li <= 2; ++li)
                {
                    if (gi >= _saLanguage[li].Count) continue;
                    var s = li == 1 ? zh.Sc : zh.Tc;
                    if (s.Length != 0) _saLanguage[li][gi] = s;
                }
            }
        }
    }

    // ==================== propsnames109.txt（属性名修正） ====================

    private bool LoadPropNames109(string dir)
    {
        var path = Path.Combine(dir, "propsnames109.txt");
        if (!File.Exists(path)) return false;
        var inProp = false;
        foreach (var raw in ReadLinesNoBom(path))
        {
            var p = FirstNotOf(raw, " \t");
            if (p < 0) continue;
            if (raw[p] == '#') continue;
            if (string.CompareOrdinal(raw, p, "[Prop]", 0, 6) == 0) { inProp = true; continue; }
            if (!inProp) continue;
            var col = raw.Split('\t');
            if (col.Length < 2) continue;
            var idv = SafeAtoi(col[0]);
            if (idv < 0) continue;
            var nm = new Name109
            {
                V =
                {
                    [0] = col[1],
                    [1] = col.Length > 2 ? col[2] : col[1],
                    [2] = col.Length > 3 ? col[3] : (col.Length > 2 ? col[2] : col[1]),
                }
            };
            MapPropName109[(uint)idv] = nm;
        }
        return true;
    }

    // ==================== 工具 ====================

    private static CItemMetaData CloneItem(CItemMetaData s)
    {
        var c = new CItemMetaData();
        Array.Copy(s.TypeName, c.TypeName, 4);
        c.PicIndex = s.PicIndex; c.NameIndex = s.NameIndex; c.Equip = s.Equip; c.Range = s.Range;
        c.Simple = s.Simple; c.Normal = s.Normal; c.White = s.White; c.IsNew = s.IsNew;
        c.HasDef = s.HasDef; c.HasDur = s.HasDur; c.IsStacked = s.IsStacked; c.HasMonsterID = s.HasMonsterID;
        c.IsCharm = s.IsCharm; c.SpellId = s.SpellId; c.IsUnique = s.IsUnique; c.IsCraft = s.IsCraft;
        c.IsGem = s.IsGem; c.Damage1Min = s.Damage1Min; c.Damage1Max = s.Damage1Max;
        c.Damage2Min = s.Damage2Min; c.Damage2Max = s.Damage2Max; c.iPadBits = s.iPadBits; c.iPad = s.iPad;
        return c;
    }

    private static uint CodeToDword(string code)
    {
        uint d = 0;
        for (var k = 0; k < 4; ++k)
        {
            var c = k < code.Length ? (byte)code[k] : (byte)' ';
            d |= (uint)c << (8 * k);
        }
        return d;
    }

    /// <summary>3 字节 code（不含尾部空格）转 uint；符文表/镶嵌符文 code 用这种形式，与原工程一致。</summary>
    private static uint Code3Dword(string code)
    {
        uint d = 0;
        for (var k = 0; k < 3; ++k)
            if (k < code.Length) d |= (uint)(byte)code[k] << (8 * k);
        return d;
    }

    private static bool Eq(string a, string b) => string.Equals(a, b, StringComparison.OrdinalIgnoreCase);

    /// <summary>按 '\t' 全量切分（保留空字段与末尾空段），对应 SplitTab109。</summary>
    private static List<string> SplitTabRaw(string s)
    {
        while (s.Length > 0 && s[^1] == '\r') s = s.Substring(0, s.Length - 1);
        return new List<string>(s.Split('\t'));
    }

    private static IEnumerable<string> ReadLinesNoBom(string path)
    {
        var all = File.ReadAllText(path, Encoding.UTF8);
        if (all.Length > 0 && all[0] == '\uFEFF') all = all.Substring(1);
        foreach (var line in all.Replace("\r\n", "\n").Replace('\r', '\n').Split('\n'))
            yield return line;
    }

    private static int FirstNotOf(string s, string set)
    {
        for (var i = 0; i < s.Length; ++i) if (set.IndexOf(s[i]) < 0) return i;
        return -1;
    }

    private static int FirstIndexOfAny(string s, char[] any)
    {
        for (var i = 0; i < s.Length; ++i) if (Array.IndexOf(any, s[i]) >= 0) return i;
        return -1;
    }

    /// <summary>props109.txt 用的精简字段游标。</summary>
    private sealed class TokReader2
    {
        private readonly List<string> _t;
        private int _i = -1;
        public bool Ok { get; private set; } = true;
        public TokReader2(List<string> t) { _t = t; }
        public int Int()
        {
            ++_i;
            Ok = _i < _t.Count;
            return Ok ? SafeAtoi(_t[_i]) : 0;
        }
    }
}
