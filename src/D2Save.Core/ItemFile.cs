using System.IO;

namespace D2Save.Core
{
    /// <summary>
    /// 单件物品文件（.d2i）读写，对应原工程 CD2Item::ReadFile / WriteFile。
    /// 写盘用版本 0 触发“导出”语义：文件自带类型代码与位结构，可脱离存档单独保存与再导入。
    /// </summary>
    public static class D2ItemFile
    {
        public static CD2Item ReadFile(string path)
        {
            var bs = new BitReader(File.ReadAllBytes(path));
            var item = new CD2Item();
            item.ReadData(bs, 0);
            return item;
        }

        /// <summary>读入单件物品；文件损坏或不是合法物品时返回 false。</summary>
        public static bool TryReadFile(string path, out CD2Item item)
        {
            try
            {
                item = ReadFile(path);
                return true;
            }
            catch
            {
                item = null;
                return false;
            }
        }

        public static void WriteFile(CD2Item item, string path)
        {
            var bs = new BitWriter();
            item.WriteData(bs, 0);
            File.WriteAllBytes(path, bs.ToArray());
        }
    }
}
