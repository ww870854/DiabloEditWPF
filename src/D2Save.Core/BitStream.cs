namespace D2Save.Core;

/// <summary>解析过程中的可定位错误，对应原工程里 throw CString 的用法。</summary>
public class D2ParseException : Exception
{
    public D2ParseException(string message) : base(message) { }
}

/// <summary>位流读取越界或定位越界。</summary>
public sealed class D2BitStreamException : D2ParseException
{
    public D2BitStreamException(string message) : base(message) { }
}

/// <summary>未知物品代码：代码格式合法但不在物品库（典型为 MOD 新增物品）。可恢复。</summary>
public sealed class UnknownItemException : Exception
{
    /// <summary>类型代码（4 字节，小端）。为 0 表示属性流无法解析。</summary>
    public uint TypeId { get; init; }
}

/// <summary>位流读取端，对应原工程 CInBitsStream。位序为 LSB-first。</summary>
public sealed class BitReader
{
    private byte[] _data;
    private int _bytes;
    private int _bits;
    private bool _bad;

    public BitReader(byte[] data)
    {
        _data = data ?? Array.Empty<byte>();
    }

    public int DataSize => _data.Length;
    public int BytePos => _bytes;
    public long GlobalBit => (long)_bytes*8 + _bits;
    public bool Good => !_bad;
    public byte[] Data => _data;

    /// <summary>跳过当前字节内剩余的位，按整字节对齐。</summary>
    public void AlignByte()
    {
        _bytes += (_bits + 7) / 8;
        _bits = 0;
    }

    /// <summary>回退若干字节（仅在同一字节未使用剩余位时安全）。</summary>
    public void SeekBack(int n) => _bytes -= n;

    public byte ReadU8()
    {
        if (!Ensure(sizeof(byte))) return 0;
        return _data[_bytes++];
    }

    public ushort ReadU16()
    {
        if (!Ensure(sizeof(ushort))) return 0;
        var v = (ushort)(_data[_bytes] | (_data[_bytes + 1] << 8));
        _bytes += 2;
        return v;
    }

    /// <summary>窥视接下来 2 字节（小端）但不移动读指针。用于判断紧随其后的段头（如 "JM"）。
    /// 与 ReadU16 同样按整字节对齐读取。</summary>
    public ushort PeekU16()
    {
        if (_bytes + 2 > _data.Length) return 0;
        return (ushort)(_data[_bytes] | (_data[_bytes + 1] << 8));
    }

    public uint ReadU32()
    {
        if (!Ensure(sizeof(uint))) return 0;
        var v = (uint)(_data[_bytes] | (_data[_bytes + 1] << 8) | (_data[_bytes + 2] << 16) | (_data[_bytes + 3] << 24));
        _bytes += 4;
        return v;
    }

    public bool ReadBool() => ReadBits(1) != 0;

    /// <summary>读取 n 位（1..32），LSB-first。位值直接落到返回值的最低 n 位。</summary>
    public uint ReadBits(int nbits)
    {
        if (nbits < 0 || nbits > 32) { Ensure(0, nbits, 32); return 0; }
        if (!Ensure(0, nbits, 32)) return 0;
        uint val = 0;
        for (var k = 0; k < nbits; ++k)
        {
            var bi = _bits + k;
            var bit = (uint)((_data[_bytes + (bi >> 3)] >> (bi & 7)) & 1);
            val |= bit << k;
        }
        _bytes += (_bits + nbits) / 8;
        _bits = (_bits + nbits) % 8;
        return val;
    }

    /// <summary>读取 n 字节原始数据到目标数组。</summary>
    public void ReadBytes(byte[] dest, int count)
    {
        if (!Ensure(count)) return;
        Array.Copy(_data, _bytes, dest, 0, count);
        _bytes += count;
    }

    /// <summary>读取 POD 数组（逐元素小端）。</summary>
    public void ReadArray(byte[] dest)
    {
        for (var i = 0; i < dest.Length; ++i) dest[i] = ReadU8();
    }

    public void ReadArray(ushort[] dest)
    {
        for (var i = 0; i < dest.Length; ++i) dest[i] = ReadU16();
    }

    public void ReadArray(uint[] dest)
    {
        for (var i = 0; i < dest.Length; ++i) dest[i] = ReadU32();
    }

    /// <summary>把剩余数据全部转储到 vec。</summary>
    public void ReadRest(List<byte> vec)
    {
        if (!Ensure(0)) return;
        for (var i = _bytes; i < _data.Length; ++i) vec.Add(_data[i]);
        _bytes = _data.Length;
    }

    /// <summary>读取若干位但不移动读指针（前瞻）。fromBits 为相对当前位置的比特偏移。</summary>
    public bool PeekBits(int fromBits, int nBits, out uint outVal)
    {
        outVal = 0;
        if (nBits < 0 || nBits > 32) return false;
        var startBit = _bytes * 8 + _bits + fromBits;
        if (startBit / 8 >= _data.Length) return false;
        if (startBit + nBits > _data.Length * 8) return false;
        for (var k = 0; k < nBits; ++k)
        {
            var bi = startBit + k;
            outVal = (outVal << 1) | (uint)((_data[bi >> 3] >> (bi & 7)) & 1);
        }
        return true;
    }

    /// <summary>跳过全部数据直到找到 pattern，定位在 pattern 的首字符位置。</summary>
    public void SkipUntil(string pattern)
    {
        if (!Ensure(0)) return;
        var wh = IndexOf(_data, _bytes, pattern);
        _bytes = wh >= 0 ? wh : _data.Length;
    }

    private static int IndexOf(byte[] data, int from, string pattern)
    {
        var p = System.Text.Encoding.ASCII.GetBytes(pattern);
        for (var i = from; i + p.Length <= data.Length; ++i)
        {
            var ok = true;
            for (var j = 0; j < p.Length; ++j)
                if (data[i + j] != p[j]) { ok = false; break; }
            if (ok) return i;
        }
        return -1;
    }

    /// <summary>把区间 [from, to) 的原始字节转储到 vec（未知物品兜底用）。</summary>
    public void Restore(List<byte> vec, int from, int to)
    {
        if (to < from) throw new D2BitStreamException("Restore 区间非法。");
        if (!EnsurePos(from) || !EnsurePos(to)) return;
        for (var i = from; i < to; ++i) vec.Add(_data[i]);
    }

    private bool Ensure(int bytes, int bits = 0, int maxBits = 0)
    {
        _bad = _bad
            || !(bits > 0 ? bits <= maxBits : _bits == 0)
            || !(_bytes + bytes + (_bits + bits + 7) / 8 <= _data.Length);
        if (_bad)
        {
            throw new D2BitStreamException(
                $"位流读取越界 @ 字节 {_bytes}（文件共 {_data.Length} 字节）：需要在字节 {_bytes} 处读取 {bytes} 字节 {bits} 位，已无数据可读。" +
                "存档可能在此处被截断，或前面某件物品的边界判定吞掉了后面的数据。");
        }
        return !_bad;
    }

    private bool EnsurePos(int pos)
    {
        _bad = _bad || pos > _data.Length;
        if (_bad)
            throw new D2BitStreamException($"位流定位越界：目标位置 {pos} 超出文件长度 {_data.Length}。");
        return !_bad;
    }
}

/// <summary>位流写入端，对应原工程 COutBitsStream。缓冲按需增长。</summary>
public sealed class BitWriter
{
    private readonly List<byte> _data = new();
    private int _bytes;
    private int _bits;
    private bool _bad;

    public int BytePos => _bytes;
    public bool Good => !_bad;

    /// <summary>返回已写入的有效数据（裁剪到当前字节位置）。</summary>
    public byte[] ToArray()
    {
        Ensure(0);
        return _data.GetRange(0, _bytes).ToArray();
    }

    public void WriteU8(byte value) { if (Ensure(1)) { _data[_bytes++] = value; } }

    public void WriteU16(ushort value)
    {
        if (!Ensure(2)) return;
        _data[_bytes] = (byte)value;
        _data[_bytes + 1] = (byte)(value >> 8);
        _bytes += 2;
    }

    public void WriteU32(uint value)
    {
        if (!Ensure(4)) return;
        _data[_bytes] = (byte)value;
        _data[_bytes + 1] = (byte)(value >> 8);
        _data[_bytes + 2] = (byte)(value >> 16);
        _data[_bytes + 3] = (byte)(value >> 24);
        _bytes += 4;
    }

    public void WriteBool(bool b) => WriteBits(b ? 1u : 0u, 1);

    /// <summary>写入 n 位（1..32），LSB-first，取 value 的最低 n 位。</summary>
    public void WriteBits(uint value, int nbits)
    {
        if (!Ensure(0, nbits, 32)) return;
        for (var k = 0; k < nbits; ++k)
        {
            var bi = _bits + k;
            var bit = (byte)((value >> k) & 1);
            var mask = (byte)(1 << (bi & 7));
            if (bit != 0) _data[_bytes + (bi >> 3)] |= mask;
            else _data[_bytes + (bi >> 3)] &= (byte)~mask;
        }
        _bytes += (_bits + nbits) / 8;
        _bits = (_bits + nbits) % 8;
    }

    public void WriteBytes(byte[] value, int count)
    {
        if (!Ensure(count)) return;
        for (var i = 0; i < count; ++i) _data[_bytes + i] = value[i];
        _bytes += count;
    }

    public void WriteArray(byte[] value) { foreach (var b in value) WriteU8(b); }
    public void WriteArray(ushort[] value) { foreach (var v in value) WriteU16(v); }
    public void WriteArray(uint[] value) { foreach (var v in value) WriteU32(v); }

    /// <summary>按整字节对齐，丢弃多余的位。</summary>
    public void AlignByte()
    {
        if (Good)
        {
            _bytes += (_bits + 7) / 8;
            _bits = 0;
        }
    }

    /// <summary>在已有缓冲的指定偏移处写入一个 32 位值（用于回填 size / CRC）。</summary>
    public void WriteAt(int offset, uint value)
    {
        if (!EnsurePos(offset)) return;
        var save = _bytes;
        _bytes = offset;
        WriteU32(value);
        _bytes = save;
    }

    private bool EnsurePos(int pos)
    {
        // 允许写到 [0, _bytes] 范围内的已分配区域
        if (pos + 4 > _data.Count) Grow(pos + 4 + 8);
        return true;
    }

    private bool Ensure(int bytes, int bits = 0, int maxBits = 0)
    {
        _bad = _bad || !(bits > 0 ? bits <= maxBits : _bits == 0);
        if (!_bad)
        {
            var old = _data.Count;
            var need = bytes + (_bits + bits + 7) / 8;
            if (_bytes + need > old)
                Grow(old + (old >> 1) + need);
        }
        return !_bad;
    }

    private void Grow(int size)
    {
        while (_data.Count < size) _data.Add(0);
    }
}
