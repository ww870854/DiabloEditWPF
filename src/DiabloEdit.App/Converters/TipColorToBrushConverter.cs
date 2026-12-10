using System.Globalization;
using System.Windows.Data;
using System.Windows.Media;
using D2Save.Core;

namespace DiabloEdit.App.Converters
{
    /// <summary>
    /// 把悬浮提示行的颜色（TipColor）转成画刷，取值与原工程 CDlgSuspend::FONT_COLOR 一一对应。
    /// </summary>
    public sealed class TipColorToBrushConverter : IValueConverter
    {
        private static readonly SolidColorBrush White = Freeze(255, 255, 255);
        private static readonly SolidColorBrush Blue = Freeze(0, 0, 255);
        private static readonly SolidColorBrush Green = Freeze(0, 255, 0);
        private static readonly SolidColorBrush Rare = Freeze(255, 255, 0);
        private static readonly SolidColorBrush Unique = Freeze(0x94, 0x80, 0x64);
        private static readonly SolidColorBrush Craft = Freeze(255, 128, 0);
        private static readonly SolidColorBrush Red = Freeze(255, 0, 0);
        private static readonly SolidColorBrush Gray = Freeze(100, 100, 100);

        private static SolidColorBrush Freeze(byte r, byte g, byte b)
        {
            var br = new SolidColorBrush(Color.FromRgb(r, g, b));
            br.Freeze();
            return br;
        }

        public object Convert(object value, System.Type targetType, object parameter, CultureInfo culture)
        {
            if (value is TipColor c)
            {
                switch (c)
                {
                    case TipColor.Blue: return Blue;
                    case TipColor.Green: return Green;
                    case TipColor.Rare: return Rare;
                    case TipColor.Unique: return Unique;
                    case TipColor.Craft: return Craft;
                    case TipColor.Red: return Red;
                    case TipColor.Gray: return Gray;
                    default: return White;
                }
            }
            return White;
        }

        public object ConvertBack(object value, System.Type targetType, object parameter, CultureInfo culture)
            => throw new System.NotSupportedException();
    }
}
