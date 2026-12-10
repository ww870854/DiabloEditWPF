using System;
using System.IO;
using System.Text.Json;

namespace DiabloEdit.App
{
    /// <summary>
    /// 应用级配置：是否启用「战网修改」（保存 .d2s 后同步同目录的角色信息档专家位），
    /// 以及可选的「存档路径 / 角色信息路径」两个覆盖项。
    /// 这两项仅在勾选「启用战网修改」时生效；留空则按当前存档 .d2s 的路径自动推导。
    /// 配置持久化在程序目录的 settings.json，读写失败一律按默认值处理，不影响主流程。
    /// </summary>
    public static class AppSettings
    {
        /// <summary>是否启用战网修改（保存时同步角色信息档）。默认开启，与迁移版此前行为一致。</summary>
        public static bool NetModeEnabled { get; set; } = true;

        /// <summary>存档路径（.d2s 所在目录，或 .d2s 文件本身）；留空表示按当前存档自动推导。</summary>
        public static string SavePath { get; set; } = string.Empty;

        /// <summary>角色信息路径（角色信息档所在目录、其上级目录，或该文件本身）；留空表示按 .d2s 自动推导。</summary>
        public static string HeroInfoPath { get; set; } = string.Empty;

        internal class Model
        {
            public bool NetModeEnabled { get; set; } = true;
            public string SavePath { get; set; } = string.Empty;
            public string HeroInfoPath { get; set; } = string.Empty;
        }

        private static readonly JsonSerializerOptions Options =
            new JsonSerializerOptions { WriteIndented = true };

        private static string SettingsFile => Path.Combine(AppContext.BaseDirectory, "settings.json");

        /// <summary>载入配置；文件不存在或读取失败时保持默认值。</summary>
        public static void Load()
        {
            try
            {
                if (!File.Exists(SettingsFile)) return;
                var m = JsonSerializer.Deserialize<Model>(File.ReadAllText(SettingsFile));
                if (m == null) return;
                NetModeEnabled = m.NetModeEnabled;
                SavePath = m.SavePath ?? string.Empty;
                HeroInfoPath = m.HeroInfoPath ?? string.Empty;
            }
            catch
            {
                // 配置读取失败按默认值，不影响启动
            }
        }

        /// <summary>把当前配置写回程序目录 settings.json。</summary>
        public static void Save()
        {
            try
            {
                var m = new Model
                {
                    NetModeEnabled = NetModeEnabled,
                    SavePath = SavePath ?? string.Empty,
                    HeroInfoPath = HeroInfoPath ?? string.Empty,
                };
                File.WriteAllText(SettingsFile, JsonSerializer.Serialize(m, Options));
            }
            catch
            {
                // 配置写入失败不影响主流程
            }
        }
    }
}
