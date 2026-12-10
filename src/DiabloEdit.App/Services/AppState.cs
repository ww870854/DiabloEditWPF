using System;
using D2Save.Core;

namespace DiabloEdit.App
{
    /// <summary>
    /// 全局运行时状态：元数据库、当前人物、文件路径、语言索引。
    /// 对应原 MFC 工程的 ::theApp 全局对象与 CDiabloEdit2View 持有的 m_Character。
    /// </summary>
    public static class AppState
    {
        public static MetaDatabase Meta;
        public static string DataDir;
        public static string IconDir;

        /// <summary>当前打开的人物（未打开时为空人物）。</summary>
        public static CCharacter Character = new CCharacter();

        /// <summary>当前 .d2s 文件路径；空串表示尚未保存过。</summary>
        public static string PathName = string.Empty;

        /// <summary>是否为「已打开人物」状态（等同原 m_sTitle 非空）。</summary>
        public static bool HasCharacter => PathName.Length > 0;

        public static int LangIndex
        {
            get => Meta != null ? Meta.LangIndex : 1;
            set { if (Meta != null) Meta.LangIndex = value; }
        }

        public static int LangCount => 3;

        /// <summary>语言切换 / 数据重载后广播，界面据此刷新全部文本。</summary>
        public static event Action TextChanged;

        public static void RaiseTextChanged() => TextChanged?.Invoke();

        /// <summary>窗口标题（对应原 m_sTitle）：已打开人物时为其名，未打开时为空。</summary>
        public static string Title = string.Empty;

        /// <summary>是否处于「已载入人物」状态（对应原 m_sTitle.GetLength() > 0）。</summary>
        public static bool HasTitle => Title.Length > 0;

        /// <summary>最近一次保存时角色信息档（战网专家/普通登记）的同步结果说明。</summary>
        public static string LastHeroInfoNote = string.Empty;

        /// <summary>
        /// 把当前编辑器的状态收集回 CCharacter 后写入文件，并同步角色信息档的专家位。
        /// 战网存档的专家/普通由 .d2s 与同目录无扩展名角色信息档共同决定，两处必须一致。
        /// </summary>
        public static bool SaveTo(string path)
        {
            Character.WriteFile(path);
            PathName = path;
            LastHeroInfoNote = SyncHeroInfo(path);
            return true;
        }

        public static bool TrySaveTo(string path, out string error)
        {
            try
            {
                Character.WriteFile(path);
                PathName = path;
                LastHeroInfoNote = SyncHeroInfo(path);
                error = null;
                return true;
            }
            catch (Exception ex)
            {
                error = ex.Message;
                return false;
            }
        }

        /// <summary>
        /// 保存 .d2s 后同步战网角色信息档的专家位。
        /// 未勾选「启用战网修改」时直接跳过；启用时把配置的「角色信息路径 / 存档路径」
        /// 交给核心库定位（会在给定目录及其子目录、即账号子目录中查找），两项路径为空则按其 .d2s 路径自动推导。
        /// </summary>
        private static string SyncHeroInfo(string d2sPath)
        {
            if (!AppSettings.NetModeEnabled)
                return "战网修改未启用，已跳过角色信息档同步";
            HeroInfoSync.Sync(d2sPath, Character.IsHardcore(), out var note,
                Character.GetName(), AppSettings.HeroInfoPath, AppSettings.SavePath);
            return note ?? string.Empty;
        }

        public static bool OpenFrom(string path, out string error)
        {
            try
            {
                var ch = CCharacter.ReadFile(path);
                if (ch == null)
                {
                    error = "读取存档返回空对象。";
                    return false;
                }
                Character = ch;
                PathName = path;
                error = null;
                return true;
            }
            catch (Exception ex)
            {
                error = ex.Message;
                return false;
            }
        }

        public static void CloseFile()
        {
            Character = new CCharacter();
            PathName = string.Empty;
            Title = string.Empty;
        }
    }
}
