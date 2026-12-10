using System;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;

namespace DiabloEdit.App.Dialogs
{
    /// <summary>
    /// 自绘深色消息框：替代系统 MessageBox（用户反馈的问题5——警告弹窗仍是系统白底样式）。
    /// 圆角、自绘标题栏（可拖动、可关闭）、按类型提供 1~3 个按钮，返回与 MessageBoxResult 对应结果。
    /// </summary>
    public partial class DarkMessageBox : Window
    {
        public MessageBoxResult Result { get; private set; } = MessageBoxResult.Cancel;

        private DarkMessageBox(string message, string caption, MessageBoxButton buttons, MessageBoxImage image)
        {
            InitializeComponent();
            Title = caption;
            txtCaption.Text = caption;
            txtMessage.Text = message;

            switch (image)
            {
                case MessageBoxImage.Error:
                    icoText.Text = "✕"; icoText.Foreground = Brush("#FF5D5D"); break;
                case MessageBoxImage.Warning:
                    icoText.Text = "!"; icoText.Foreground = Brush("#E0B341"); break;
                case MessageBoxImage.Question:
                    icoText.Text = "?"; icoText.Foreground = Brush("#5B9BFF"); break;
                default:
                    icoText.Text = "i"; icoText.Foreground = Brush("#7FC8A9"); break;
            }

            btn1.Click += (s, e) => CloseWith(First(buttons));
            btn2.Click += (s, e) => CloseWith(Second(buttons));
            btn3.Click += (s, e) => CloseWith(MessageBoxResult.Cancel);
            switch (buttons)
            {
                case MessageBoxButton.OK:
                    btn1.Content = UiText.Confirm; Show(btn1); break;
                case MessageBoxButton.OKCancel:
                    btn1.Content = UiText.Confirm; btn2.Content = UiText.Cancel; Show(btn1, btn2); break;
                case MessageBoxButton.YesNo:
                    btn1.Content = UiText.Yes; btn2.Content = UiText.No; Show(btn1, btn2);
                    Result = MessageBoxResult.No; break;
                case MessageBoxButton.YesNoCancel:
                    btn1.Content = UiText.Yes; btn2.Content = UiText.No; btn3.Content = UiText.Cancel;
                    Show(btn1, btn2, btn3); Result = MessageBoxResult.Cancel; break;
            }
        }

        private static MessageBoxResult First(MessageBoxButton b)
            => (b == MessageBoxButton.OK || b == MessageBoxButton.OKCancel) ? MessageBoxResult.OK : MessageBoxResult.Yes;
        private static MessageBoxResult Second(MessageBoxButton b)
            => (b == MessageBoxButton.OKCancel) ? MessageBoxResult.Cancel : MessageBoxResult.No;

        private void CloseWith(MessageBoxResult r)
        {
            Result = r;
            DialogResult = (r == MessageBoxResult.OK || r == MessageBoxResult.Yes);
            Close();
        }

        private static SolidColorBrush Brush(string hex)
            => new SolidColorBrush((Color)ColorConverter.ConvertFromString(hex));

        private static void Show(params Button[] bs)
        {
            foreach (var b in bs) b.Visibility = Visibility.Visible;
        }

        private void OnTitleDrag(object sender, MouseButtonEventArgs e)
        {
            if (e.ChangedButton == MouseButton.Left) DragMove();
        }
        private void OnClose(object sender, RoutedEventArgs e) { DialogResult = false; Close(); }

        /// <summary>等价 MessageBox.Show；以当前活动窗口或主窗口为 Owner。</summary>
        public static MessageBoxResult Show(string message, string caption,
            MessageBoxButton buttons = MessageBoxButton.OK, MessageBoxImage image = MessageBoxImage.None)
        {
            var dlg = new DarkMessageBox(message, caption, buttons, image);
            Window owner = null;
            if (Application.Current != null && Application.Current.Windows.Count > 0)
            {
                foreach (Window w in Application.Current.Windows)
                    if (w.IsActive) { owner = w; break; }
                if (owner == null) owner = Application.Current.MainWindow;
                if (owner != null && owner != dlg && owner.IsLoaded) dlg.Owner = owner;
            }
            dlg.ShowDialog();
            return dlg.Result;
        }
    }
}
