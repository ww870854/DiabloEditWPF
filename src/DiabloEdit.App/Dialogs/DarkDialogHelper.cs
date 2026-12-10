using System.Windows;
using System.Windows.Input;
using System.Windows.Media;

namespace DiabloEdit.App.Dialogs
{
    /// <summary>
    /// 自绘深色对话框的通用行为：标题栏拖动、关闭、按 RootBorder 实际尺寸做圆角裁剪。
    /// 各对话框在构造函数里调用 Enable(rootBorder) 即可。
    /// </summary>
    internal static class DarkDialogHelper
    {
        /// <summary>标题栏按下拖动。供 XAML 的 MouseLeftButtonDown 直接绑定。</summary>
        public static void OnCaptionDrag(MouseButtonEventArgs e)
        {
            if (e.ChangedButton == MouseButton.Left && e.ButtonState == MouseButtonState.Pressed)
            {
                try { (e.Source as DependencyObject)?.GetWindow()?.DragMove(); }
                catch { /* 非拖拽时机忽略 */ }
            }
        }

        private static Window GetWindow(this DependencyObject d)
        {
            while (d != null && !(d is Window)) d = VisualTreeHelper.GetParent(d);
            return d as Window;
        }

        /// <summary>按实际尺寸给根 Border 加圆角裁剪；窗口尺寸变化时自动重算。</summary>
        public static void EnableClip(Window window, FrameworkElement root, double radius = 10)
        {
            void Apply()
            {
                if (root == null || root.ActualWidth <= 0 || root.ActualHeight <= 0) return;
                var geometry = new RectangleGeometry(
                    new Rect(0, 0, root.ActualWidth, root.ActualHeight), radius, radius);
                geometry.Freeze();
                root.Clip = geometry;
            }

            window.SourceInitialized += (s, e) => Apply();
            window.Loaded += (s, e) => Apply();
            window.SizeChanged += (s, e) => Apply();
        }
    }
}
