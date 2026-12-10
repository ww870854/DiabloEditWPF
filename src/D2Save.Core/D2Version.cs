namespace D2Save.Core;

/// <summary>
/// 存档版本判定，对应原 MFC 工程的 D2Version.h。
/// 1.09 = 0x5C，1.10 = 0x60，D2R = 0x61，PTR2.4 = 0x62，PTR2.5/2.6 = 0x63。
/// </summary>
public static class D2Version
{
    public const uint V109 = 0x5C;
    public const uint V110 = 0x60;
    public const uint D2R = 0x61;
    public const uint PTR24 = 0x62;
    public const uint PTR25 = 0x63;

    /// <summary>D2 Resurrected 及以上（0x61+）。</summary>
    public static bool IsD2R(uint version) => version >= D2R;

    /// <summary>PTR 2.4 及以上（0x62+），人物名以 UTF8 存储。</summary>
    public static bool IsPtr24AndAbove(uint version) => version >= PTR24;

    /// <summary>PTR 2.5 及以上（0x63+）。</summary>
    public static bool IsPtr25AndAbove(uint version) => version >= PTR25;

    /// <summary>是否为受支持的档案版本。0x47/0x57/0x59 老格式不再支持。</summary>
    public static bool IsValidVersion(uint version) => version switch
    {
        PTR25 or PTR24 or D2R or V110 or V109 => true,
        _ => false,
    };
}
