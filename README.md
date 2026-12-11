# Diablo Edit 2 — WPF 重写版（源码）

原 C++/MFC 项目《[Diablo Edit 2](https://github.com/zhaopuming/diablo_edit)》的 .NET / WPF 分层重写版本。整体思路是把"业务逻辑"与"界面"彻底拆开：
业务逻辑整层复用为纯 .NET 类库，界面用 XAML 重写，一并修复了1.09d版本存档读写等相关功能。

<img width="1240" height="800" alt="1" src="https://github.com/user-attachments/assets/17f9c28c-644a-4a53-be56-c0c1af58a4e7" />
<img width="1240" height="800" alt="2" src="https://github.com/user-attachments/assets/cfb7f33a-db75-4192-a563-5b7c3e1a51f4" />

## 工程结构

```
DiabloEditWPF/
├─ DiabloEditWPF.sln                 解决方案（VS 2022 可直接打开）
├─ src/
│  ├─ D2Save.Core/                   纯 .NET 8 类库（无任何界面依赖）
│  │   ├─ D2S.cs                     存档 .d2s 结构与人物数据读写
│  │   ├─ Items.cs                   物品位结构（属性列表/扩展信息/类型专有信息）
│  │   ├─ ItemFile.cs                .d2i 单物品导入导出
│  │   ├─ BitStream.cs               位流读写（属性位流全局共用一条流）
│  │   ├─ MetaData.cs                数据表条目模型
│  │   ├─ MetaDatabase.cs            基础数据表装载（多语言/物品/属性）
│  │   ├─ MetaDatabase109.cs         1.09 补充数据表（MOD 覆盖表）
│  │   ├─ MetaDatabaseDescribe.cs    属性数值格式化与描述生成
│  │   ├─ MetaDatabaseTip.cs         物品悬浮提示文本构建
│  │   ├─ MetaDatabaseGemDesc.cs     符文/宝石镶嵌效果描述
│  │   ├─ MetaDatabasePropCandidate.cs 可新增属性候选（按版本约束）
│  │   ├─ D2Encoding.cs              角色名编解码
│  │   ├─ D2Version.cs / QuickLZ.cs  版本常量与存档压缩
│  └─ DiabloEdit.App/                WPF 界面层
│      ├─ App.xaml(.cs)              启动入口（含启动异常日志兜底）
│      ├─ MainWindow.xaml(.cs)       主窗口（文件/视图菜单、工具栏、状态栏）
│      ├─ Views/                     人物基本信息、小站、任务、物品网格
│      ├─ Dialogs/                   选人、技能、新建物品、锻造台（修改物品）
│      ├─ Converters/                提示颜色 → 画刷转换器
│      ├─ Services/                  全局状态、接口、常量、图标提供器
│      └─ resources/                 data（19 个数据表）+ icons（323 张图标）
└─ tests/
   └─ D2Save.Verify/                 逻辑层自检程序（加载数据表并抽样校验）
```

## 编译与运行

> **用 Visual Studio 2022 打开**：直接双击 `DiabloEditWPF.sln`，需要安装 **.NET 8 SDK**（可选装「.NET 桌面开发」工作负载）。首次打开请先执行一次「生成解决方案」。在生成完成之前，XAML 设计器可能暂时提示"命名空间 … 中不存在 … 名称"，这是设计器早于编译解析 XAML 所致，生成成功后即自动消失；若仍报同样的错，请先「清理解决方案」再重新生成。

前置：安装 **.NET 8 SDK**（编译需要）；如果运行的是"非自包含"版本，另需 **.NET 8 桌面运行时**。

```bash
# 编译整个解决方案（Release）
dotnet build DiabloEditWPF.sln -c Release

# 运行界面程序
dotnet run --project src/DiabloEdit.App/DiabloEdit.App.csproj -c Release

# 发布（Windows x64，自包含，目标机无需装运行时）
dotnet publish src/DiabloEdit.App/DiabloEdit.App.csproj -c Release -r win-x64 --self-contained true -o publish/win-x64

# 发布（Windows x64，框架依赖，体积小，目标机需装 .NET 8 桌面运行时）
dotnet publish src/DiabloEdit.App/DiabloEdit.App.csproj -c Release -r win-x64 --self-contained false -o publish/win-x64-fx

# 逻辑层自检
dotnet run --project tests/D2Save.Verify/D2Save.Verify.csproj -c Release
```

- 程序必须**整个目录一起运行**，`DiabloEdit.exe` 需要与同目录的 dll、`resources/` 一起；不要只把 exe 单独拷出来。
- 若双击 exe 没有任何反应，目录下会生成 `startup-error.log`，先看这个文件；也可运行 `console-debug.cmd` 查看退出代码。

## 数据表说明

`src/DiabloEdit.App/resources/data/` 下的数据文件：

- 基础表：`language.dat`、`itemdata.dat`、`property.dat`、`new.dat`、`props109.txt`
- MOD 覆盖表：`armor.txt`、`weapons.txt`、`misc.txt`、`gems.txt`、`uniqueitems.txt`、`setitems.txt`、`Runes.txt`、`MagicPrefix.txt`、`MagicSuffix.txt`、`names109zh.txt`、`magicnames109.txt`、`propsnames109.txt`、`runewords109zh.txt` 等

装载规则：MOD 覆盖表缺失时静默跳过，不影响基础功能；多语言名称按当前语言取简体/繁体，缺失则逐级回退英文。
