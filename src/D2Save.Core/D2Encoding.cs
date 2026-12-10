using System.Text;

namespace D2Save.Core;

/// <summary>人物姓名编解码，对应原工程 DecodeCharName / EncodeCharName / CheckCharName。</summary>
public static class D2Encoding
{
    /// <summary>姓名合法性：长度 &gt;1 且 &lt;16。</summary>
    public static bool CheckCharName(string name) => name.Length > 1 && name.Length < 16;

    /// <summary>把以 0x00 结束的 UTF8 字节缓冲解码成字符串（对应 MultiByteToWideChar(CP_UTF8,...-1)）。</summary>
    public static string DecodeCharName(byte[] buffer)
    {
        if (buffer == null) return "";
        var end = Array.IndexOf(buffer, (byte)0);
        if (end < 0) end = buffer.Length;
        if (end == 0) return "";
        return Encoding.UTF8.GetString(buffer, 0, end);
    }

    /// <summary>把字符串编码成 UTF8 字节（不含结尾 0x00，与 CStringA ReleaseBuffer 后长度一致）。</summary>
    public static byte[] EncodeCharName(string name)
    {
        if (string.IsNullOrEmpty(name)) return Array.Empty<byte>();
        return Encoding.UTF8.GetBytes(name);
    }
}

/// <summary>32 位随机数，对应原工程的 g_rand.dwValue()。</summary>
public static class D2Random
{
    private static readonly Random Rng = new();

    public static uint NextUInt()
    {
        Span<byte> b = stackalloc byte[4];
        Rng.NextBytes(b);
        return BitConverter.ToUInt32(b);
    }
}
