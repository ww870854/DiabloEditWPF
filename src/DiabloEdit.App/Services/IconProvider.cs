using System.Collections.Generic;
using System.IO;
using System.Windows.Media;
using System.Windows.Media.Imaging;

namespace DiabloEdit.App
{
    /// <summary>
    /// 物品图标加载：把资源里的 323 张物品图（原 IDB_BITMAP0+n，此处已导出为 icons/n.png）
    /// 按物品元数据 PicIndex 索引到 WPF 图像，缓存复用。
    /// </summary>
    public static class IconProvider
    {
        private static readonly Dictionary<int, ImageSource> _cache = new Dictionary<int, ImageSource>();

        public static ImageSource Get(int picIndex)
        {
            if (picIndex < 0) return null;
            if (_cache.TryGetValue(picIndex, out var cached)) return cached;

            ImageSource result = null;
            var dir = AppState.IconDir;
            if (!string.IsNullOrEmpty(dir))
            {
                var path = Path.Combine(dir, picIndex + ".png");
                if (File.Exists(path))
                {
                    var bmp = new BitmapImage();
                    bmp.BeginInit();
                    bmp.CacheOption = BitmapCacheOption.OnLoad;
                    bmp.CreateOptions = BitmapCreateOptions.IgnoreImageCache;
                    bmp.UriSource = new System.Uri(path);
                    bmp.EndInit();
                    bmp.Freeze();
                    result = bmp;
                }
            }
            _cache[picIndex] = result;
            return result;
        }
    }
}
