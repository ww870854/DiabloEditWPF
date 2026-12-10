using System.Windows;
using D2Save.Core;
using DiabloEdit.App.Dialogs;

namespace DiabloEdit.App
{
    /// <summary>
    /// 提示框辅助：标题文案取自语言表的 OTHER_MSG 段（对应原 theApp.MsgWarning/MsgError/MsgNoTitle）。
    /// </summary>
    public static class Ui
    {
        public static string Warning => AppState.Meta?.Msg(1) ?? "警告";
        public static string Error => AppState.Meta?.Msg(2) ?? "错误";
        public static string NoTitle => AppState.Meta?.Msg(3) ?? "未命名";

        /// <summary>
        /// 把原版 MFC 菜单助记符转成 WPF 可显示文本。
        /// 语言表里是 “文件(&amp;F)” 这种 MFC 写法：WPF 的助记符前缀是下划线，
        /// 直接显示会把 '&amp;' 原样露出来（用户反馈的问题6）。
        /// 规则：&amp;&amp; → 字面 '&amp;'；&amp;X → 去掉 '&amp;'（括号保留，故显示为“文件(F)”，不产生多余下划线）；其余 '&amp;' 删除。
        /// </summary>
        public static string Mnemonic(string s)
        {
            if (string.IsNullOrEmpty(s)) return s;
            var sb = new System.Text.StringBuilder(s.Length);
            for (int i = 0; i < s.Length; i++)
            {
                if (s[i] == '&')
                {
                    if (i + 1 < s.Length && s[i + 1] == '&') { sb.Append('&'); i++; }
                    // & 后跟字母：丢弃 &，字母原样保留（括号仍在）
                    else if (i + 1 < s.Length && char.IsLetterOrDigit(s[i + 1])) { /* skip & */ }
                    // 末尾孤立 & 或转义，丢弃
                }
                else sb.Append(s[i]);
            }
            return sb.ToString();
        }

        public static void ShowError(string msg)
            => DarkMessageBox.Show(msg, Error, MessageBoxButton.OK, MessageBoxImage.Error);

        public static void ShowWarning(string msg)
            => DarkMessageBox.Show(msg, Warning, MessageBoxButton.OK, MessageBoxImage.Warning);

        public static bool Confirm(string msg)
            => DarkMessageBox.Show(msg, Warning, MessageBoxButton.YesNo, MessageBoxImage.Question)
               == MessageBoxResult.Yes;

        /// <summary>三态确认：Yes=保存、No=不保存、Cancel=取消。</summary>
        public static MessageBoxResult ConfirmSave(string msg)
            => DarkMessageBox.Show(msg, Warning, MessageBoxButton.YesNoCancel, MessageBoxImage.Question);

        /// <summary>把语言表里的格式化占位（如 %s / %d）替换为参数，对应原 CSFormat。</summary>
        public static string Format(string fmt, params object[] args)
        {
            if (string.IsNullOrEmpty(fmt)) return fmt;
            var s = fmt;
            foreach (var a in args)
            {
                var idx = s.IndexOf('%');
                if (idx < 0 || idx + 1 >= s.Length) break;
                // 跳过 %%，找到真正占位
                while (idx >= 0 && idx + 1 < s.Length && s[idx + 1] == '%')
                    idx = s.IndexOf('%', idx + 2);
                if (idx < 0 || idx + 1 >= s.Length) break;
                var end = idx + 2;
                while (end < s.Length && (char.IsDigit(s[end]) || s[end] == '-' || s[end] == '+' ||
                       s[end] == '.' || s[end] == 'l' || s[end] == 'h' || s[end] == 'u' ||
                       s[end] == 's' || s[end] == 'd' || s[end] == 'i' || s[end] == 'c' ||
                       s[end] == 'f' || s[end] == 'x' || s[end] == 'X'))
                    ++end;
                s = s.Substring(0, idx) + a + s.Substring(end);
            }
            return s;
        }
    }
}
