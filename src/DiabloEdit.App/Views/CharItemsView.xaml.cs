using System;
using System.Collections.Generic;
using System.Globalization;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Shapes;
using System.Windows.Controls.Primitives;
using D2Save.Core;

namespace DiabloEdit.App.Views
{
    /// <summary>
    /// 人物物品视图：对应原 CDlgCharItems。
    /// 左侧为自绘画布（箱子 / 口袋 / 方块 / 腰带 / 镶嵌孔 / 全身装备位 / 尸体 / 雇佣兵 / 钢铁石魔），
    /// 右侧为雇佣兵属性、回收站与操作按钮。物品拖放、存入取出规则与原工程一致。
    /// </summary>
    public partial class CharItemsView : UserControl, ICharacterView
    {
        // ===== 与原 DlgCharItems.cpp 一致的枚举与坐标表 =====
        private enum EPos
        {
            Stash = 0, StashD2R, Inventory, Cube, InBelt, InSocket, GridCount,
            Head = GridCount, Neck, Body, RightHand, LeftHand, RightRing, LeftRing, Belt, Foot, Glove,
            CorpseHead, CorpseNeck, CorpseBody, CorpseRightHand, CorpseLeftHand,
            CorpseRightRing, CorpseLeftRing, CorpseBelt, CorpseFoot, CorpseGlove, CorpseEnd,
            MercenaryHead = CorpseEnd, MercenaryBody, MercenaryRightHand, MercenaryLeftHand, MercenaryEnd,
            Golem = MercenaryEnd, PositionEnd,
            InMouse = PositionEnd, InRecycle
        }

        private const int E_ANY = -1;
        private const int E_STORAGE = 1;
        private const int E_HEAD = 1 << 1;
        private const int E_NECK = 1 << 2;
        private const int E_BODY = 1 << 3;
        private const int E_HAND = 1 << 4;
        private const int E_RING = 1 << 5;
        private const int E_BELT = 1 << 6;
        private const int E_FOOT = 1 << 7;
        private const int E_GLOVE = 1 << 8;
        private const int E_IN_BELT = 1 << 9;
        private const int E_SOCKET = 1 << 10;
        private const int E_A_BOX = 1 << 11;

        private const int GW = 30;          // 网格设计边长（原 DlgCharItems.cpp GRID_WIDTH=30）
        private const int MAX_SOCKETS = 6;  // 最大镶嵌孔显示槽

        private struct PosInfo
        {
            public int Left, Top, Col, Row, Equip;
            public PosInfo(int l, int t, int c, int r, int e) { Left = l; Top = t; Col = c; Row = r; Equip = e; }
        }

        // 30px 设计基准。容器区按用户要求重排为左右两列、彼此不再重叠：
        //   左列：箱子10×10(10,26) → 口袋10×4(10,356) → 腰带4×4(10,506)；
        //   右列：镶嵌孔6×1(320,272) → 方块10×8(320,340)。镶嵌孔与方块各自正上方都预留一行标题，
        //          方块整体下移、使用底部空白，标签一律左对齐网格左边、绝不压格。
        // 雇佣兵仅头/身/双武器四槽，整组移到尸体正下方、与尸体同一竖直列（x 与尸体对应槽相同，
        //   头 y=280），既与尸体垂直对齐又利用尸体下方空白；整列 x≥680，离开方块右缘(620)，不压方块。
        // 人物装备/尸体/钢铁石魔位沿用原版坐标，命中时装备位最上、腰带/普通网格次之、方块兜底。
        private static readonly PosInfo[] POSITION_INFO = new PosInfo[]
        {
            new PosInfo(10,  26,  10, 10, E_ANY),            // Stash
            new PosInfo(10,  26,  10, 10, E_ANY),            // StashD2R
            new PosInfo(10,  356, 10, 4,  E_ANY),            // Inventory 口袋
            new PosInfo(320, 340, 10, 8,  ~E_A_BOX),         // Cube 方块 10×8（下移，上方留标签独立行）
            new PosInfo(10,  506, 4,  4,  E_IN_BELT),        // InBelt 腰带 4×4（独立到口袋下方）
            new PosInfo(320, 272, MAX_SOCKETS,1,E_SOCKET),   // InSocket 镶嵌孔 6×1（方块上方，标签在其正上方）
            new PosInfo(420, 30,  2,  2,  E_HEAD),           // Head 头
            new PosInfo(485, 65,  1,  1,  E_NECK),           // Neck 项链
            new PosInfo(420, 95,  2,  3,  E_BODY),           // Body 身体
            new PosInfo(320, 65,  2,  4,  E_HAND),           // RightHand 武器右
            new PosInfo(520, 65,  2,  4,  E_HAND),           // LeftHand 武器左
            new PosInfo(385, 190, 1,  1,  E_RING),           // RightRing 戒指右
            new PosInfo(485, 190, 1,  1,  E_RING),           // LeftRing 戒指左
            new PosInfo(420, 190, 2,  1,  E_BELT),           // Belt 腰带装备位
            new PosInfo(520, 190, 2,  2,  E_FOOT),           // Foot 鞋子
            new PosInfo(320, 190, 2,  2,  E_GLOVE),          // Glove 手套
            new PosInfo(780, 30,  2,  2,  E_HEAD),           // CorpseHead 尸体头
            new PosInfo(845, 65,  1,  1,  E_NECK),
            new PosInfo(780, 95,  2,  3,  E_BODY),
            new PosInfo(680, 65,  2,  4,  E_HAND),
            new PosInfo(880, 65,  2,  4,  E_HAND),
            new PosInfo(745, 190, 1,  1,  E_RING),
            new PosInfo(845, 190, 1,  1,  E_RING),
            new PosInfo(780, 190, 2,  1,  E_BELT),
            new PosInfo(880, 190, 2,  2,  E_FOOT),
            new PosInfo(680, 190, 2,  2,  E_GLOVE),
            new PosInfo(780, 280, 2,  2,  E_HEAD),           // MercenaryHead 雇佣兵头（尸体正下方、同一竖直列）
            new PosInfo(780, 345, 2,  3,  E_BODY),           // MercenaryBody
            new PosInfo(680, 315, 2,  4,  E_HAND),           // MercenaryRightHand
            new PosInfo(880, 315, 2,  4,  E_HAND),           // MercenaryLeftHand
            new PosInfo(600, 30,  2,  4,  E_ANY),            // Golem 钢铁石魔
        };

        private static bool IsGrid(EPos p) => (int)p < (int)EPos.GridCount;
        private static bool IsInSocket(EPos p) => p == EPos.InSocket;
        private static bool IsCorpse(EPos p) => p >= EPos.CorpseHead && p < EPos.CorpseEnd;
        private static bool IsMercenary(EPos p) => p >= EPos.MercenaryHead && p < EPos.MercenaryEnd;
        private static bool HasNormalII(EPos p) => p == EPos.RightHand || p == EPos.LeftHand;
        private static bool HasCorpseII(EPos p) => p == EPos.CorpseRightHand || p == EPos.CorpseLeftHand;
        private static bool HasII(EPos p) => HasNormalII(p) || HasCorpseII(p);

        private sealed class GridView
        {
            public EPos Pos;
            public int Left, Top, Col, Row, Equip;
            public bool Grid;
            public int[] Slots;

            public GridView(EPos pos)
            {
                Pos = pos;
                var p = POSITION_INFO[(int)pos];
                Left = p.Left; Top = p.Top; Col = p.Col; Row = p.Row; Equip = p.Equip;
                Grid = IsGrid(pos);
                int n = Grid ? Math.Max(1, Col * Row) : (HasII(pos) ? 2 : 1);
                Slots = new int[n];
                for (int i = 0; i < n; ++i) Slots[i] = -1;
            }

            public int FirstFree => Array.IndexOf(Slots, -1);

            public int Index(int x, int y)
            {
                if (Grid) return Slots[x + y * Col];
                return (x >= 0 && x < Slots.Length) ? Slots[x] : -1;
            }

            public void ClearItem(int index)
            {
                for (int i = 0; i < Slots.Length; ++i)
                    if (Slots[i] == index) Slots[i] = -1;
            }

            /// <summary>返回 (成功, 占用该格的物品索引)。ignoreIndex 为拖放中的物品自身，其旧占位视为空。</summary>
            public KeyValuePair<bool, int> Put(int index, int x, int y, int w, int h, int equip, int ignoreIndex = -1)
            {
                if (!CanEquip(equip, Pos)) return new KeyValuePair<bool, int>(false, -1);
                if (Grid)
                {
                    if (x < 0 || y < 0 || x + w > Col || y + h > Row)
                        return new KeyValuePair<bool, int>(false, -1);
                    int exist = -1;
                    for (int i = 0; i < w; ++i)
                        for (int j = 0; j < h; ++j)
                        {
                            int e = Index(x + i, y + j);
                            if (e == ignoreIndex) e = -1;   // 物品自身原来占用的格子不算冲突
                            if (e >= 0 && exist >= 0 && e != exist)
                                return new KeyValuePair<bool, int>(false, -1);
                            if (e >= 0) exist = e;
                        }
                    if (exist >= 0) return new KeyValuePair<bool, int>(false, exist);
                    for (int i = 0; i < w; ++i)
                        for (int j = 0; j < h; ++j)
                        {
                            int cell = (x + i) + (y + j) * Col;
                            if (Slots[cell] == ignoreIndex) Slots[cell] = -1;
                            Slots[cell] = index;
                        }
                }
                else
                {
                    if (x < 0 || x >= Slots.Length) return new KeyValuePair<bool, int>(false, -1);
                    int e = Slots[x];
                    if (e == ignoreIndex) e = -1;
                    if (e >= 0) return new KeyValuePair<bool, int>(false, e);
                    Slots[x] = index;
                }
                return new KeyValuePair<bool, int>(true, -1);
            }

            /// <summary>
            /// 加载存档时使用：完全信任存档坐标，按 w×h 直接落位（先清掉该物品自身旧占位）。
            /// 不做碰撞拒绝、绝不退化成 1×1，避免“多格物品被压成一格后覆盖相邻物品”。
            /// </summary>
            public void ForcePut(int index, int x, int y, int w, int h)
            {
                if (Grid)
                {
                    for (int i = 0; i < Slots.Length; ++i)
                        if (Slots[i] == index) Slots[i] = -1;
                    for (int j = 0; j < h; ++j)
                        for (int i = 0; i < w; ++i)
                        {
                            int cx = x + i, cy = y + j;
                            if (cx >= 0 && cx < Col && cy >= 0 && cy < Row)
                                Slots[cx + cy * Col] = index;
                        }
                }
                else
                {
                    if (x >= 0 && x < Slots.Length) Slots[x] = index;
                }
            }

            public Point IndexToXY(int x, int y, int w, int h)
            {
                if (Grid) return new Point(Left + x * GW, Top + y * GW);
                return new Point(Left + (Col - w) * GW / 2, Top + (Row - h) * GW / 2);
            }
        }

        private static bool CanEquip(int equip, EPos pos)
        {
            if (pos == EPos.Cube) return equip != E_A_BOX;
            if (IsGrid(pos)) return true;
            if (pos == EPos.Golem) return true;
            int want = POSITION_INFO[(int)pos].Equip;
            if (want == E_ANY) return true;
            return (want & equip) != 0;
        }

        private static int ItemToEquip(CD2Item item)
        {
            if (item.IsBox()) return E_A_BOX;
            if (!item.IsReadable) return E_STORAGE;
            var meta = item.MetaData;
            if (meta.Equip == 0) return meta.IsGem ? E_SOCKET : E_STORAGE;
            return 1 << meta.Equip;
        }

        private sealed class ItemView
        {
            public CD2Item Item;
            public int PicIndex;
            public int Equip;
            public EPos Pos;
            public int X, Y, W, H;
            public int SubSlot;              // 双手武器 I/II 套的槽号
            public bool InRecycle;
            public ItemView Parent;          // 镶嵌宝石：所属主物品视图；普通物品为 null
            public readonly List<ItemView> Gems = new List<ItemView>();

            public bool IsReadable => Item != null && Item.IsReadable;
        }

        // ===== 运行时状态 =====
        private readonly GridView[] _grids = new GridView[(int)EPos.PositionEnd];
        private readonly List<ItemView> _views = new List<ItemView>();
        private readonly List<ItemView> _recycle = new List<ItemView>();

        private ItemView _selected;
        private ItemView _selectedSocket;   // 选中的已镶嵌宝石（独立于主物品选中态，对应 m_iSelectedSocketIndex）
        // 实际绘制到镶嵌孔横条上的每颗宝石的可视矩形（画布坐标）及其视图。命中判定直接遍历此表，
        // 与“所见即所点”严格同源，避免几何推算与实际绘制不一致导致点不中宝石。
        private readonly List<KeyValuePair<Rect, ItemView>> _gemRects = new List<KeyValuePair<Rect, ItemView>>();
        private ItemView _picked;            // 鼠标拿起（含载入时就在手中的物品）
        private Point _mousePos;
        private bool _hasChar;
        private bool _isD2R;

        private static CD2Item _clipboard;
        private CD2Item _tipItem;            // 当前悬浮提示窗对应的物品

        public CharItemsView()
        {
            InitializeComponent();
            for (int i = 0; i < _grids.Length; ++i) _grids[i] = new GridView((EPos)i);
        }

        // ================= ICharacterView =================

        public void UpdateUI()
        {
            ResetAll();
            var ch = AppState.Character;
            if (ch == null) return;
            _hasChar = true;
            _isD2R = D2Version.IsD2R(ch.DwVersion);

            chkSecondHand.IsChecked = ch.DwWeaponSet != 0;

            foreach (var item in ch.ItemList.Items) AddItemInGrid(item, 0);

            if (ch.HasCorpse())
            {
                chkCorpse.IsChecked = true;
                if (ch.StCorpse.PCorpseData != null)
                    foreach (var item in ch.StCorpse.PCorpseData.StItems.Items) AddItemInGrid(item, 1);
            }
            else chkCorpse.IsChecked = false;

            if (ch.HasMercenary())
            {
                chkMerc.IsChecked = true;
                cmbMercType.SelectedIndex = ch.WMercType;
                OnMercTypeChanged(null, null);
                if (ch.WMercName < cmbMercName.Items.Count) cmbMercName.SelectedIndex = ch.WMercName;
                txtMercExp.Text = ch.DwMercExp.ToString(CultureInfo.InvariantCulture);
                chkMercDead.IsChecked = ch.BMercDead != 0;
                if (ch.StMercenary != null && ch.StMercenary.StItems != null)
                    foreach (var item in ch.StMercenary.StItems.Items) AddItemInGrid(item, 2);
            }
            else
            {
                chkMerc.IsChecked = false;
                txtMercExp.Text = "0";
                chkMercDead.IsChecked = false;
            }

            if (ch.StGolem != null && ch.StGolem.PItem != null) AddItemInGrid(ch.StGolem.PItem, 3);

            RefreshRecycleList();
            UpdateEnabled();
            Render();
        }

        public bool GatherData()
        {
            if (!_hasChar) return true;
            var ch = AppState.Character;

            if (chkMerc.IsChecked == true)
            {
                if (cmbMercType.SelectedIndex < 0)
                {
                    Ui.ShowError(UiText.ChooseMercenaryType);
                    return false;
                }
                // 名字表是 0 基的，索引 0 是合法名字，不能要求 >=1
                if (cmbMercName.SelectedIndex < 0)
                {
                    Ui.ShowError(UiText.ChooseMercenaryName);
                    return false;
                }
            }

            var normal = new List<CD2Item>();
            var corpse = new List<CD2Item>();
            var merc = new List<CD2Item>();
            CD2Item golem = null;

            foreach (var v in _views)
            {
                if (v.InRecycle) continue;

                // 镶嵌物按父物品内出现顺序回写
                if (v.Item != null)
                {
                    v.Item.GemItems.Clear();
                    for (int i = 0; i < v.Gems.Count; ++i)
                        v.Item.GemItems.Add(v.Gems[i].Item);
                    // 头部 3-bit 镶嵌数必须与实际宝石数一致，否则下次读档会截断（抠宝石后尤其关键）
                    SyncGemCount(v);
                }

                if (v.Pos == EPos.Golem) { golem = v.Item; continue; }

                var item = v.Item;
                if (item == null) continue;

                // 注意：枚举中 InBelt/InSocket 排在 GridCount 之前，IsGrid() 对它们也返回 true，
                // 因此腰带必须先于 IsGrid 判定，否则会被误写成背包格(Loc=0/Store=1)，
                // 保存后腰带药品全部跑到口袋坐标并与他物重叠。
                if (v.Pos == EPos.InBelt)
                {
                    // 腰带：loc=2，列号 (3-y)*4+x，行不使用；iStoredIn 必须为 0（0=装备/腰带）。
                    item.Location = 2;
                    item.Column = (byte)(v.X + (3 - v.Y) * 4);
                    item.Row = 0;
                    item.Position = 0;
                    item.StoredIn = 0;
                }
                else if (IsGrid(v.Pos))
                {
                    item.Location = 0;
                    item.Column = (byte)v.X;
                    item.Row = (byte)v.Y;
                    item.Position = 0;
                    item.StoredIn = (byte)(v.Pos == EPos.Cube ? 4 : (v.Pos == EPos.Stash || v.Pos == EPos.StashD2R ? 5 : 1));
                }
                else if (v.Pos == EPos.InMouse)
                {
                    item.Location = 4;
                    item.Column = 0; item.Row = 0; item.Position = 0; item.StoredIn = 1;
                }
                else
                {
                    item.Location = 1;
                    item.Position = (byte)EquipSlotPosition(v.Pos, v.SubSlot);
                    item.Column = 0; item.Row = 0; item.StoredIn = 1;
                }

                if (IsCorpse(v.Pos)) corpse.Add(item);
                else if (IsMercenary(v.Pos)) merc.Add(item);
                else normal.Add(item);
            }

            ch.ItemList.Items = normal;

            if (chkCorpse.IsChecked == true)
            {
                if (corpse.Count > 0)
                {
                    if (ch.StCorpse.PCorpseData == null) ch.StCorpse.PCorpseData = new CCorpseData();
                    ch.StCorpse.PCorpseData.StItems.Items = corpse;
                    ch.StCorpse.WCount = 1;
                }
                else ch.StCorpse.Reset();
            }
            else ch.StCorpse.Reset();

            if (chkMerc.IsChecked == true)
            {
                ch.WMercType = (ushort)Math.Max(0, cmbMercType.SelectedIndex);
                ch.WMercName = (ushort)Math.Max(0, cmbMercName.SelectedIndex);
                ch.DwMercExp = ParseUInt(txtMercExp.Text);
                ch.BMercDead = (byte)(chkMercDead.IsChecked == true ? 1 : 0);
                if (_isD2R && ch.DwMercControl == 0) ch.DwMercControl = 1;
                if (ch.StMercenary == null) ch.StMercenary = new CMercenary();
                if (ch.StMercenary.StItems == null) ch.StMercenary.StItems = new CItemList();
                ch.StMercenary.StItems.Items = merc;
            }
            else
            {
                ch.WMercName = 0;
                ch.DwMercControl = 0;
                if (ch.StMercenary != null) ch.StMercenary.StItems = null;
            }

            if (ch.StGolem == null) ch.StGolem = new CGolem();
            ch.StGolem.PItem = golem;
            ch.StGolem.BHasGolem = (byte)(golem != null ? 1 : 0);

            ch.DwWeaponSet = (uint)(chkSecondHand.IsChecked == true ? 1 : 0);
            return true;
        }

        public void ResetAll()
        {
            _views.Clear();
            _recycle.Clear();
            _selected = null;
            _selectedSocket = null;
            _picked = null;
            _hasChar = false;
            foreach (var g in _grids) for (int i = 0; i < g.Slots.Length; ++i) g.Slots[i] = -1;
            ItemCanvas.Children.Clear();
            lstRecycle.Items.Clear();
        }

        public void LoadText()
        {
            var m = AppState.Meta;
            var colon = (m != null && m.LangIndex == 0) ? ": " : "：";

            grpOptions.Header = UiText.ShowOptions;
            grpMerc.Header = m != null ? m.CharItemsUI(5) : "雇佣兵";
            grpRecycle.Header = m != null ? m.CharItemsUI(11) : "回收站";

            chkCorpse.Content = UiText.ShowCorpseItems;
            chkSecondHand.Content = UiText.SecondWeaponSet;
            chkNoTip.Content = UiText.HideItemTip;
            chkMerc.Content = UiText.EnableMercenary;
            chkMercDead.Content = m != null ? m.CharItemsUI(9) : "死亡";
            if (lblMercType != null) lblMercType.Text = (m != null ? m.CharItemsUI(7) : "类型") + colon;
            if (lblMercName != null) lblMercName.Text = (m != null ? m.CharItemsUI(6) : "姓名") + colon;
            if (lblMercExp != null) lblMercExp.Text = (m != null ? m.CharItemsUI(8) : "经验") + colon;
            btnNew.Content = UiText.NewItem;
            btnEdit.Content = UiText.ModifyItem;
            btnCopy.Content = UiText.CopyItem;
            btnPaste.Content = UiText.PasteItem;
            btnDelete.Content = UiText.DeleteItem;
            btnClearRecycle.Content = UiText.ClearRecycleBin;
            LoadMercTypeCombo();
            RefreshRecycleList();
        }

        // ================= 载入 =================

        private static int ItemToBody(EPos pos)
        {
            if (IsCorpse(pos)) return 1;
            if (IsMercenary(pos)) return 2;
            if (pos == EPos.Golem) return 3;
            return 0;
        }

        private void AddItemInGrid(CD2Item item, int body)
        {
            if (item == null || !item.IsReadable) return;

            EPos pos;
            int x = 0, y = 0, sub = 0;

            if (body == 3) pos = EPos.Golem;
            else
            {
                switch (item.Location)
                {
                    case 0:
                        pos = item.StoredIn == 1 ? EPos.Inventory
                            : item.StoredIn == 4 ? EPos.Cube
                            : item.StoredIn == 5 ? (_isD2R ? EPos.StashD2R : EPos.Stash)
                            : (EPos)(-1);
                        x = item.Column; y = item.Row;
                        break;
                    case 1:
                        pos = (EPos)(-1);
                        if (item.Position > 0 && item.Position <= 12)
                        {
                            int xx = item.Position <= 10 ? 0 : 1;
                            pos = (EPos)(item.Position + (int)EPos.GridCount - 1 - 7 * xx);
                            sub = xx;
                            if (body == 1) pos = (EPos)((int)pos + ((int)EPos.CorpseHead - (int)EPos.Head));
                            else if (body == 2)
                            {
                                switch (pos)
                                {
                                    case EPos.Head: pos = EPos.MercenaryHead; break;
                                    case EPos.Body: pos = EPos.MercenaryBody; break;
                                    case EPos.RightHand: pos = EPos.MercenaryRightHand; break;
                                    case EPos.LeftHand: pos = EPos.MercenaryLeftHand; break;
                                    default: pos = (EPos)(-1); break;
                                }
                            }
                        }
                        break;
                    case 2:
                        pos = EPos.InBelt;
                        x = item.Column % 4;
                        y = 3 - item.Column / 4;
                        break;
                    case 4:
                        pos = EPos.InMouse;
                        break;
                    default:
                        pos = (EPos)(-1);
                        break;
                }
            }

            var view = new ItemView
            {
                Item = item,
                PicIndex = item.MetaData != null ? item.MetaData.PicIndex : 0,
                Equip = ItemToEquip(item),
                Pos = pos,
                X = x,
                Y = y,
                SubSlot = sub,
                // 与原 DlgCharItems.cpp 一致：宽=Range 高 4 位，高=Range 低 4 位（此前取反导致 1×3 显示成 3×1）。
                W = item.MetaData != null ? (item.MetaData.Range >> 4) & 0x0F : 1,
                H = item.MetaData != null ? item.MetaData.Range & 0x0F : 1
            };
            if (view.W <= 0) view.W = 1;
            if (view.H <= 0) view.H = 1;

            int index = _views.Count;
            _views.Add(view);

            if (pos == EPos.InMouse)
            {
                if (_picked == null) _picked = view;
            }
            else if (pos >= 0 && pos < EPos.PositionEnd)
            {
                int slot = HasII(pos) ? sub : 0;
                // 加载时信任存档坐标直接落位：网格按 (x,y,w,h)，装备位按槽号；不再做碰撞拒绝或 1×1 降级。
                _grids[(int)pos].ForcePut(index, IsGrid(pos) ? x : slot, IsGrid(pos) ? y : slot, view.W, view.H);
            }

            // 镶嵌物：槽号按 aGemItems 顺序依次分配（绝不用 gem.Column）
            if (item.GemItems != null && item.GemItems.Count > 0)
            {
                foreach (var gem in item.GemItems)
                {
                    var gv = new ItemView
                    {
                        Item = gem,
                        PicIndex = gem.MetaData != null ? gem.MetaData.PicIndex : 0,
                        Equip = ItemToEquip(gem),
                        Pos = EPos.InSocket,
                        W = 1,
                        H = 1,
                        Parent = view
                    };
                    view.Gems.Add(gv);
                }
            }
        }

        // ================= 绘制 =================

        private bool IsItemShown(ItemView v)
        {
            if (v.InRecycle) return false;
            if (v.Pos == EPos.InMouse) return true;
            if (IsCorpse(v.Pos)) return chkCorpse.IsChecked == true;
            if (IsMercenary(v.Pos)) return chkMerc.IsChecked == true;
            if (HasII(v.Pos)) return v.SubSlot == (chkSecondHand.IsChecked == true ? 1 : 0);
            return true;
        }

        private void Render()
        {
            ItemCanvas.Children.Clear();
            _gemRects.Clear();

            // 网格背景与边框
            for (int i = 0; i < (int)EPos.GridCount; ++i)
            {
                var g = _grids[i];
                if (i == (int)EPos.Stash && _isD2R) continue;   // D2R 用大箱子那一格（同一矩形）
                AddRect(g.Left, g.Top, g.Col * GW, g.Row * GW, "#FF2A2A2A", "#FF3C3C3C");
                for (int x = 1; x < g.Col; ++x) AddLine(g.Left + x * GW, g.Top, g.Left + x * GW, g.Top + g.Row * GW);
                for (int y = 1; y < g.Row; ++y) AddLine(g.Left, g.Top + y * GW, g.Left + g.Col * GW, g.Top + y * GW);
            }
            // 装备位边框
            for (int i = (int)EPos.Head; i <= (int)EPos.Golem; ++i)
            {
                var g = _grids[i];
                if (IsGrid(g.Pos) || g.Pos == EPos.InSocket) continue;
                if (IsCorpse(g.Pos) && chkCorpse.IsChecked != true) continue;
                if (IsMercenary(g.Pos) && chkMerc.IsChecked != true) continue;
                AddRect(g.Left, g.Top, g.Col * GW, g.Row * GW, "#001A1A1A", "#FF3C3C3C");
            }

            // 容器网格标题：统一画在各自网格“上方独立一行”，绝不压在格子/物品上。
            var lm = AppState.Meta;
            var stash = _grids[(int)(_isD2R ? EPos.StashD2R : EPos.Stash)];
            DrawCaption(stash.Left, stash.Top - 18, UiText.Stash);
            var inv = _grids[(int)EPos.Inventory];
            DrawCaption(inv.Left, inv.Top - 18, UiText.Inventory);
            var belt = _grids[(int)EPos.InBelt];
            DrawCaption(belt.Left, belt.Top - 18, lm != null ? lm.CharItemsUI(3) : "腰带");
            var sock = _grids[(int)EPos.InSocket];
            // 镶嵌孔、方块各自正上方独立一行，左对齐网格左边，互不压格
            DrawCaption(sock.Left, sock.Top - 18, lm != null ? lm.CharItemsUI(0) : "孔");
            var cube = _grids[(int)EPos.Cube];
            DrawCaption(cube.Left, cube.Top - 18, lm != null ? lm.CharItemsUI(2) : "方块");

            // 装备组标题：放在整组装备正上方的空白行（头格 Top=30，标题取 y=6），不压任何格子
            var head = _grids[(int)EPos.Head];
            DrawCaption(head.Left - 80, 6, UiText.Equipment);
            var golem = _grids[(int)EPos.Golem];
            DrawCaption(golem.Left, 6, lm != null ? lm.CharItemsUI(1) : "金属石魔");
            if (chkCorpse.IsChecked == true)
            {
                var ch = _grids[(int)EPos.CorpseHead];
                DrawCaption(ch.Left - 80, 6, lm != null ? lm.CharItemsUI(4) : "尸体");
            }
            if (chkMerc.IsChecked == true)
            {
                var mh = _grids[(int)EPos.MercenaryHead];
                DrawCaption(mh.Left - 80, mh.Top - 18, lm != null ? lm.CharItemsUI(5) : "雇佣兵");
            }

            // 物品
            foreach (var v in _views)
            {
                if (v == _picked) continue;
                if ((int)v.Pos >= (int)EPos.PositionEnd) continue;   // 手持态物品无格位表，跳过
                if (!IsItemShown(v)) continue;
                DrawItem(v, false);
            }

            // 选中物品的镶嵌孔
            if (_selected != null && _selected.Gems.Count > 0 && IsItemShown(_selected))
            {
                for (int i = 0; i < _selected.Gems.Count && i < MAX_SOCKETS; ++i)
                {
                    var gem = _selected.Gems[i];
                    var img = IconProvider.Get(gem.PicIndex);
                    var sk = _grids[(int)EPos.InSocket];
                    double gx = sk.Left + i * GW;
                    // 登记该槽位的实际可视矩形，供命中判定使用（与绘制严格同源）
                    _gemRects.Add(new KeyValuePair<Rect, ItemView>(new Rect(gx, sk.Top, GW, GW), gem));
                    if (img != null)
                    {
                        var im = new Image { Source = img, Width = GW, Height = GW, Stretch = Stretch.Uniform };
                        Canvas.SetLeft(im, gx);
                        Canvas.SetTop(im, sk.Top);
                        ItemCanvas.Children.Add(im);
                    }
                    // 选中的已镶嵌宝石：金色高亮框（对应 MFC g == m_iSelectedSocketIndex 的描边）
                    if (gem == _selectedSocket)
                    {
                        var gs = new Rectangle
                        {
                            Width = GW,
                            Height = GW,
                            Stroke = new SolidColorBrush(Color.FromRgb(0xFF, 0xD0, 0x40)),
                            StrokeThickness = 1.5,
                            Fill = Brushes.Transparent
                        };
                        Canvas.SetLeft(gs, gx);
                        Canvas.SetTop(gs, sk.Top);
                        ItemCanvas.Children.Add(gs);
                    }
                }
            }

            // 选中高亮
            if (_selected != null && _selected != _picked && IsItemShown(_selected))
            {
                var r = _grids[(int)_selected.Pos].IndexToXY(_selected.X, _selected.Y, _selected.W, _selected.H);
                var sel = new Rectangle
                {
                    Width = Math.Max(GW, _selected.W * GW),
                    Height = Math.Max(GW, _selected.H * GW),
                    Stroke = new SolidColorBrush(Color.FromRgb(0xFF, 0xD0, 0x40)),
                    StrokeThickness = 1.5,
                    Fill = Brushes.Transparent
                };
                Canvas.SetLeft(sel, r.X);
                Canvas.SetTop(sel, r.Y);
                ItemCanvas.Children.Add(sel);
            }

            // 鼠标拿起的物品跟随光标
            if (_picked != null)
            {
                var img = IconProvider.Get(_picked.PicIndex);
                if (img != null)
                {
                    double pw = Math.Max(GW, _picked.W * GW), ph = Math.Max(GW, _picked.H * GW);
                    // 仅让跟随光标的这一个图标退出命中：它本就只是光标视觉，不应吃掉“放下”那一下点击。
                    // 其余网格/物品图元保持默认可命中——WPF 路由事件会冒泡到 Canvas，落点统一走几何 HitTest。
                    var im = new Image { Source = img, Width = pw, Height = ph, Stretch = Stretch.Fill, Opacity = 0.78, IsHitTestVisible = false };
                    Canvas.SetLeft(im, _mousePos.X - pw / 2);
                    Canvas.SetTop(im, _mousePos.Y - ph / 2);
                    Panel.SetZIndex(im, 100);
                    ItemCanvas.Children.Add(im);
                }
            }
        }

        private void DrawItem(ItemView v, bool ghost)
        {
            var r = _grids[(int)v.Pos].IndexToXY(v.X, v.Y, v.W, v.H);
            double dw = Math.Max(GW, v.W * GW), dh = Math.Max(GW, v.H * GW);
            var img = IconProvider.Get(v.PicIndex);
            if (img != null)
            {
                // 图标必须缩放到占用格数对应的矩形（原 MFC 用 StretchBlt 拉满 w*cell × h*cell），
                // 否则按原始像素摆放会与高亮框、命中区错位。
                var im = new Image { Source = img, Width = dw, Height = dh, Stretch = Stretch.Fill };
                if (ghost) im.Opacity = 0.6;
                im.ToolTip = ItemName(v.Item);
                im.SnapsToDevicePixels = true;
                Canvas.SetLeft(im, r.X);
                Canvas.SetTop(im, r.Y);
                ItemCanvas.Children.Add(im);
            }
            else
            {
                AddRect(r.X, r.Y, dw, dh, "#FF404040", "#FF707070");
            }
        }

        private void AddRect(double l, double t, double w, double h, string fill, string stroke)
        {
            var rc = new Rectangle { Width = w, Height = h, Fill = new SolidColorBrush((Color)ColorConverter.ConvertFromString(fill)),
                Stroke = new SolidColorBrush((Color)ColorConverter.ConvertFromString(stroke)), StrokeThickness = 1 };
            Canvas.SetLeft(rc, l); Canvas.SetTop(rc, t);
            ItemCanvas.Children.Add(rc);
        }

        private void AddLine(double x1, double y1, double x2, double y2)
        {
            var ln = new Line { X1 = x1, Y1 = y1, X2 = x2, Y2 = y2, Stroke = new SolidColorBrush(Color.FromRgb(0x3C, 0x3C, 0x3C)), StrokeThickness = 1 };
            ItemCanvas.Children.Add(ln);
        }

        private void DrawCaption(double l, double t, string text)
        {
            // 标题加不透明深色衬底，避免压在物品图标或网格线上时看不清
            var tb = new TextBlock
            {
                Text = text,
                Foreground = new SolidColorBrush(Color.FromRgb(0xC8, 0xA9, 0x51)),
                FontSize = 12,
                FontWeight = FontWeights.SemiBold,
                Background = new SolidColorBrush(Color.FromArgb(0xE6, 0x12, 0x12, 0x12)),
                Padding = new Thickness(3, 1, 3, 1),
            };
            Canvas.SetLeft(tb, l); Canvas.SetTop(tb, t);
            Panel.SetZIndex(tb, 200);
            ItemCanvas.Children.Add(tb);
        }

        // ================= 命中测试 =================

        private ItemView HitTest(Point p)
        {
            for (int i = _views.Count - 1; i >= 0; --i)
            {
                var v = _views[i];
                if (v == _picked) continue;
                if ((int)v.Pos >= (int)EPos.PositionEnd) continue;   // 手持态物品无格位表，跳过
                if (!IsItemShown(v)) continue;
                var r = _grids[(int)v.Pos].IndexToXY(v.X, v.Y, v.W, v.H);
                double w = Math.Max(GW, v.W * GW), h = Math.Max(GW, v.H * GW);
                if (p.X >= r.X && p.X < r.X + w && p.Y >= r.Y && p.Y < r.Y + h) return v;
            }
            return null;
        }

        /// <summary>
        /// 命中镶嵌孔里某一颗已镶嵌宝石：仅当前选中主物品会把宝石画在镶嵌孔横条上，
        /// 槽号即该宝石在父物品 Gems 列表中的下标（与 MFC vGemItems 槽位一致）。
        /// </summary>
        private ItemView HitSocketGem(Point p)
        {
            // 直接按 Render 时登记的“实际可视矩形”判定，做到所见即所点；
            // 不再重新推算几何，避免与实际绘制来源不一致时点不中。
            for (int i = _gemRects.Count - 1; i >= 0; --i)
            {
                if (_gemRects[i].Key.Contains(p)) return _gemRects[i].Value;
            }
            return null;
        }

        /// <summary>点是否落在镶嵌孔横条（整个 6×1 网格）区域内，含空槽，用于保留选中态。</summary>
        private bool IsInSocketRect(Point p)
        {
            var sk = _grids[(int)EPos.InSocket];
            return p.X >= sk.Left && p.X < sk.Left + sk.Col * GW &&
                   p.Y >= sk.Top && p.Y < sk.Top + sk.Row * GW;
        }

        /// <summary>同步头部 3-bit 镶嵌数 NGems 为实际宝石数（删宝石后必须调用，否则下次读档截断）。</summary>
        private static void SyncGemCount(ItemView parent)
        {
            var item = parent?.Item;
            if (item?.ItemInfo?.ExtItemInfo != null)
                item.ItemInfo.ExtItemInfo.NGems = (byte)parent.Gems.Count;
        }

        /// <summary>删除一颗已镶嵌宝石：从父物品槽位移除、同步 NGems，不进回收站、不动主物品。</summary>
        private void RemoveSocketGem(ItemView gem)
        {
            var parent = gem?.Parent;
            if (parent == null) return;
            parent.Gems.Remove(gem);
            parent.Item?.GemItems?.Remove(gem.Item);
            SyncGemCount(parent);
            if (_selectedSocket == gem) _selectedSocket = null;
            Render();
        }

        private EPos FindGridAt(Point p)
        {
            // 重排后腰带(口袋下方)与方块(镶嵌孔下方)已左右/上下分开，正常不再重叠；
            // 仍保留优先级，仅用于相邻边缘容错：装备位最上、腰带/普通网格/镶嵌孔次之、方块兜底。
            EPos best = (EPos)(-1);
            int bestRank = -1;
            for (int i = 0; i < _grids.Length; ++i)
            {
                var g = _grids[i];
                if (IsCorpse(g.Pos) && chkCorpse.IsChecked != true) continue;
                if (IsMercenary(g.Pos) && chkMerc.IsChecked != true) continue;
                if (!(p.X >= g.Left && p.X < g.Left + g.Col * GW && p.Y >= g.Top && p.Y < g.Top + g.Row * GW))
                    continue;

                int rank;
                if (g.Pos == EPos.InBelt) rank = 30;                 // 腰带格压在方块之上，最高优先
                else if (g.Pos == EPos.Cube) rank = 10;              // 方块让位于腰带
                else if (IsGrid(g.Pos) || g.Pos == EPos.InSocket) rank = 20;
                else rank = 40;                                       // 装备位最上层
                if (rank > bestRank) { bestRank = rank; best = g.Pos; }
            }
            return best;
        }

        private int RemoveFromGrid(ItemView v)
        {
            int index = _views.IndexOf(v);
            if (v.Pos >= 0 && v.Pos < EPos.PositionEnd) _grids[(int)v.Pos].ClearItem(index);
            return index;
        }

        // ================= 鼠标交互 =================

        private void OnCanvasMouseDown(object sender, MouseButtonEventArgs e)
        {
            if (!_hasChar) return;
            var p = e.GetPosition(ItemCanvas);
            _mousePos = p;

            if (_picked != null)
            {
                // 已手持：本次按下即尝试在该点放下（对齐 MFC OnLButtonDown 的“放下”分支）。
                FinishDrop(p);
                Render();
                return;
            }

            // 点在已镶嵌宝石上：只选中该宝石用于右键操作（导出/修改/复制/从当前新建/删除），
            // 不把它从孔里拿起，更不能清空当前主物品。
            var socketGem = HitSocketGem(p);
            if (socketGem != null)
            {
                _selectedSocket = socketGem;
                Render();
                return;
            }
            // 点在镶嵌孔横条的空槽上：保留主物品选中与已显示的宝石，不拿起、不清空。
            if (IsInSocketRect(p)) return;

            var hit = HitTest(p);
            _selected = hit;
            _selectedSocket = null;

            if (hit != null)
            {
                // 对齐 MFC：按下瞬间从网格移除并拿起（IN_MOUSE），后续移动跟随，再点一下放下。
                RemoveFromGrid(hit);
                hit.Pos = EPos.InMouse;
                _picked = hit;
                HideTip();   // 手持期间必须收起悬浮窗：它是独立顶层窗口，会挡住后续落点点击
            }
            Render();
        }

        private void OnCanvasMouseMove(object sender, MouseEventArgs e)
        {
            var p = e.GetPosition(ItemCanvas);
            if (_picked != null)
            {
                _mousePos = p;   // 仅让手持物跟随光标，不改变拿起/放下状态
                HideTip();       // 手持时始终保持悬浮窗关闭
                Render();
                return;
            }
            UpdateTip(e);
        }

        private void OnCanvasMouseUp(object sender, MouseButtonEventArgs e)
        {
            // MFC 没有 OnLButtonUp 的放置逻辑：拿起/放下都在按下时完成，松开仅收尾。
            RefreshRecycleList();
        }

        /// <summary>手持物在指定点落位：成功放下（必要时与目标格单物交换）；放不下则保持手持。</summary>
        private void FinishDrop(Point p)
        {
            if (_picked == null) return;
            int r = DropHeldAt(p);
            if (r == -1)
            {
                if (_selectedSocket == _picked) _selectedSocket = null;
                _picked = null;
            }
            else if (r >= 0)
            {
                // 与目标格物品交换：当前物已落下，被挤出的物品转为手持。
                if (_selectedSocket == _picked) _selectedSocket = null;
                _picked = _views[r];
                RemoveFromGrid(_picked);
                _picked.Pos = EPos.InMouse;
            }
            // r == -2：放不下，保持手持（与 MFC 一致，不擅自移动物品）。
        }

        private void OnCanvasMouseLeave(object sender, MouseEventArgs e)
        {
            HideTip();   // 离开画布一律收起，避免悬浮窗遗留遮挡
        }

        // ================= 物品悬浮提示窗（对应 CDlgSuspend / ShowItemInfoDlg） =================

        /// <summary>鼠标在网格上移动时更新悬浮提示窗：命中可读物品就显示，否则收起。</summary>
        private void UpdateTip(MouseEventArgs e)
        {
            if (!_hasChar || chkNoTip.IsChecked == true)
            {
                HideTip();
                return;
            }
            var p = e.GetPosition(ItemCanvas);
            var socketGem = HitSocketGem(p);
            var hit = socketGem ?? HitTest(p);
            // 未知/未读取物品：其扩展信息不存在，按“无物品”处理后收起（与原 ShowItemInfoDlg 一致）
            if (hit == null || hit.Item == null || hit.Item.IsUnknown || !hit.Item.IsReadable)
            {
                HideTip();
                return;
            }
            var meta = AppState.Meta;
            if (meta == null)
            {
                HideTip();
                return;
            }
            _tipItem = hit.Item;
            // 已镶嵌宝石自身没有再嵌宝石，传 0；普通物品传它实际镶嵌数
            var lines = meta.BuildItemTip(hit.Item, socketGem != null ? 0 : hit.Gems.Count, BuildOwnedCodes());
            ShowTip(lines, e);
        }

        /// <summary>像游戏一样列出整套部件：收集当前角色已拥有的套装部件 code（4 字节小端，含尾部空格）。</summary>
        private List<uint> BuildOwnedCodes()
        {
            var owned = new List<uint>();
            foreach (var v in _views)
            {
                var it = v.Item;
                if (it == null || it.Ear || it.IsUnknown || !it.IsReadable || it.ItemInfo == null) continue;
                if (v.Pos == EPos.InSocket) continue;   // 镶嵌物不算独立拥有的套装部件
                if (!it.IsSet()) continue;
                var bc = it.ItemInfo.TypeName;
                var dw = (uint)bc[0] | ((uint)bc[1] << 8) | ((uint)bc[2] << 16) | ((uint)bc[3] << 24);
                if (!owned.Contains(dw)) owned.Add(dw);
            }
            return owned;
        }

        /// <summary>把提示行填进 Popup，紧贴鼠标光标显示：采用 PlacementMode.MousePoint，
        /// 由 WPF 自动避开光标、在屏幕边缘自动翻转并钳制在屏幕内。
        /// TipLine 的 Text/Color 是只读字段，WPF 绑定对字段无效，因此这里手动逐行构建 TextBlock。</summary>
        private void ShowTip(List<TipLine> lines, MouseEventArgs e)
        {
            if (lines == null || lines.Count == 0)
            {
                HideTip();
                return;
            }

            tipList.Children.Clear();
            foreach (var ln in lines)
            {
                // 全部行水平居中；物品名称行（IsName）加粗。
                // HorizontalAlignment=Stretch + TextAlignment=Center，使短行在按最长行定宽的面板内也居中。
                tipList.Children.Add(new TextBlock
                {
                    Text = ln.Text ?? string.Empty,
                    Foreground = TipBrush(ln.Color),
                    TextWrapping = TextWrapping.Wrap,
                    TextAlignment = TextAlignment.Center,
                    HorizontalAlignment = HorizontalAlignment.Stretch,
                    FontSize = 12,
                    FontWeight = ln.IsName ? FontWeights.Bold : FontWeights.Normal,
                    Margin = new Thickness(0, 1, 0, 1),
                });
            }

            // 直接以屏幕坐标里的鼠标点为锚（PlacementMode.MousePoint）：WPF 会自动让框避开光标，
            // 靠近屏幕边缘时自动翻到另一侧并钳制在屏幕内，不依赖画布 RenderSize/滚动位置，
            // 也不存在“首次测量拿不到尺寸、误用最大高度导致整框飞到页面顶部”的问题。
            tipPopup.Placement = PlacementMode.MousePoint;
            tipPopup.PlacementTarget = null;
            tipPopup.HorizontalOffset = 14;
            tipPopup.VerticalOffset = 14;
            tipPopup.IsOpen = true;
        }

        /// <summary>悬浮行颜色，取值与原工程 CDlgSuspend::FONT_COLOR 一一对应（与转换类保持一致）。</summary>
        private static Brush TipBrush(TipColor c)
        {
            switch (c)
            {
                case TipColor.Blue: return Frozen(0x3D, 0x6E, 0xFF);
                case TipColor.Green: return Brushes.LimeGreen;
                case TipColor.Rare: return Brushes.Gold;
                case TipColor.Unique: return new SolidColorBrush(Color.FromRgb(0x94, 0x80, 0x64));
                case TipColor.Craft: return Brushes.Orange;
                case TipColor.Red: return new SolidColorBrush(Color.FromRgb(0xFF, 0x28, 0x28));
                case TipColor.Gray: return new SolidColorBrush(Color.FromRgb(0xB4, 0xB4, 0xB4));
                default: return Brushes.White;
            }
        }

        private static SolidColorBrush Frozen(byte r, byte g, byte b)
        {
            var br = new SolidColorBrush(Color.FromRgb(r, g, b));
            br.Freeze();
            return br;
        }

        private void HideTip()
        {
            if (tipPopup != null && tipPopup.IsOpen) tipPopup.IsOpen = false;
            tipList?.Children.Clear();
            _tipItem = null;
        }

        /// <summary>
        /// 在指定画布坐标尝试把当前手持物品放下。返回：
        /// -1=成功放下（无交换）；≥0=成功并与该索引物品交换（MFC 目标格单物时拿起它）；
        /// -2=该点放不下。普通网格按点击点居中对齐，装备位按槽号。
        /// </summary>
        private int DropHeldAt(Point p)
        {
            if (_picked == null) return -2;
            var target = FindGridAt(p);
            if (target == (EPos)(-1)) return -2;
            // 镶嵌孔横条不是普通存放格：左键拖放不把物品塞进去（避免普通物品坐标错乱），
            // 宝石镶嵌仍走原有的选中主物品 + 右键流程（对齐 MFC IsSockets 的特殊处理）。
            if (target == EPos.InSocket) return -2;

            var g = _grids[(int)target];
            int sub = HasII(target) ? (chkSecondHand.IsChecked == true ? 1 : 0) : 0;
            int x = 0, y = 0;
            if (IsGrid(target))
            {
                x = (int)((p.X - g.Left) / GW - (_picked.W - 1) / 2.0);
                y = (int)((p.Y - g.Top) / GW - (_picked.H - 1) / 2.0);
                x = Math.Max(0, Math.Min(g.Col - _picked.W, x));
                y = Math.Max(0, Math.Min(g.Row - _picked.H, y));
            }
            int index = _views.IndexOf(_picked);
            int sx = IsGrid(target) ? x : sub;
            int sy = IsGrid(target) ? y : sub;
            var r = g.Put(index, sx, sy, _picked.W, _picked.H, _picked.Equip, index);
            if (r.Key)
            {
                _picked.Pos = target;
                _picked.X = x; _picked.Y = y; _picked.SubSlot = sub;
                return -1;
            }
            // 目标恰好被另一个物品占据（MFC：腾出它→放入手持物→把它拿起）。
            if (r.Value >= 0 && r.Value != index)
            {
                var other = _views[r.Value];
                g.ClearItem(r.Value);
                var r2 = g.Put(index, sx, sy, _picked.W, _picked.H, _picked.Equip, index);
                if (r2.Key)
                {
                    _picked.Pos = target;
                    _picked.X = x; _picked.Y = y; _picked.SubSlot = sub;
                    other.Pos = EPos.InMouse;
                    return r.Value;
                }
                // 二次放入失败（理论不该发生）：还原占用
                if (IsGrid(target)) g.ForcePut(r.Value, other.X, other.Y, other.W, other.H);
                else g.ForcePut(r.Value, other.SubSlot, 0, other.W, other.H);
            }
            return -2;
        }

        private void MoveToRecycle(ItemView v)
        {
            if (v.InRecycle) return;
            v.InRecycle = true;
            v.Pos = EPos.InRecycle;
            _recycle.Add(v);
        }

        private void OnCanvasRightDown(object sender, MouseButtonEventArgs e)
        {
            if (!_hasChar) return;
            var p = e.GetPosition(ItemCanvas);

            // 目标解析顺序与 MFC 一致：先镶嵌孔宝石（m_iSelectedSocketIndex），再普通物品，否则空白。
            var socketGem = HitSocketGem(p);
            var hit = socketGem ?? HitTest(p);

            if (socketGem != null)
            {
                // 点中的是已镶嵌宝石：主物品保持选中（宝石正是画在它的镶嵌孔上），仅切换选中的宝石
                _selectedSocket = socketGem;
            }
            else if (hit != null)
            {
                _selected = hit;
                _selectedSocket = null;
            }
            // 点空白：保留当前选中态（与上一版一致，避免右键空白误清空），但不再有宝石目标
            Render();

            var menu = new ContextMenu();

            if (socketGem != null)
            {
                // 镶嵌宝石：导出 / 修改 / 复制 / 从当前新建 / 删除（抠出）。无导入、粘贴、新建物品。
                menu.Items.Add(MenuItemFor(P(1, "导出物品"), () => ExportItem(socketGem), socketGem.Item != null));
                menu.Items.Add(new Separator());
                menu.Items.Add(MenuItemFor(P(4, "修改物品"), () => RaiseEdit(socketGem),
                    socketGem.Item != null && socketGem.Item.IsEditable));
                menu.Items.Add(MenuItemFor(P(2, "复制"), () => _clipboard = socketGem.Item,
                    socketGem.Item != null && !socketGem.Item.IsBox()));
                menu.Items.Add(new Separator());
                menu.Items.Add(MenuItemFor(P(6, "新建自"), () => NewFrom(socketGem), socketGem.Item != null));
                menu.Items.Add(MenuItemFor(P(7, "删除"), () => RemoveSocketGem(socketGem), true));
            }
            else
            {
                menu.Items.Add(MenuItemFor(P(0, "导入物品"), ImportItem, hit == null));
                menu.Items.Add(MenuItemFor(P(1, "导出物品"), () => ExportItem(hit), hit != null && hit.Item != null));
                menu.Items.Add(new Separator());
                menu.Items.Add(MenuItemFor(P(4, "修改物品"), () => RaiseEdit(hit),
                    hit != null && hit.Item != null && hit.Item.IsEditable));
                menu.Items.Add(MenuItemFor(P(2, "复制"), () => _clipboard = hit.Item,
                    hit != null && hit.Item != null && !hit.Item.IsBox()));
                menu.Items.Add(MenuItemFor(P(3, "粘贴"), () => PasteInto(hit), _clipboard != null));
                menu.Items.Add(new Separator());
                menu.Items.Add(MenuItemFor(P(5, "新建物品"), () => OnNewItem(this, new RoutedEventArgs()), hit == null));
                menu.Items.Add(MenuItemFor(P(6, "新建自"), () => NewFrom(hit), hit != null && hit.Item != null));
                menu.Items.Add(MenuItemFor(P(7, "删除到回收站"), () => RemoveItem(hit), hit != null));
            }

            menu.IsOpen = true;
            e.Handled = true;
        }

        private static string P(uint index, string fallback)
        {
            var s = AppState.Meta != null ? AppState.Meta.CharItemPopupMenu(index) : null;
            return string.IsNullOrEmpty(s) ? fallback : s;
        }

        private void RemoveItem(ItemView v)
        {
            if (v == null) return;
            RemoveFromGrid(v);
            MoveToRecycle(v);
            RefreshRecycleList();
            Render();
        }

        /// <summary>导入单件物品文件（.d2i），对应 OnItemImport。</summary>
        private void ImportItem()
        {
            var dlg = new Microsoft.Win32.OpenFileDialog
            {
                Filter = "Diablo II Item(*.d2i)|*.d2i|All File(*.*)|*.*",
                CheckFileExists = true
            };
            if (dlg.ShowDialog() != true) return;
            if (!D2ItemFile.TryReadFile(dlg.FileName, out var item)) return;
            HoldNewItem(item);
        }

        /// <summary>导出单件物品为 .d2i，对应 OnItemExport。</summary>
        private void ExportItem(ItemView v)
        {
            if (v == null || v.Item == null) return;
            var dlg = new Microsoft.Win32.SaveFileDialog
            {
                Filter = "Diablo II Item(*.d2i)|*.d2i|All File(*.*)|*.*",
                FileName = (v.Item.ItemData != null && AppState.Meta != null
                    ? AppState.Meta.ItemName(v.Item.ItemData.NameIndex)
                    : "item") + ".d2i",
                OverwritePrompt = true
            };
            if (dlg.ShowDialog() != true) return;
            D2ItemFile.WriteFile(v.Item, dlg.FileName);
        }

        /// <summary>以所选物品为模板新建一件物品并继承其属性列表，对应 OnItemNewFrom。</summary>
        private void NewFrom(ItemView v)
        {
            if (v == null || v.Item == null) return;
            var dlg = new Dialogs.NewItemDialog { Owner = Window.GetWindow(this) };
            if (dlg.ShowDialog() != true || dlg.ResultItem == null) return;
            CopyPropertyList(v.Item, dlg.ResultItem);
            HoldNewItem(dlg.ResultItem);
        }

        private static void CopyPropertyList(CD2Item src, CD2Item dst)
        {
            var s = src?.ItemInfo?.TypeSpecificInfo;
            var d = dst?.ItemInfo?.TypeSpecificInfo;
            if (s == null || d == null) return;
            d.PropertyList.Properties.Clear();
            d.PropertyList.DwVersion = s.PropertyList.DwVersion;
            d.PropertyList.EndFlag = s.PropertyList.EndFlag;
            foreach (var p in s.PropertyList.Properties) d.PropertyList.Properties.Add(p);
        }

        private static MenuItem MenuItemFor(string header, Action act, bool enabled = true)
        {
            var mi = new MenuItem { Header = header, IsEnabled = enabled };
            mi.Click += (s, e) => { if (mi.IsEnabled) act(); };
            return mi;
        }

        private void OnCanvasMouseWheel(object sender, MouseWheelEventArgs e)
        {
            if (!_hasChar) return;
            chkSecondHand.IsChecked = e.Delta > 0;
            e.Handled = true;
        }

        // ================= 按钮与选项 =================

        private void OnCorpseChanged(object sender, RoutedEventArgs e)
        {
            if (_hasChar && chkCorpse.IsChecked == true && !AppState.Character.HasCorpse())
            {
                // 勾选显示尸体但存档里没有：清空该区视图，等待用户放置
            }
            Render();
        }

        private void OnSecondHandChanged(object sender, RoutedEventArgs e) => Render();

        private void OnMercChanged(object sender, RoutedEventArgs e)
        {
            UpdateEnabled();
            Render();
        }

        private void UpdateEnabled()
        {
            bool m = chkMerc.IsChecked == true;
            cmbMercType.IsEnabled = m;
            cmbMercName.IsEnabled = m;
            txtMercExp.IsEnabled = m;
            chkMercDead.IsEnabled = m;
            btnDelete.IsEnabled = _selected != null || lstRecycle.SelectedIndex >= 0;
            btnCopy.IsEnabled = _selected != null;
            btnEdit.IsEnabled = _selected != null;
            btnPaste.IsEnabled = _clipboard != null;
        }

        private void OnNewItem(object sender, RoutedEventArgs e)
        {
            var dlg = new Dialogs.NewItemDialog { Owner = Window.GetWindow(this) };
            if (dlg.ShowDialog() == true && dlg.ResultItem != null)
                HoldNewItem(dlg.ResultItem);
        }

        /// <summary>
        /// 新建/导入/粘贴得到的物品：对齐 MFC，一律置为 iLocation=4（被鼠标拿起），
        /// 图标粘在鼠标上，由玩家在目标网格左键点击落位，而不是直接塞进背包左上角。
        /// </summary>
        private void HoldNewItem(CD2Item item)
        {
            if (item == null) return;
            item.Location = 4;
            AddItemInGrid(item, 0);
            // 若已有手持物导致新件未成为 _picked（AddItemInGrid 不会替换），强制让新件跟随鼠标。
            var nv = _views.Count > 0 ? _views[_views.Count - 1] : null;
            if (nv != null && nv.Pos == EPos.InMouse) _picked = nv;
            // 立即出现在当前鼠标位置；取不到则用画布中心，避免停在 (0,0)。
            _mousePos = Mouse.GetPosition(ItemCanvas);
            if (_mousePos.X <= 0 && _mousePos.Y <= 0)
                _mousePos = new Point(ItemCanvas.ActualWidth / 2, ItemCanvas.ActualHeight / 2);
            Render();
        }

        private void OnEditItem(object sender, RoutedEventArgs e) => RaiseEdit(_selected);

        private void RaiseEdit(ItemView v)
        {
            if (v == null || v.Item == null) return;
            var dlg = new Dialogs.FoundryDialog(v.Item) { Owner = Window.GetWindow(this) };
            if (dlg.ShowDialog() == true)
            {
                v.PicIndex = v.Item.MetaData != null ? v.Item.MetaData.PicIndex : 0;
                Render();
            }
        }

        private void OnCopyItem(object sender, RoutedEventArgs e)
        {
            if (_selected != null) _clipboard = _selected.Item;
            UpdateEnabled();
        }

        private void OnPasteItem(object sender, RoutedEventArgs e) => PasteInto(null);

        private void PasteInto(ItemView at)
        {
            if (_clipboard == null) return;
            // 对齐 MFC OnItemPaste：原工程是 CD2Item item(剪贴板物品) —— 拷贝构造出一个独立对象，
            // 再置 iLocation=4 被鼠标拿起。这里必须同样深拷贝，不能直接把剪贴板里的同一对象再放进网格，
            // 否则复制件与原件共用坐标/属性，保存后互相覆盖，进游戏看不到（“复制保存无效”的根因）。
            var copy = ItemCloner.Clone(_clipboard);
            if (copy == null) return;
            HoldNewItem(copy);
        }

        private void OnDeleteItem(object sender, RoutedEventArgs e)
        {
            if (lstRecycle.SelectedIndex >= 0)
            {
                var v = _recycle[lstRecycle.SelectedIndex];
                _views.Remove(v);
                _recycle.Remove(v);
                if (_selected == v) _selected = null;
                if (_selectedSocket != null && _selectedSocket.Parent == v) _selectedSocket = null;
                RefreshRecycleList();
                Render();
                return;
            }
            if (_selected != null)
            {
                RemoveFromGrid(_selected);
                MoveToRecycle(_selected);
                _selected = null;
                RefreshRecycleList();
                Render();
            }
        }

        private void OnClearRecycle(object sender, RoutedEventArgs e)
        {
            foreach (var v in _recycle) _views.Remove(v);
            _recycle.Clear();
            lstRecycle.Items.Clear();
            Render();
        }

        private void OnRecycleRestore(object sender, MouseButtonEventArgs e)
        {
            if (lstRecycle.SelectedIndex < 0) return;
            var v = _recycle[lstRecycle.SelectedIndex];
            _recycle.Remove(v);
            v.InRecycle = false;
            v.Pos = EPos.InMouse;
            _picked = v;
            _mousePos = new Point(10, 10);
            RefreshRecycleList();
            Render();
        }

        private void RefreshRecycleList()
        {
            int sel = lstRecycle.SelectedIndex;
            lstRecycle.Items.Clear();
            foreach (var v in _recycle) lstRecycle.Items.Add(ItemName(v.Item));
            if (sel >= 0 && sel < lstRecycle.Items.Count) lstRecycle.SelectedIndex = sel;
            lstRecycle.ToolTip = AppState.Meta != null ? AppState.Meta.CharItemsUI(10) : "双击还原物品";
            UpdateEnabled();
        }

        // ================= 雇佣兵下拉 =================

        private void LoadMercTypeCombo()
        {
            var m = AppState.Meta;
            int keep = cmbMercType.SelectedIndex;
            cmbMercType.Items.Clear();
            if (m == null) return;
            uint n = m.SectionSize(LangSection.MERCENARY_TYPE_NAME);
            if (n == 0) n = 6;
            for (uint i = 0; i < n; ++i)
            {
                var s = m.MercenaryTypeName(i);
                cmbMercType.Items.Add(string.IsNullOrEmpty(s) ? i.ToString(CultureInfo.InvariantCulture) : s);
            }
            if (keep >= 0 && keep < cmbMercType.Items.Count) cmbMercType.SelectedIndex = keep;
        }

        private static int MercNameGroup(int name)
        {
            if (name < 0) return -1;
            int[] NAME_INDEX = { 5, 14, 23, 29, 35 };
            int[] TYPE_INDEX = { 0, 1, 2, 3, 1, 3 };
            int t = 0;
            while (t < NAME_INDEX.Length && NAME_INDEX[t] < name) ++t;
            return TYPE_INDEX[Math.Min(t, TYPE_INDEX.Length - 1)];
        }

        private void OnMercTypeChanged(object sender, SelectionChangedEventArgs e)
        {
            var m = AppState.Meta;
            int keep = cmbMercName.SelectedIndex;
            cmbMercName.Items.Clear();
            if (m == null) return;
            int g = MercNameGroup(cmbMercType.SelectedIndex);
            uint n = 0;
            switch (g)
            {
                case 0: n = m.SectionSize(LangSection.MERCENARY_NAME_SCOUT); break;
                case 1: n = m.SectionSize(LangSection.MERCENARY_NAME_MERC); break;
                case 2: n = m.SectionSize(LangSection.MERCENARY_NAME_SOR); break;
                case 3: n = m.SectionSize(LangSection.MERCENARY_NAME_BAR); break;
                default: n = 0; break;
            }
            for (uint i = 0; i < n; ++i)
            {
                string s;
                switch (g)
                {
                    case 0: s = m.MercenaryScoutName(i); break;
                    case 1: s = m.MercenaryMercName(i); break;
                    case 2: s = m.MercenarySorcerorName(i); break;
                    case 3: s = m.MercenaryBarbarianName(i); break;
                    default: s = ""; break;
                }
                // 名字索引 0 是合法名字（如 Rogue 的 "Aliza"），不再强制显示为空占位
                cmbMercName.Items.Add(string.IsNullOrEmpty(s) ? i.ToString(CultureInfo.InvariantCulture) : s);
            }
            if (keep >= 0 && keep < cmbMercName.Items.Count) cmbMercName.SelectedIndex = keep;
        }

        // ================= 辅助 =================

        private static int EquipSlotPosition(EPos pos, int sub)
        {
            int basePos;
            if (IsCorpse(pos)) basePos = (int)pos - ((int)EPos.CorpseHead - 1);
            else if (pos == EPos.MercenaryHead) basePos = 1;
            else if (pos == EPos.MercenaryBody) basePos = 3;
            else if (pos == EPos.MercenaryRightHand) basePos = 4;
            else if (pos == EPos.MercenaryLeftHand) basePos = 5;
            else basePos = (int)pos - ((int)EPos.Head - 1);
            if (HasII(pos) && sub == 1) basePos += 7;
            return basePos;
        }

        private static string ItemName(CD2Item item)
        {
            if (item == null) return "";
            if (!item.IsReadable) return UiText.UnrecognisedItem;
            var m = AppState.Meta;
            return m != null ? m.ItemFullName(item) : "";
        }

        private static uint ParseUInt(string s)
        {
            uint v;
            if (uint.TryParse(s, out v)) return v;
            return 0;
        }
    }
}
