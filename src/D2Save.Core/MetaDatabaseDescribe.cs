using System.Globalization;
using System.Text;

namespace D2Save.Core;

/// <summary>
/// 属性描述文本生成，对应原工程 CDiabloEdit2App 的
/// PropertyDescription / PropertyCandidateName / PropertyParameters / CSFormat。
/// </summary>
public sealed partial class MetaDatabase
{
    private int Lang09 => (LangIndex >= 0 && LangIndex < 3) ? LangIndex : 1;

    /// <summary>按属性 id 与参数值生成描述串（对应 PropertyDescription(version,id,value)）。</summary>
    public string PropertyDescription(uint version, ushort id, uint value)
    {
        if (id >= PropertyNameSize) return CStringFormat("未知属性 #%u", (uint)id);
        var meta = PropertyMetaData(version, id);
        if (meta.Bits == 0) return CStringFormat("未知属性 #%u", (uint)id);

        var desc = PropertyName(id);
        var a = meta.Parse(value);
        while (a.Count < 4) a.Add(0);
        var nLang = Lang09;

        string FmtClassSkills(int lvl, string klass)
        {
            if (nLang == 0) return CStringFormat("+%d to %s Skill Levels", lvl, klass);
            if (nLang == 2) return CStringFormat("+%d %s技能等級", lvl, klass);
            return CStringFormat("+%d %s技能等级", lvl, klass);
        }

        if (version <= 0x5C)
        {
            var idToClass = new[] { 0, 3, 2, 1, 4 }; //83=ama, 84=pal, 85=nec, 86=sor, 87=bar
            if (id >= 83 && id <= 87) return FmtClassSkills(a[0], ClassName((uint)idToClass[id - 83]));
            if (id == 179 || id == 180) return FmtClassSkills(a[0], ClassName(id == 179 ? 5u : 6u));

            if ((id >= 107 && id <= 109) || (id >= 181 && id <= 187))
            {
                var p = ClassSkillName((uint)a[0]);
                var sSkill = p.Name;
                var sKlass = ClassName((uint)(p.ClassId < 0 ? 0 : p.ClassId));
                if (nLang == 0) return CStringFormat("+%d to %s (%s Only)", a[1], sSkill, sKlass);
                if (nLang == 2) return CStringFormat("+%d %s（%s 專用）", a[1], sSkill, sKlass);
                return CStringFormat("+%d %s（%s 专用）", a[1], sSkill, sKlass);
            }
            if (id == 126) return CStringFormat(desc, a[0], 0, 0, 0);

            var nFields = meta.Parse(value).Count;
            string One(string en, string sc, string tc) => CStringFormat(nLang == 0 ? en : (nLang == 2 ? tc : sc), a[0]);
            string Rng(string en, string sc, string tc)
            {
                var hi = nFields >= 2 ? a[1] : a[0];
                return CStringFormat(nLang == 0 ? en : (nLang == 2 ? tc : sc), a[0], hi);
            }
            switch (id)
            {
                case 17:
                    if (nFields >= 2 && a[0] != a[1])
                    {
                        if (nLang == 0) return CStringFormat("%+d%% / %+d%% Enhanced Damage", a[0], a[1]);
                        if (nLang == 2) return CStringFormat("%+d%% / %+d%% 增強傷害", a[0], a[1]);
                        return CStringFormat("%+d%% / %+d%% 增强伤害", a[0], a[1]);
                    }
                    return One("%+d%% Enhanced Damage", "%+d%% 增强伤害", "%+d%% 增強傷害");
                case 18: return One("%+d%% Min Enhanced Damage", "%+d%% 最小增强伤害", "%+d%% 最小增強傷害");
                case 48: return Rng("%+d - %d Fire Damage", "%+d - %d 火焰伤害", "%+d - %d 火焰傷害");
                case 49: return One("%+d Max Fire Damage", "%+d 最大火焰伤害", "%+d 最大火焰傷害");
                case 50: return Rng("%+d - %d Lightning Damage", "%+d - %d 闪电伤害", "%+d - %d 閃電傷害");
                case 51: return One("%+d Max Lightning Damage", "%+d 最大闪电伤害", "%+d 最大閃電傷害");
                case 52: return Rng("%+d - %d Magic Damage", "%+d - %d 魔法伤害", "%+d - %d 魔法傷害");
                case 53: return One("%+d Max Magic Damage", "%+d 最大魔法伤害", "%+d 最大魔法傷害");
                case 54: return Rng("%+d - %d Cold Damage", "%+d - %d 冰冷伤害", "%+d - %d 冰冷傷害");
                case 55: return One("%+d Max Cold Damage", "%+d 最大冰冷伤害", "%+d 最大冰冷傷害");
                case 56: return One("%+d Cold Length", "%+d 冻结持续时间", "%+d 凍結持續時間");
                case 57:
                    if (nFields >= 3)
                    {
                        var frames = a[2] & 0xFF;
                        var totMin = (a[0] * frames + 128) >> 8;
                        var totMax = (a[1] * frames + 128) >> 8;
                        var secs = frames / 25;
                        if (totMin == totMax)
                        {
                            if (nLang == 0) return CStringFormat("Adds %d Poison Damage Over %d Seconds", totMin, secs);
                            if (nLang == 2) return CStringFormat("加%d毒素傷害，持續時間%d秒", totMin, secs);
                            return CStringFormat("加%d毒素伤害，持续时间%d秒", totMin, secs);
                        }
                        if (nLang == 0) return CStringFormat("Adds %d-%d Poison Damage Over %d Seconds", totMin, totMax, secs);
                        if (nLang == 2) return CStringFormat("加%d-%d毒素傷害，持續時間%d秒", totMin, totMax, secs);
                        return CStringFormat("加%d-%d毒素伤害，持续时间%d秒", totMin, totMax, secs);
                    }
                    return Rng("%+d - %d Poison Damage", "%+d - %d 毒素伤害", "%+d - %d 毒素傷害");
                case 58: return One("%+d Max Poison Damage", "%+d 最大毒素伤害", "%+d 最大毒素傷害");
                case 59: return One("%+d Poison Length", "%+d 中毒持续时间", "%+d 中毒持續時間");
            }
        }

        // 技能页签加成 188~193（全局技能树编号）
        if (id >= 188 && id <= 193)
        {
            int tab, lvl;
            if (a.Count >= 2 && a[1] != 0) { tab = a[0] & 0x1F; lvl = a[1] & 0x1F; }
            else { var v10 = a[0] & 0x3FF; tab = v10 & 0x1F; lvl = (v10 >> 5) & 0x1F; }
            var klass = tab / CLASS_SKILL_TAB_SIZE;
            var tabInClass = tab % CLASS_SKILL_TAB_SIZE;
            if (klass < 0 || klass >= CLASS_NAME_SIZE)
            {
                if (nLang == 0) return CStringFormat("+%d Skill Tab Levels (unknown tab %d)", lvl, tab);
                if (nLang == 2) return CStringFormat("+%d 技能樹等級（未知頁籤 %d）", lvl, tab);
                return CStringFormat("+%d 技能树等级（未知页签 %d）", lvl, tab);
            }
            var sTab = ClassSkillTabName((uint)tabInClass, (uint)klass);
            var sKlass = ClassName((uint)klass);
            if (nLang == 0) return CStringFormat("+%d to %s (%s Only)", lvl, sTab, sKlass);
            return CStringFormat("+%d %s（限%s使用）", lvl, sTab, sKlass);
        }

        // 攻击/受击/击杀时施放技能 195~203
        if (id >= 195 && id <= 203)
        {
            var sSkill = ClassSkillName((uint)a[0]).Name;
            var grp = 0;
            if (id >= 198 && id <= 200) grp = 1;
            else if (id >= 201 && id <= 203) grp = 2;
            string[][] kEvt =
            {
                new[]{ "%d%% Chance to cast Level %d %s on attack", "攻击时有 %d%% 机率施放等级 %d %s", "攻擊時有 %d%% 機率施放等級 %d %s" },
                new[]{ "%d%% Chance to cast Level %d %s when struck", "被击中时有 %d%% 机率施放等级 %d %s", "被擊中時有 %d%% 機率施放等級 %d %s" },
                new[]{ "%d%% Chance to cast Level %d %s when you kill an enemy", "杀死敌人时有 %d%% 机率施放等级 %d %s", "殺死敵人時有 %d%% 機率施放等級 %d %s" },
            };
            return CStringFormat(kEvt[grp][nLang], a[2], a[1], sSkill);
        }

        // 聚气技能 204~213
        if (id >= 204 && id <= 213)
        {
            var sSkill = ClassSkillName((uint)a[0]).Name;
            if (nLang == 0) return CStringFormat("Level %d %s (%d/%d Charges)", a[1], sSkill, a[2], a[3]);
            if (nLang == 2) return CStringFormat("等級 %d %s（%d/%d 聚氣）", a[1], sSkill, a[2], a[3]);
            return CStringFormat("等级 %d %s（%d/%d 聚气）", a[1], sSkill, a[2], a[3]);
        }

        // 速度段 92~106（1.09 是数值型）
        if (id >= 92 && id <= 106)
        {
            var sSpeed = StripTierSuffix(desc);
            return CStringFormat(sSpeed, a[0]);
        }

        switch (id)
        {
            case 83: return CStringFormat(desc, a[1], ClassName((uint)a[0]));
            case 97:
            case 151: return CStringFormat(desc, a[1], ClassSkillName((uint)a[0]).Name);
            case 98: return CStringFormat(desc, (1 <= a[0] && a[0] <= 5 ? Msg((uint)(4 + a[0])) : Msg(10)));
            case 107:
                {
                    var p = ClassSkillName((uint)a[0]);
                    return CStringFormat(desc, a[1], p.Name, ClassName((uint)(p.ClassId < 0 ? 0 : p.ClassId)));
                }
            case 112: a[0] = a[0] * 100 / 127; break;
            case 114:
                {
                    var d114 = desc.Replace("-%d", "%+d");
                    return CStringFormat(d114, a[0]);
                }
            case 126: (a[0], a[1]) = (a[1], a[0]); break;
            case 155:
            case 179:
            case 180: return CStringFormat(desc, a[1], MonsterName((uint)a[0]));
            case 195: case 196: case 197: case 198: case 199: case 200: case 201: case 202: case 203:
                return CStringFormat(desc, a[2], a[1], ClassSkillName((uint)a[0]).Name);
            case 204: case 205: case 206: case 207: case 208: case 209: case 210: case 211: case 212: case 213:
                return CStringFormat(desc, a[1], ClassSkillName((uint)a[0]).Name, a[2], a[3]);
            case 214: case 215: case 216: case 217: case 218: case 219: case 220: case 221: case 222: case 223:
            case 226: case 227: case 228: case 229: case 230: case 231: case 232: case 233: case 234: case 235:
            case 236: case 237: case 238: case 239: case 240: case 241: case 242: case 243: case 244: case 245:
            case 246: case 247: case 248: case 249: case 250:
                return CStringFormat(desc, a[0] / 8.0);
            case 224:
            case 225: return CStringFormat(desc, a[0] / 2.0);
            case 252:
            case 253: if (a[0] != 0) a[0] = 100 / a[0]; break;
            case 268: case 269: case 270: case 271: case 272: case 273: case 274: case 275: case 276: case 277:
            case 278: case 279: case 280: case 281: case 282: case 283: case 284: case 285: case 286: case 287:
            case 288: case 289: case 290: case 291: case 292: case 293: case 294: case 295: case 296: case 297:
            case 298: case 299: case 300: case 301: case 302: case 303:
                return CStringFormat(desc, a[1], a[2], TimeName((uint)a[0]));
            case 305: case 306: case 307: case 308: case 333: case 334: case 335: case 336:
                a[0] = -a[0]; break;
        }
        return CStringFormat(desc, a[0], a[1], a[2], a[3]);
    }

    /// <summary>按默认值生成描述（对应 PropertyDescription(version,id)）。</summary>
    public string PropertyDescription(uint version, ushort id)
        => PropertyDescription(version, id, PropertyMetaData(version, id).DefaultValue);

    /// <summary>候选列表用名：只描述属性本身，不代入数值（对应 PropertyCandidateName）。</summary>
    public string PropertyCandidateName(uint version, ushort id)
    {
        var nLang = Lang09;
        if (version <= 0x5C)
        {
            var idToClass = new[] { 0, 3, 2, 1, 4 };
            if (id >= 83 && id <= 87)
            {
                var sK = ClassName((uint)idToClass[id - 83]);
                return nLang == 0 ? "+N " + sK + " Skill Levels" : "+N " + sK + "技能等级";
            }
            if (id == 179 || id == 180)
            {
                var sK = ClassName(id == 179 ? 5u : 6u);
                return nLang == 0 ? "+N " + sK + " Skill Levels" : "+N " + sK + "技能等级";
            }
            if ((id >= 107 && id <= 109) || (id >= 181 && id <= 187))
                return nLang == 0 ? "+N to a Single Skill (Class Only)" : "+N 某单项技能（职业专用）";
            if (id >= 188 && id <= 193)
            {
                if (nLang == 0)
                    return id == 188 ? "+N to a Skill Tab (pick class/tree)"
                                     : CStringFormat("Skill Tab slot #%d (unused in v1.09 items)", (int)id - 187);
                return id == 188 ? "+N 技能树（选择职业/系）"
                                 : CStringFormat("技能槽 #%d（1.09 物品不使用）", (int)id - 187);
            }
            if (id >= 195 && id <= 203)
                return nLang == 0 ? "Chance to Cast a Skill (skill/lvl/%)" : "概率施放技能（技能/等级/几率）";
            if (id >= 204 && id <= 213)
                return nLang == 0 ? "Charged Skill (skill/lvl/count)" : "聚气技能（技能/等级/次数）";
        }

        var s = PropertyName(id);
        if (string.IsNullOrEmpty(s)) return CStringFormat("未知属性 #%u", (uint)id);
        s = s.Replace("%+d", "N").Replace("%d", "N");
        if (version <= 0x5C && id >= 92 && id <= 106) s = StripTierSuffix(s);
        return s;
    }

    /// <summary>取属性的参数（值/最小/最大），对应 PropertyParameters。</summary>
    public List<PropParam> PropertyParameters(uint version, ushort id, uint value)
    {
        var ret = new List<PropParam>();
        var meta = PropertyMetaData(version, id);
        foreach (var t in meta.GetParams(value))
            ret.Add(new PropParam { Value = t.Value, Min = t.Min, Max = t.Max });
        return ret;
    }

    private static string StripTierSuffix(string s)
    {
        s = s.Replace("·一档", "").Replace("·一檔", "");
        s = s.Replace("·二档", "").Replace("·二檔", "");
        s = s.Replace("·三档", "").Replace("·三檔", "");
        s = s.Replace(" (I)", "").Replace(" (II)", "").Replace(" (III)", "");
        return s;
    }

    /// <summary>C 风格格式化（对应原工程的 CString::Format）。</summary>
    public static string CStringFormat(string fmt, params object[] args)
    {
        if (string.IsNullOrEmpty(fmt)) return string.Empty;
        var sb = new StringBuilder(fmt.Length + 16);
        var ai = 0;
        for (var i = 0; i < fmt.Length; ++i)
        {
            var c = fmt[i];
            if (c != '%') { sb.Append(c); continue; }
            if (i + 1 >= fmt.Length) { sb.Append('%'); break; }
            var j = i + 1;
            var plus = false; var minus = false; var zero = false;
            for (; j < fmt.Length; ++j)
            {
                var f = fmt[j];
                if (f == '+') plus = true;
                else if (f == '-') minus = true;
                else if (f == '0') zero = true;
                else if (f == ' ' || f == '#') { }
                else break;
            }
            var width = 0;
            while (j < fmt.Length && fmt[j] >= '0' && fmt[j] <= '9') { width = width * 10 + (fmt[j] - '0'); ++j; }
            var prec = -1;
            if (j < fmt.Length && fmt[j] == '.')
            {
                ++j; prec = 0;
                while (j < fmt.Length && fmt[j] >= '0' && fmt[j] <= '9') { prec = prec * 10 + (fmt[j] - '0'); ++j; }
            }
            if (j >= fmt.Length) { sb.Append(fmt.Substring(i)); break; }
            var conv = fmt[j];
            i = j;
            if (conv == '%') { sb.Append('%'); continue; }

            var arg = ai < args.Length ? args[ai] : null;
            ++ai;
            string text;
            switch (conv)
            {
                case 'd':
                case 'i':
                    {
                        long v;
                        if (arg is double dd)
                        {
                            if (Math.Abs(dd - Math.Round(dd)) < 1e-9) v = (long)Math.Round(dd);
                            else { text = (plus && dd >= 0 ? "+" : "") + dd.ToString("0.##", CultureInfo.InvariantCulture); Pad(sb, text, width, minus, zero); continue; }
                        }
                        else v = ToLong(arg);
                        text = (plus && v >= 0 ? "+" : "") + v.ToString(CultureInfo.InvariantCulture);
                        Pad(sb, text, width, minus, zero);
                        continue;
                    }
                case 'u':
                    {
                        var v = (ulong)ToLong(arg);
                        text = v.ToString(CultureInfo.InvariantCulture);
                        Pad(sb, text, width, minus, zero);
                        continue;
                    }
                case 'x':
                    text = ToLong(arg).ToString("x");
                    Pad(sb, text, width, minus, zero);
                    continue;
                case 'X':
                    text = ToLong(arg).ToString("X");
                    Pad(sb, text, width, minus, zero);
                    continue;
                case 'c':
                    sb.Append((char)ToLong(arg));
                    continue;
                case 's':
                    text = arg as string ?? (arg?.ToString() ?? string.Empty);
                    Pad(sb, text, width, minus, zero);
                    continue;
                case 'f':
                    {
                        text = ToDouble(arg).ToString(prec >= 0 ? "F" + prec : "F6", CultureInfo.InvariantCulture);
                        Pad(sb, text, width, minus, zero);
                        continue;
                    }
                // %g / %e 浮点转换（对应 CString::FormatV 的 %g、%G、%e、%E）。
                // “以角色等级决定”系列（id 214~250 传 a[0]/8，224/225 传 a[0]/2）
                // 的属性模板用 %g 占位，C 语言默认 6 位有效数字、自动选择定点/科学计数，
                // .NET 的 "G6" 与之等价；显式 %+ 需自行补正号（G/E 格式串不强制加号）。
                case 'g':
                case 'G':
                case 'e':
                case 'E':
                    {
                        var dv = ToDouble(arg);
                        string gfmt;
                        if (conv == 'e' || conv == 'E')
                            gfmt = (conv == 'e' ? "e" : "E") + (prec >= 0 ? prec.ToString(CultureInfo.InvariantCulture) : "6");
                        else
                            gfmt = (conv == 'g' ? "G" : "G") + (prec >= 0 ? prec.ToString(CultureInfo.InvariantCulture) : "6");
                        text = dv.ToString(gfmt, CultureInfo.InvariantCulture);
                        if (plus && dv >= 0 && (text.Length == 0 || text[0] != '-')) text = "+" + text;
                        Pad(sb, text, width, minus, zero);
                        continue;
                    }
                default:
                    sb.Append('%').Append(conv);
                    continue;
            }
        }
        return sb.ToString();
    }

    private static void Pad(StringBuilder sb, string text, int width, bool minus, bool zero)
    {
        if (width <= text.Length) { sb.Append(text); return; }
        var padLen = width - text.Length;
        if (minus) { sb.Append(text); sb.Append(' ', padLen); }
        else if (zero) { sb.Append('0', padLen); sb.Append(text); }
        else { sb.Append(' ', padLen); sb.Append(text); }
    }

    private static long ToLong(object o)
    {
        if (o == null) return 0;
        if (o is int i) return i;
        if (o is long l) return l;
        if (o is uint u) return u;
        if (o is short s) return s;
        if (o is ushort us) return us;
        if (o is byte b) return b;
        if (o is double d) return (long)d;
        if (o is float f) return (long)f;
        return 0;
    }

    private static double ToDouble(object o)
    {
        if (o == null) return 0;
        if (o is double d) return d;
        if (o is float f) return f;
        return ToLong(o);
    }
}
