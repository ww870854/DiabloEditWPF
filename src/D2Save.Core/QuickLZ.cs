namespace D2Save.Core;

/// <summary>
/// QuickLZ 1.5.0 解压（compression level 3，streaming buffer = 0）。
/// 对应原工程 Generate Data 里的 quicklz.c.h，仅实现解压（元数据 .dat 需要）。
/// </summary>
public static class QuickLZ
{
    private const int MINOFFSET = 2;
    private const int UNCONDITIONAL_MATCHLEN = 6;
    private const int UNCOMPRESSED_END = 4;
    private const int CWORD_LEN = 4;

    private static readonly int[] BitLut = { 4, 0, 1, 0, 2, 0, 1, 0, 3, 0, 1, 0, 2, 0, 1, 0 };

    /// <summary>解压给定缓冲区，失败返回 null。</summary>
    public static byte[] Decompress(byte[] source)
    {
        if (source == null || source.Length < 9) return null;

        var n = ((source[0] & 2) == 2) ? 4 : 1;
        var sizeDecompressed = FastRead(source, 1 + n, n) & (uint.MaxValue >> ((4 - n) * 8));
        var sizeCompressed = FastRead(source, 1, n) & (uint.MaxValue >> ((4 - n) * 8));
        var headerLen = 2 * n + 1;

        if (sizeDecompressed == 0 || sizeCompressed > (uint)source.Length) return null;

        var dest = new byte[sizeDecompressed + 16];
        if ((source[0] & 1) == 1)
        {
            DecompressCore(source, dest, (int)sizeDecompressed, headerLen);
        }
        else
        {
            Array.Copy(source, headerLen, dest, 0, (int)sizeDecompressed);
        }

        var outp = new byte[sizeDecompressed];
        Array.Copy(dest, outp, (int)sizeDecompressed);
        return outp;
    }

    private static void DecompressCore(byte[] source, byte[] dest, int size, int headerLen)
    {
        var src = headerLen;
        var dst = 0;
        var lastDestinationByte = size - 1;
        uint cwordVal = 1;
        var lastMatchStart = lastDestinationByte - UNCONDITIONAL_MATCHLEN - UNCOMPRESSED_END;

        while (true)
        {
            if (cwordVal == 1)
            {
                cwordVal = FastRead(source, src, CWORD_LEN);
                src += CWORD_LEN;
            }

            var fetch = FastRead(source, src, 4);

            if ((cwordVal & 1) == 1)
            {
                uint offset;
                int matchlen;
                cwordVal >>= 1;

                if ((fetch & 3) == 0)
                {
                    offset = (fetch & 0xff) >> 2;
                    matchlen = 3;
                    src++;
                }
                else if ((fetch & 2) == 0)
                {
                    offset = (fetch & 0xffff) >> 2;
                    matchlen = 3;
                    src += 2;
                }
                else if ((fetch & 1) == 0)
                {
                    offset = (fetch & 0xffff) >> 6;
                    matchlen = (int)((fetch >> 2) & 15) + 3;
                    src += 2;
                }
                else if ((fetch & 127) != 3)
                {
                    offset = (fetch >> 7) & 0x1ffff;
                    matchlen = (int)((fetch >> 2) & 0x1f) + 2;
                    src += 3;
                }
                else
                {
                    offset = fetch >> 15;
                    matchlen = (int)((fetch >> 7) & 255) + 3;
                    src += 4;
                }

                var offset2 = dst - (int)offset;
                if (offset2 < 0 || offset2 >= dst) return; // 数据损坏
                for (var i = 0; i < matchlen; ++i) dest[dst + i] = dest[offset2 + i];
                dst += matchlen;
            }
            else
            {
                if (dst < lastMatchStart)
                {
                    var m = BitLut[cwordVal & 0xf];
                    dest[dst] = source[src];
                    dest[dst + 1] = source[src + 1];
                    dest[dst + 2] = source[src + 2];
                    dest[dst + 3] = source[src + 3];
                    cwordVal >>= m;
                    dst += m;
                    src += m;
                }
                else
                {
                    while (dst <= lastDestinationByte)
                    {
                        if (cwordVal == 1)
                        {
                            src += CWORD_LEN;
                            cwordVal = 1u << 31;
                        }
                        dest[dst] = source[src];
                        dst++;
                        src++;
                        cwordVal >>= 1;
                    }
                    return;
                }
            }
        }
    }

    private static uint FastRead(byte[] src, int pos, int bytes)
    {
        return bytes switch
        {
            4 => (uint)(src[pos] | (src[pos + 1] << 8) | (src[pos + 2] << 16) | (src[pos + 3] << 24)),
            3 => (uint)(src[pos] | (src[pos + 1] << 8) | (src[pos + 2] << 16)),
            2 => (uint)(src[pos] | (src[pos + 1] << 8)),
            _ => src[pos],
        };
    }
}
