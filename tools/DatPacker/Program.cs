using System;
using System.IO;

namespace DatPacker
{
    /// <summary>
    /// dat 打包工具：把 itemdata.txt / property.txt / language.txt 转成程序使用的 .dat。
    ///
    /// .dat 本质是 QuickLZ 1.5.0（level 3）压缩的制表符文本。这里使用 QuickLZ 的
    /// “存储模式”（压缩标志位=0，数据原样存放）封包：编辑器自带的解压端对该模式直接
    /// 逐字节拷回，所以无需真正压缩，改完 txt 也能 100% 往返、绝不损坏内容。
    ///
    /// 用法：
    ///   DatPacker                 打包当前目录下三个 txt，输出到当前目录
    ///   DatPacker  输入目录        打包该目录下三个 txt，输出到同目录
    ///   DatPacker  a.txt b.dat     打包单个文件，自定义输出名
    /// </summary>
    internal static class Program
    {
        private static readonly string[] DefaultNames = { "property", "itemdata", "language" };

        private static int Main(string[] args)
        {
            try
            {
                if (args.Length == 1 && (args[0] == "-h" || args[0] == "--help" || args[0] == "/?"))
                {
                    PrintUsage();
                    return 0;
                }

                if (args.Length == 2)
                {
                    // 单文件：输入 txt -> 输出 dat
                    PackOne(args[0], args[1]);
                    Console.WriteLine("已生成: " + args[1]);
                    return 0;
                }

                var dir = args.Length == 0 ? Directory.GetCurrentDirectory() : args[0];
                if (!Directory.Exists(dir))
                {
                    Console.Error.WriteLine("目录不存在: " + dir);
                    return 2;
                }

                var done = 0;
                foreach (var name in DefaultNames)
                {
                    var txt = Path.Combine(dir, name + ".txt");
                    var dat = Path.Combine(dir, name + ".dat");
                    if (!File.Exists(txt))
                    {
                        Console.WriteLine("跳过（找不到）: " + txt);
                        continue;
                    }
                    PackOne(txt, dat);
                    Console.WriteLine("已生成: " + dat);
                    done++;
                }

                if (done == 0)
                {
                    Console.Error.WriteLine("没找到 property.txt / itemdata.txt / language.txt。");
                    PrintUsage();
                    return 1;
                }
                Console.WriteLine("完成，共生成 " + done + " 个 .dat。把它们复制到程序的 resources\\data 目录覆盖即可。");
                return 0;
            }
            catch (Exception ex)
            {
                Console.Error.WriteLine("打包失败: " + ex.Message);
                return 1;
            }
        }

        private static void PrintUsage()
        {
            Console.WriteLine("DatPacker —— 把 .txt 打包成编辑器使用的 .dat");
            Console.WriteLine("  DatPacker                打包当前目录的 property/itemdata/language.txt");
            Console.WriteLine("  DatPacker <目录>          打包指定目录的三个 txt");
            Console.WriteLine("  DatPacker <a.txt> <b.dat> 打包单个文件");
        }

        /// <summary>
        /// 按 QuickLZ 1.5.0 头部 + 存储模式封包。
        /// 头部第 0 字节布局（高到低）：01 SS LL H C：
        ///   bit6 固定 1；bits3-2 = level（这里=3）；bit1 = 长度是否 4 字节；bit0 = 是否压缩。
        /// 小数据(&lt;216 字节)长度各 1 字节、头长 3；否则各 4 字节、头长 9。
        /// </summary>
        private static void PackOne(string txtPath, string datPath)
        {
            // 原样读取字节，保留 UTF-8 BOM 与制表符；不要用按字符串重写，避免换行/编码被改动。
            var data = File.ReadAllBytes(txtPath);
            if (data.Length == 0)
                throw new InvalidDataException("输入文件为空: " + txtPath);

            using var ms = new MemoryStream(data.Length + 9);
            if (data.Length < 216)
            {
                var r = data.Length + 3;
                ms.WriteByte((byte)(0 | (3 << 2) | (1 << 6))); // level=3, 1 字节长度, 不压缩
                ms.WriteByte((byte)(r & 0xFF));
                ms.WriteByte((byte)(data.Length & 0xFF));
            }
            else
            {
                uint r = (uint)data.Length + 9;
                uint size = (uint)data.Length;
                ms.WriteByte((byte)(2 | (3 << 2) | (1 << 6)));   // level=3, 4 字节长度, 不压缩
                WriteLe32(ms, r);
                WriteLe32(ms, size);
            }
            ms.Write(data, 0, data.Length);
            File.WriteAllBytes(datPath, ms.ToArray());
        }

        private static void WriteLe32(Stream s, uint v)
        {
            s.WriteByte((byte)(v & 0xFF));
            s.WriteByte((byte)((v >> 8) & 0xFF));
            s.WriteByte((byte)((v >> 16) & 0xFF));
            s.WriteByte((byte)((v >> 24) & 0xFF));
        }
    }
}
