# 元数据 .dat 的 txt 源文件与打包方法

程序启动时从 `resources/data/` 读取三个元数据表，它们都是 QuickLZ 压缩的制表符文本：

| dat 文件 | 内容 | 对应 txt 源文件 |
| --- | --- | --- |
| `property.dat`   | 属性表（属性 ID、位宽、偏置、默认值） | `resources/txt_source/property.txt` |
| `itemdata.dat`   | 物品表（物品代码、名字索引、占格、是否宝石等） | `resources/txt_source/itemdata.txt` |
| `language.dat`   | 多语言文本表（英文 / 繁体 / 简体） | `resources/txt_source/language.txt` |

`resources/txt_source/` 下的三个 `.txt` 就是当前 dat **解压后的原文**，已逐字节核对与程序在用 dat 完全一致。改 txt 再用下面的工具生成 dat，即可精确控制程序读到的元数据。

## 生成方法

工具在 `tools/DatPacker/`。用法：

```
DatPacker                    打包当前目录下的 property/itemdata/language.txt，输出到当前目录
DatPacker  <输入目录>         打包该目录下三个 txt，输出到同目录
DatPacker  a.txt b.dat       打包单个文件并指定输出名
```

Windows 下若已随附自包含的 `DatPacker.exe`，直接运行即可；否则用 `dotnet DatPacker.dll <目录>`。

改完后把生成的 dat 覆盖到程序的 `resources/data/` 目录，重启程序生效。

## 为什么这样能往返而不损坏

`.dat` 本质是 QuickLZ 1.5.0（level 3，streaming buffer=0）压缩的制表符文本。编辑器自带的解压端对“存储模式”（头标志位 bit0=0、数据原样存放）会直接逐字节拷回，所以打包器不真正压缩、只做封包，**改完 txt 也 100% 往返**，不会出现压缩误差导致读表错位。

## 注意

- txt 必须是 UTF-8、字段用制表符分隔，行尾的空字段（连续制表符）不能删，程序按原始制表符读取。
- 属性位流是全局共用的一条：`property.txt` 里任何一行的位宽配置错误，都会让整条属性流错位（表现为“未知的属性ID”“不能识别的物品代码”）。不确定的行请保持原样。
- 只改 `resources/txt_source/` 里的 txt，再重新生成 dat 覆盖，不要直接改 data 目录里的 dat。
