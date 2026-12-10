using System;
using System.Collections.Generic;
using System.IO;

namespace D2Save.Core
{
    /// <summary>
    /// 战网 / 私服客户端除 .d2s 外，还会为每个角色额外保存一份「角色信息档」：
    /// 192 字节、头部魔数 0x12345678、无扩展名，文件名通常与 .d2s 基名（或角色内名）相同。
    /// 该文件偏移 0xB4 的低字节含专家级标志位（bit2 = 0x04），取值应与 .d2s 头部偏移 0x24
    /// 的 CharType 一致。只改 .d2s 而不同步此文件时，客户端仍按旧模式登记角色，进游戏会出现
    /// 「专家级人物无法加入普通游戏」之类的提示。本类负责把两处同步，使专家 / 普通可双向转换。
    /// 单机存档目录没有该文件，此时同步静默跳过，不影响正常使用。
    ///
    /// 位置说明：战网 / 私服通常不把该文件放在 .d2s 同目录，而是放在存档目录下的
    /// 「账号子目录」中（每个战网账号一个子目录，角色存档在更上一层）。因此定位时会在候选目录
    /// 本层按文件名查找，找不到再递归其子目录，以覆盖账号子目录的情形。
    /// </summary>
    public static class HeroInfoSync
    {
        /// <summary>角色信息档固定长度（字节）。</summary>
        public const int FileSize = 192;

        /// <summary>角色信息档头部魔数（小端 0x12345678，文件内字节序为 78 56 34 12）。</summary>
        public const uint Magic = 0x12345678;

        /// <summary>专家级标志位所在偏移。</summary>
        public const int FlagOffset = 0xB4;

        /// <summary>专家级标志位掩码（同 .d2s 的 CharType bit2）。</summary>
        public const byte HardcoreMask = 0x04;

        /// <summary>向子目录递归查找的最大深度（0 表示只在给定目录本层查找）。账号子目录一般 1~2 层。</summary>
        private const int MaxSubDirDepth = 3;

        /// <summary>由 .d2s 路径推导同目录下的角色信息档路径（同基名、无扩展名）。</summary>
        public static string ResolvePath(string d2sPath)
        {
            if (string.IsNullOrEmpty(d2sPath)) return null;
            var baseName = Path.GetFileNameWithoutExtension(d2sPath);
            if (string.IsNullOrEmpty(baseName)) return null;
            var dir = Path.GetDirectoryName(d2sPath);
            if (string.IsNullOrEmpty(dir)) dir = ".";
            return Path.Combine(dir, baseName);
        }

        /// <summary>判断给定路径是否为合法的角色信息档（长度 192 且头部魔数匹配）。</summary>
        public static bool IsHeroInfoFile(string path)
        {
            try
            {
                if (string.IsNullOrEmpty(path) || !File.Exists(path)) return false;
                if (new FileInfo(path).Length != FileSize) return false;
                using (var fs = File.OpenRead(path))
                {
                    var hdr = new byte[4];
                    if (fs.Read(hdr, 0, 4) != 4) return false;
                    return BitConverter.ToUInt32(hdr, 0) == Magic;
                }
            }
            catch
            {
                return false;
            }
        }

        /// <summary>
        /// 把角色信息档的专家位同步为与 .d2s 一致。只改动 0xB4 的 bit2，保留该字节其余位。
        /// 定位顺序：显式配置的「角色信息路径」→ 显式配置的「存档路径」→ .d2s 同目录。
        /// 每一处都先在当前位置按候选名查找，再递归子目录（覆盖战网把信息档放进账号子目录的情形）。
        /// 找不到合法角色信息档时返回 false 并给出说明，但不算错误（单机模式属正常情况）。
        /// </summary>
        /// <param name="d2sPath">刚保存的 .d2s 路径。</param>
        /// <param name="hardcore">.d2s 当前是否为专家级。</param>
        /// <param name="note">结果说明，供界面提示。</param>
        /// <param name="charName">角色内名，作为文件名兜底匹配，可为空。</param>
        /// <param name="heroInfoPath">用户配置的角色信息档路径（所在目录、其上级目录，或该文件本身），可为空。</param>
        /// <param name="savePath">用户配置的存档路径（目录或 .d2s 文件），可为空。</param>
        /// <returns>是否完成同步。</returns>
        public static bool Sync(string d2sPath, bool hardcore, out string note,
            string charName = null, string heroInfoPath = null, string savePath = null)
        {
            note = null;
            try
            {
                var names = CollectNames(d2sPath, charName);

                // 1) 显式配置的角色信息路径：填了就以它为准，无效时明确提示而非静默跳过
                if (!string.IsNullOrEmpty(heroInfoPath))
                {
                    var configured = FindHeroInfoFile(heroInfoPath, names);
                    if (configured == null)
                    {
                        note = "配置的角色信息路径无效，已跳过同步";
                        return false;
                    }
                    return ApplyFlag(configured, hardcore, out note);
                }

                // 2) 显式配置的存档路径：仅作定位线索，没找到时继续走自动推导
                if (!string.IsNullOrEmpty(savePath))
                {
                    var configured = FindHeroInfoFile(savePath, names);
                    if (configured != null)
                        return ApplyFlag(configured, hardcore, out note);
                }

                // 3) 与 .d2s 同目录（含其账号子目录）
                var dir = Path.GetDirectoryName(d2sPath);
                if (string.IsNullOrEmpty(dir)) dir = ".";
                var autoPath = FindInDirectory(dir, names, 0);
                if (autoPath != null)
                    return ApplyFlag(autoPath, hardcore, out note);

                note = "未发现角色信息档，已跳过（单机模式属正常）";
                return false;
            }
            catch (Exception ex)
            {
                note = "角色信息档同步失败：" + ex.Message;
                return false;
            }
        }

        /// <summary>候选文件基名：.d2s 基名与角色内名（去重、忽略大小写），用于在目录中匹配文件名。</summary>
        private static string[] CollectNames(string d2sPath, string charName)
        {
            var list = new List<string>();
            void Add(string s)
            {
                if (string.IsNullOrEmpty(s)) return;
                foreach (var x in list)
                    if (string.Equals(x, s, StringComparison.OrdinalIgnoreCase)) return;
                list.Add(s);
            }
            if (!string.IsNullOrEmpty(d2sPath))
                Add(Path.GetFileNameWithoutExtension(d2sPath));
            Add(charName);
            return list.ToArray();
        }

        /// <summary>
        /// 在给定位置查找角色信息档：位置是文件时直接校验（若是 .d2s 则以其所在目录为起点），
        /// 是目录时先查本层、再递归子目录。找不到返回 null。
        /// </summary>
        private static string FindHeroInfoFile(string location, string[] names)
        {
            if (string.IsNullOrEmpty(location)) return null;

            if (File.Exists(location))
            {
                if (IsHeroInfoFile(location)) return location;
                if (location.EndsWith(".d2s", StringComparison.OrdinalIgnoreCase))
                {
                    var dir = Path.GetDirectoryName(location);
                    if (string.IsNullOrEmpty(dir)) dir = ".";
                    return FindInDirectory(dir, names, 0);
                }
                return null;
            }

            if (Directory.Exists(location))
                return FindInDirectory(location, names, 0);

            return null;
        }

        /// <summary>在目录本层按候选名查找合法角色信息档，未命中再递归子目录（深度受限）。</summary>
        private static string FindInDirectory(string dir, string[] names, int depth)
        {
            if (string.IsNullOrEmpty(dir)) return null;

            // 本层：按 .d2s 基名 / 角色内名精确匹配
            foreach (var name in names)
            {
                var p = Path.Combine(dir, name);
                if (IsHeroInfoFile(p)) return p;
            }

            if (depth >= MaxSubDirDepth) return null;

            try
            {
                foreach (var sub in Directory.EnumerateDirectories(dir))
                {
                    var hit = FindInDirectory(sub, names, depth + 1);
                    if (hit != null) return hit;
                }
            }
            catch
            {
                // 个别子目录无权限 / 被占用时忽略，继续其余目录
            }
            return null;
        }

        /// <summary>把专家位写到给定的角色信息档；首次改动前备份 .bak，已一致时不写入。</summary>
        private static bool ApplyFlag(string heroPath, bool hardcore, out string note)
        {
            var bytes = File.ReadAllBytes(heroPath);
            var cur = bytes[FlagOffset];
            var want = hardcore ? (byte)(cur | HardcoreMask) : (byte)(cur & ~HardcoreMask);
            if (cur == want)
            {
                note = "角色信息档专家位已一致";
                return true;
            }

            // 首次改动前备份一份原文件，便于回滚
            var bak = heroPath + ".bak";
            if (!File.Exists(bak)) File.Copy(heroPath, bak, false);

            bytes[FlagOffset] = want;
            File.WriteAllBytes(heroPath, bytes);
            note = string.Format("角色信息档专家位 0xB4 已同步：0x{0:X2} -> 0x{1:X2}", cur, want);
            return true;
        }
    }
}
