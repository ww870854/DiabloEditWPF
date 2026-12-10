using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.ComponentModel;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using D2Save.Core;

namespace DiabloEdit.App.Dialogs
{
    /// <summary>
    /// 锻造台（对应原 CDlgFoundry）：编辑单件物品的全部可写字段，并维护其属性列表。
    /// 左列为物品基本信息，右侧按“物品本身 / 套装 1~5 / 符文之语”七个页签编辑属性行，
    /// 下方四个参数控件随所选属性行变化。确定时把界面内容写回传入的 CD2Item。
    /// </summary>
    public partial class FoundryDialog : Window
    {
        private const ushort NoCode = 0xFFFF;

        private readonly CD2Item _item;
        private MetaDatabase Meta => AppState.Meta;

        // 七个属性列表（0=物品本身，1~5=套装，6=符文之语）及其“是否可用”开关。
        private readonly List<(ushort Id, uint Value)>[] _props = new List<(ushort, uint)>[7];
        private readonly bool[] _enabled = new bool[7];

        private TextBox[] _edParam;
        private ComboBox[] _cbParam;
        private TextBlock[] _tipParam;

        private bool _ready;          // 初始化期间抑制页签/参数回调
        private bool _noParamChange;  // 抑制参数控件回写
        private bool _suppress;

        private string _extSockets = "0";

        // 可破坏状态下记下的耐久基线；物品“无法破坏”时耐久字段为 0，
        // 取消勾选时用它回填，避免保存又把 0 写回去、导致无法破坏取消不掉。
        private int _durBase = 10;

        public FoundryDialog(CD2Item item)
        {
            _item = item ?? throw new ArgumentNullException(nameof(item));
            for (var i = 0; i < 7; ++i) _props[i] = new List<(ushort, uint)>();
            InitializeComponent();
            _edParam = new[] { txtParam0, txtParam1, txtParam2, txtParam3 };
            _cbParam = new[] { cbParam0, cbParam1, null, null };
            _tipParam = new[] { tipParam0, tipParam1, tipParam2, tipParam3 };
            txtSockets.TextChanged += OnExtSocketsChanged;
            InitUI();
            ReadItem();
            _ready = true;
            UpdatePropList();

            DarkDialogHelper.EnableClip(this, RootBorder);
        }

        private void OnCaptionDrag(object sender, MouseButtonEventArgs e)
            => DarkDialogHelper.OnCaptionDrag(e);

        private void OnClose(object sender, RoutedEventArgs e) => Close();

        private static readonly string[] DefaultTexts =
        {
            "等级", "所有者", "职业", "未鉴定", "无形", "耐久", "不可破坏", "数量", "质量",
            "孔数", "防御", "怪物", "前缀名", "后缀名", "子类型", "前缀", "后缀", "套装名",
            "暗金名", "符文之语", "确定", "取消",
            "属性", "套装1", "套装2", "套装3", "套装4", "套装5", "符文之语",
            "ID", "描述"
        };

        private string F(uint i)
        {
            var s = Meta != null ? Meta.FoundryUI(i) : string.Empty;
            return string.IsNullOrEmpty(s) && i < DefaultTexts.Length ? DefaultTexts[i] : s;
        }

        // ============ 初始化 ============

        private void InitUI()
        {
            var title = UiText.Foundry;
            Title = title;
            txtCaption.Text = title;

            uint idx = 0;
            lblLevel.Text = F(idx++);
            lblOwner.Text = F(idx++);
            lblClass.Text = F(idx++);
            chkUnidentified.Content = F(idx++);
            chkEthereal.Content = F(idx++);
            lblDurability.Text = F(idx++);
            chkIndestructible.Content = F(idx++);
            lblQuantity.Text = F(idx++);
            lblQuality.Text = F(idx++);
            lblSockets.Text = F(idx++);
            lblDefence.Text = F(idx++);
            lblMonster.Text = F(idx++);
            lblFirstName.Text = F(idx++);
            lblSecondName.Text = F(idx++);
            lblSubType.Text = F(idx++);
            lblPrefix.Text = F(idx++);
            lblSuffix.Text = F(idx++);
            lblSetName.Text = F(idx++);
            lblUniqueName.Text = F(idx++);
            chkRuneWord.Content = F(idx++);
            btnOk.Content = F(idx++);
            btnCancel.Content = F(idx++);

            for (var i = 0; i < 7; ++i)
                tabPropList.Items.Add(new TabItem { Header = F(idx++) });
            var gv = (GridView)lstProp.View;
            gv.Columns[1].Header = F(idx++);
            gv.Columns[2].Header = F(idx);

            if (Meta == null) return;
            var meta = _item.ItemData ?? CD2Item.EmptyMeta;

            if (_item.Ear)
            {
                for (uint i = 0; i < MetaDatabase.CLASS_NAME_SIZE; ++i)
                    cbClass.Items.Add(Meta.ClassName(i));
            }
            if (!_item.Simple)
            {
                var e = meta.White ? 3u : Meta.ItemQualityNameSize;
                for (uint i = 0; i < e; ++i)
                    cbQuality.Items.Add(Meta.ItemQualityName(i));
                if (meta.HasMonsterID)
                    for (uint i = 0; i < Meta.MonsterNameSize(); ++i)
                        cbMonster.Items.Add(Meta.MonsterName(i));
                for (var c = '0'; c < '8'; ++c)
                    cbSubType.Items.Add(c.ToString());
                if (!meta.Normal && !meta.White)
                {
                    for (uint i = 0; i < Meta.RareCraftedNameSize; ++i)
                    {
                        var name = Meta.RareCraftedName(i);
                        cbFirstName.Items.Add(name);
                        cbSecondName.Items.Add(name);
                    }
                    for (uint i = 0; i < Meta.MagicPrefixSize; ++i)
                    {
                        var s = Meta.MagicPrefix(i);
                        cbPrefix1.Items.Add(s);
                        cbPrefix2.Items.Add(s);
                        cbPrefix3.Items.Add(s);
                    }
                    for (uint i = 0; i < Meta.MagicSuffixSize; ++i)
                    {
                        var s = Meta.MagicSuffix(i);
                        cbSuffix1.Items.Add(s);
                        cbSuffix2.Items.Add(s);
                        cbSuffix3.Items.Add(s);
                    }
                    for (uint i = 0; i < Meta.SetItemNameFullSize(); ++i)
                        cbSetName.Items.Add(Meta.SetItemName(i));
                    for (uint i = 0; i < Meta.UniqueNameFullSize(); ++i)
                        cbUniqueName.Items.Add(Meta.UniqueName(i));
                }
            }
        }

        // ============ 读物品 -> 界面 ============

        /// <summary>
        /// 对应 MFC：对话框字段控件默认全部禁用，只有这件物品真正携带该字段时
        /// 才在对应 Read 分支里 EnableWindow(TRUE)。避免给无耐久/无防御/无数量/无孔的
        /// 物品（如小护符）开放无法写入的输入项。
        /// </summary>
        private void DisableAllFieldControls()
        {
            txtLevel.IsEnabled = false;
            txtOwner.IsEnabled = false;
            cbClass.IsEnabled = false;
            txtMaxDurability.IsEnabled = false;
            txtDurability.IsEnabled = false;
            chkIndestructible.IsEnabled = false;
            txtQuantity.IsEnabled = false;
            cbQuality.IsEnabled = false;
            txtSockets.IsEnabled = false;
            txtDefence.IsEnabled = false;
            cbMonster.IsEnabled = false;
            cbFirstName.IsEnabled = false;
            cbSecondName.IsEnabled = false;
            cbSubType.IsEnabled = false;
            cbPrefix1.IsEnabled = false;
            cbPrefix2.IsEnabled = false;
            cbPrefix3.IsEnabled = false;
            cbSuffix1.IsEnabled = false;
            cbSuffix2.IsEnabled = false;
            cbSuffix3.IsEnabled = false;
            cbSetName.IsEnabled = false;
            cbUniqueName.IsEnabled = false;
        }

        private void ReadItem()
        {
            DisableAllFieldControls();

            var meta = _item.ItemData ?? CD2Item.EmptyMeta;
            var tn = _item.ItemInfo?.TypeName ?? new byte[4];
            txtItemName.Text = string.Format("{0} ({1}{2}{3})",
                Meta != null ? Meta.ItemName(meta.NameIndex) : "",
                (char)tn[0], (char)tn[1], (char)tn[2]);

            chkUnidentified.IsChecked = !_item.Identified;
            chkEthereal.IsChecked = _item.Ethereal;
            chkRuneWord.IsEnabled = _item.RuneWord;
            _suppress = true;
            chkRuneWord.IsChecked = _item.RuneWord;
            _suppress = false;

            if (_item.Ear)
            {
                ReadItemEar(_item.EarData ?? new CEar());
                return;
            }
            if (_item.ItemInfo != null)
                ReadItemInfo(_item.ItemInfo, _item.RuneWord, meta.Normal);
        }

        private void ReadItemEar(CEar ear)
        {
            txtLevel.IsEnabled = true;
            txtLevel.Text = ear.EarLevel.ToString();
            txtOwner.IsEnabled = true;
            txtOwner.Text = ear.EarName ?? "";
            cbClass.IsEnabled = true;
            if (ear.EarClass < cbClass.Items.Count) cbClass.SelectedIndex = ear.EarClass;
        }

        private void ReadItemGold(CGoldQuantity gold)
        {
            txtQuantity.IsEnabled = true;
            txtQuantity.Text = gold.Quantity.ToString();
        }

        private void ReadItemInfo(CItemInfo info, bool runeWord, bool normal)
        {
            if (info.Gold != null)
            {
                ReadItemGold(info.Gold);
                return;
            }
            if (info.ExtItemInfo != null)
                ReadExtItemInfo(info.ExtItemInfo, normal);
            if (info.TypeSpecificInfo != null)
                ReadTypeSpecificInfo(info.TypeSpecificInfo, runeWord);
        }

        private void ReadExtItemInfo(CExtItemInfo ext, bool normal)
        {
            txtLevel.IsEnabled = true;
            txtLevel.Text = ext.DropLevel.ToString();

            if (normal)
            {
                cbQuality.SelectedIndex = 1;
                ApplyQualityEnable();
            }
            else
            {
                cbQuality.IsEnabled = true;
                cbQuality.SelectedIndex = ext.Quality - 1;
                ApplyQualityEnable();
                switch (ext.Quality)
                {
                    case 1: cbSubType.SelectedIndex = ext.LoQual; break;
                    case 3: cbSubType.SelectedIndex = ext.HiQual; break;
                    case 4:
                        cbPrefix1.SelectedIndex = ext.Prefix;
                        cbSuffix1.SelectedIndex = ext.Suffix;
                        break;
                    case 5: cbSetName.SelectedIndex = ext.SetId; break;
                    case 6: if (ext.RareName != null) ReadItemLongName(ext.RareName); break;
                    case 7: cbUniqueName.SelectedIndex = ext.UniId; break;
                    case 8: if (ext.CraftName != null) ReadItemLongName(ext.CraftName); break;
                }
            }

            txtOwner.IsEnabled = true;
            if (ext.PersonName != null)
                txtOwner.Text = DecodePersonName(ext.PersonName);

            if ((_item.ItemData ?? CD2Item.EmptyMeta).HasMonsterID)
            {
                cbMonster.IsEnabled = true;
                if (ext.MonsterId < cbMonster.Items.Count) cbMonster.SelectedIndex = ext.MonsterId;
            }
        }

        private void ReadItemLongName(CLongName ln)
        {
            if (ln.Name1 < cbFirstName.Items.Count) cbFirstName.SelectedIndex = ln.Name1;
            if (ln.Name2 < cbSecondName.Items.Count) cbSecondName.SelectedIndex = ln.Name2;
            SetCombo(cbPrefix1, ln.Pref1 ? ln.Pref1Value : 0);
            SetCombo(cbPrefix2, ln.Pref2 ? ln.Pref2Value : 0);
            SetCombo(cbPrefix3, ln.Pref3 ? ln.Pref3Value : 0);
            SetCombo(cbSuffix1, ln.Suff1 ? ln.Suff1Value : 0);
            SetCombo(cbSuffix2, ln.Suff2 ? ln.Suff2Value : 0);
            SetCombo(cbSuffix3, ln.Suff3 ? ln.Suff3Value : 0);
        }

        private static void SetCombo(ComboBox cb, int index)
        {
            if (index >= 0 && index < cb.Items.Count) cb.SelectedIndex = index;
        }

        private void ReadTypeSpecificInfo(CTypeSpecificInfo spec, bool runeWord)
        {
            var meta = _item.ItemData ?? CD2Item.EmptyMeta;

            if (meta.HasDef)
            {
                txtDefence.IsEnabled = true;
                txtDefence.Text = (spec.Defence - 10).ToString();   // 防御值 +10 偏置
            }
            if (meta.HasDur)
            {
                // 记下可恢复的耐久基线：无法破坏时字段为 0，取消勾选需要它来回填。
                _durBase = spec.MaxDurability > 0 ? spec.MaxDurability : 10;
                txtMaxDurability.Text = spec.MaxDurability.ToString();
                txtDurability.Text = (spec.MaxDurability > 0 ? spec.CurDur : 0).ToString();
                chkIndestructible.IsEnabled = true;
                chkIndestructible.IsChecked = spec.MaxDurability == 0;
                if (chkIndestructible.IsChecked != true)
                {
                    txtMaxDurability.IsEnabled = true;
                    txtDurability.IsEnabled = true;
                }
            }

            txtSockets.IsEnabled = true;
            var s = spec.Sockets();
            txtSockets.Text = s.Base.ToString();
            _extSockets = s.Ext.ToString();
            txtExtSockets.Text = _extSockets;

            if (meta.IsStacked)
            {
                txtQuantity.IsEnabled = true;
                txtQuantity.Text = spec.Quantity.ToString();
            }

            CopyProps(spec.PropertyList, _props[0]);
            _enabled[0] = true;
            for (var i = 1; i <= 5; ++i)
                if (spec.SetProperty[i - 1] != null)
                    CopyProps(spec.SetProperty[i - 1], _props[i]);
            if (runeWord)
            {
                if (spec.RuneWordPropertyList != null)
                    CopyProps(spec.RuneWordPropertyList, _props[6]);
                _enabled[6] = true;
            }
        }

        private static void CopyProps(CPropertyList src, List<(ushort Id, uint Value)> dst)
        {
            dst.Clear();
            if (src == null) return;
            foreach (var p in src.Properties) dst.Add(p);
        }

        // ============ 质量下拉变化 ============

        private void OnQualityChanged(object sender, SelectionChangedEventArgs e)
        {
            if (_suppress || !_ready) return;
            ApplyQualityEnable();
        }

        // 对应 MFC OnBnClickedCheckIndestructible：勾选“无法破坏”后，当前/最大耐久不可编辑。
        // 差别在于原版取消勾选时输入框里恒为 0，保存又会按 0 写回、取消不掉；
        // 这里在恢复编辑时把 0/空回填为耐久基线，取消勾选即真正恢复为可破坏。
        private void OnIndestructibleChanged(object sender, RoutedEventArgs e)
        {
            if (!_ready || _suppress) return;
            var ch = chkIndestructible.IsChecked == true;
            var en = !ch && chkIndestructible.IsEnabled;
            txtDurability.IsEnabled = en;
            txtMaxDurability.IsEnabled = en;
            if (!en) return;
            var baseVal = _durBase > 0 ? _durBase : 10;
            if (ParseInt(txtMaxDurability.Text) <= 0) txtMaxDurability.Text = baseVal.ToString();
            if (ParseInt(txtDurability.Text) <= 0) txtDurability.Text = baseVal.ToString();
        }

        private void ApplyQualityEnable()
        {
            cbFirstName.IsEnabled = false;
            cbSecondName.IsEnabled = false;
            cbPrefix1.IsEnabled = false;
            cbPrefix2.IsEnabled = false;
            cbPrefix3.IsEnabled = false;
            cbSuffix1.IsEnabled = false;
            cbSuffix2.IsEnabled = false;
            cbSuffix3.IsEnabled = false;
            cbSubType.IsEnabled = false;
            cbSetName.IsEnabled = false;
            cbUniqueName.IsEnabled = false;

            var setEnabled = cbQuality.SelectedIndex == 4;   // 质量 5 = 套装
            if (_enabled[1] != setEnabled)
            {
                for (var i = 0; i < 5; ++i) _enabled[i + 1] = setEnabled;
                var tab = tabPropList.SelectedIndex;
                if (tab > 0 && tab < 6) lstProp.IsEnabled = setEnabled;
                _extSockets = ExtendSockets().ToString();
                txtExtSockets.Text = _extSockets;
            }

            switch (cbQuality.SelectedIndex)
            {
                case 0:
                case 2: cbSubType.IsEnabled = true; break;
                case 3:
                    cbPrefix1.IsEnabled = true;
                    cbSuffix1.IsEnabled = true;
                    break;
                case 4: cbSetName.IsEnabled = true; break;
                case 5:
                case 7:
                    cbFirstName.IsEnabled = true;
                    cbSecondName.IsEnabled = true;
                    cbPrefix1.IsEnabled = true;
                    cbPrefix2.IsEnabled = true;
                    cbPrefix3.IsEnabled = true;
                    cbSuffix1.IsEnabled = true;
                    cbSuffix2.IsEnabled = true;
                    cbSuffix3.IsEnabled = true;
                    break;
                case 6: cbUniqueName.IsEnabled = true; break;
            }
        }

        private void OnRuneWordChanged(object sender, RoutedEventArgs e)
        {
            if (_suppress || !_ready) return;
            var e2 = chkRuneWord.IsChecked == true;
            if (_enabled[6] == e2) return;
            _enabled[6] = e2;
            if (tabPropList.SelectedIndex == 6) lstProp.IsEnabled = e2;
            _extSockets = ExtendSockets().ToString();
            txtExtSockets.Text = _extSockets;
        }

        // ============ 属性列表 ============

        private void OnTabChanged(object sender, SelectionChangedEventArgs e)
        {
            if (!_ready) return;
            UpdatePropList();
        }

        private void UpdatePropList()
        {
            if (!_ready && _props[0].Count == 0 && _enabled[0] == false) { /* 初始化前不刷新 */ }
            _noParamChange = true;
            SetupPropParameters(0, 0, false);
            _noParamChange = false;

            var tab = Math.Max(0, tabPropList.SelectedIndex);
            lstProp.IsEnabled = _enabled[tab];
            var list = _props[tab];

            var rows = new List<PropRow>();
            for (var idx = 0; idx < list.Count; ++idx)
            {
                var code = list[idx].Id;
                if (code == NoCode) continue;
                var value = list[idx].Value;
                rows.Add(new PropRow
                {
                    Id = code,
                    IdText = Pad(code),
                    Desc = Meta.PropertyDescription(VerFor(code), code, value),
                    Index = idx + 1,
                    IsChecked = true
                });
            }
            for (uint c = 0; c < Meta.PropertyNameSize; ++c)
            {
                if (!Meta.IsValidPropCandidate(Ver, (int)c)) continue;
                rows.Add(new PropRow
                {
                    Id = (int)c,
                    IdText = Pad((int)c),
                    Desc = Meta.PropertyCandidateName(Ver, (ushort)c),
                    Index = 0,
                    IsChecked = false
                });
            }

            // 已勾选在前（按 ID 升序），未勾选候选在后（同样按 ID 升序），与原排序回调一致。
            var sorted = new ObservableCollection<PropRow>(
                rows.OrderBy(r => r.IsChecked ? 0 : 1).ThenBy(r => r.Id));
            lstProp.ItemsSource = null;
            lstProp.ItemsSource = sorted;
            foreach (var r in sorted) r.CheckChanged += OnRowCheckChanged;
        }

        private static string Pad(int id) => id.ToString().PadLeft(3);

        private void OnPropSelectionChanged(object sender, SelectionChangedEventArgs e)
        {
            if (!_ready) return;
            var row = lstProp.SelectedItem as PropRow;
            if (row == null) return;
            _noParamChange = true;
            if (row.Index > 0)
            {
                var tab = Math.Max(0, tabPropList.SelectedIndex);
                var idx = row.Index - 1;
                if (idx < _props[tab].Count)
                    SetupPropParameters(_props[tab][idx].Id, (int)_props[tab][idx].Value, true);
            }
            else
            {
                SetupPropParameters((ushort)row.Id, 0, false);
            }
            _noParamChange = false;
        }

        private void OnRowCheckChanged(PropRow row)
        {
            var tab = Math.Max(0, tabPropList.SelectedIndex);
            var list = _props[tab];
            var display = lstProp.ItemsSource as ObservableCollection<PropRow>;
            if (display == null) return;
            var idx = display.IndexOf(row);
            if (idx < 0) return;

            var wasSelected = ReferenceEquals(lstProp.SelectedItem, row);
            int code;
            uint value = 0;

            if (row.IsChecked)
            {
                code = (int)row.Id;
                value = Meta.PropertyMetaData(VerFor((ushort)code), (ushort)code).DefaultValue;
                list.Add(((ushort)code, value));
                row.Index = list.Count;
                row.Desc = Meta.PropertyDescription(VerFor((ushort)code), (ushort)code, value);
                // 同码候选行补一份在原行之后，便于重复添加同一条属性。
                display.Insert(idx + 1, Watch(new PropRow
                {
                    Id = code,
                    IdText = Pad(code),
                    Desc = Meta.PropertyCandidateName(Ver, (ushort)code),
                    Index = 0,
                    IsChecked = false
                }));
                lstProp.SelectedItem = row;
            }
            else
            {
                var i = row.Index - 1;
                if (i < 0 || i >= list.Count) return;
                code = list[i].Id;
                list[i] = (NoCode, list[i].Value);
                display.Remove(row);
            }

            if (_enabled[tab]) lstProp.IsEnabled = true;
            if (code == 194)
            {
                _extSockets = ExtendSockets().ToString();
                txtExtSockets.Text = _extSockets;
            }
            if (wasSelected)
            {
                _noParamChange = true;
                SetupPropParameters(row.IsChecked ? code : 0, (int)value, row.IsChecked);
                _noParamChange = false;
            }
        }

        private PropRow Watch(PropRow r)
        {
            r.CheckChanged += OnRowCheckChanged;
            return r;
        }

        // ============ 参数控件 ============

        private void OnParamChanged(object sender, TextChangedEventArgs e) => HandleParamChange();

        private void OnParamSelectionChanged(object sender, SelectionChangedEventArgs e) => HandleParamChange();

        private void HandleParamChange()
        {
            if (!_ready || _noParamChange) return;
            var row = lstProp.SelectedItem as PropRow;
            if (row == null || row.Index <= 0) return;
            var tab = Math.Max(0, tabPropList.SelectedIndex);
            var list = _props[tab];
            var idx = row.Index - 1;
            if (idx < 0 || idx >= list.Count) return;

            var code = list[idx].Id;
            var pm = Meta.PropertyMetaData(VerFor(code), code);
            var v = GatherParameters(pm);
            if (!v.Ok) return;
            list[idx] = (code, v.Value);
            row.Desc = Meta.PropertyDescription(VerFor(code), code, v.Value);

            if (code == 194)
            {
                _extSockets = ExtendSockets().ToString();
                txtExtSockets.Text = _extSockets;
            }
        }

        private (bool Ok, uint Value) GatherParameters(CPropertyMetaDataItem pm)
        {
            var ret = new List<int>();
            for (var i = 0; i < _edParam.Length; ++i)
            {
                if (_edParam[i].Visibility == Visibility.Visible)
                {
                    ret.Add(ParseInt(_edParam[i].Text));
                }
                else
                {
                    var cb = _cbParam[i];
                    var sel = cb == null ? -1 : cb.SelectedIndex;
                    if (cb == null || sel < 0 || sel >= cb.Items.Count) return (false, 0);
                    ret.Add(((ParamItem)cb.Items[sel]).Value);
                }
            }
            return pm.GetValue(ret);
        }

        private void SetupPropParameters(int id, int value, bool isChecked)
        {
            var p = Meta.PropertyParameters(VerFor((ushort)id), (ushort)id, (uint)value);
            switch (id)
            {
                case 97:
                case 107:
                    if (p.Count > 0) SetupParamSkill(0, isChecked, p[0].Value, true);
                    SetupParamValueFrom(1, isChecked, p);
                    break;
                case 151:
                    if (p.Count > 0) SetupParamAuraSkill(0, isChecked, p[0].Value);
                    SetupParamValueFrom(1, isChecked, p);
                    break;
                case 155:
                    if (p.Count > 0) SetupParamMonster(0, isChecked, p[0].Value);
                    SetupParamValueFrom(1, isChecked, p);
                    break;
                case 83: case 84: case 85: case 86: case 87: case 179: case 180:
                    SetupParamValueFrom(0, isChecked, p);
                    break;
                case 188: case 189: case 190: case 191: case 192: case 193:
                    if (p.Count > 0) SetupParamSkillTab(0, isChecked, p[0].Value);
                    SetupParamValueFrom(1, isChecked, p);
                    break;
                case 195: case 196: case 197: case 198: case 199: case 201: case 204:
                    if (p.Count >= 3)
                    {
                        SetupParamValue(0, isChecked, p[0]);
                        SetupParamSkill(1, isChecked, p[1].Value, false);
                        SetupParamValueFrom(2, isChecked, p);
                    }
                    else
                    {
                        SetupParamValueFrom(0, isChecked, p);
                    }
                    break;
                case 268: case 269: case 270: case 271: case 272: case 273: case 274:
                case 275: case 276: case 277: case 278: case 279: case 280: case 281:
                case 282: case 283: case 284: case 285: case 286: case 287: case 288:
                case 289: case 290: case 291: case 292: case 293: case 294: case 295:
                case 296: case 297: case 298: case 299: case 300: case 301: case 302:
                case 303:
                    if (p.Count > 0) SetupParamTime(0, isChecked, p[0].Value);
                    SetupParamValueFrom(1, isChecked, p);
                    break;
                default:
                    SetupParamValueFrom(0, isChecked, p);
                    break;
            }
        }

        private void SetupParamValueFrom(int idx, bool enabled, List<PropParam> param)
        {
            for (; idx < _edParam.Length; ++idx)
                if (idx < param.Count) SetupParamValue(idx, enabled, param[idx]);
                else SetupParamValue(idx, false, default(PropParam));
        }

        private void SetupParamValue(int idx, bool enabled, PropParam param)
        {
            var ed = _edParam[idx];
            ed.Visibility = Visibility.Visible;
            ed.IsEnabled = enabled;
            var cb = _cbParam[idx];
            if (cb != null) cb.Visibility = Visibility.Collapsed;
            if (enabled)
            {
                ed.Text = param.Value.ToString();
                _tipParam[idx].Text = string.Format("{0} - {1}", param.Min, param.Max);
            }
            else
            {
                ed.Text = "";
                _tipParam[idx].Text = "";
            }
        }

        private void SetupParamListGeneric(int idx, bool enabled, Func<ComboBox, int> setup)
        {
            var ed = _edParam[idx];
            var cb = _cbParam[idx];
            cb.Visibility = Visibility.Visible;
            cb.IsEnabled = enabled;
            ed.Visibility = Visibility.Collapsed;
            _tipParam[idx].Text = "";
            cb.Items.Clear();
            cb.SelectedIndex = -1;
            if (!enabled) return;
            var sel = setup(cb);
            if (sel >= 0 && sel < cb.Items.Count) cb.SelectedIndex = sel;
        }

        private void SetupParamSkill(int idx, bool enabled, int value, bool classOnly)
        {
            SetupParamListGeneric(idx, enabled, cb =>
            {
                var r1 = AddRangeClass(cb, 6, 156, value);
                var r2 = AddRangeClass(cb, 221, 281, value);
                var r = Math.Max(r1, r2);
                if (!classOnly)
                {
                    cb.Items.Add(new ParamItem { Text = "---Other---", Value = 0 });
                    var r3 = AddRangeOther(cb, 0, 6, value);
                    var r4 = AddRangeOther(cb, 156, 221, value);
                    var r5 = AddRangeOther(cb, 281, 1023, value);
                    r = Math.Max(r, Math.Max(r3, Math.Max(r4, r5)));
                    if (r < 0)
                    {
                        r = cb.Items.Count;
                        cb.Items.Add(new ParamItem
                        {
                            Text = string.Format("({0}){1}", value, Meta.ClassSkillName((uint)value).Name),
                            Value = value
                        });
                    }
                }
                return r;
            });
        }

        private int AddRangeClass(ComboBox cb, int from, int to, int value)
        {
            var r = -1;
            for (var i = from; i < to; ++i)
            {
                var p = Meta.ClassSkillName((uint)i);
                if (p.ClassId < 0) continue;
                if ((i - from) % MetaDatabase.CLASS_SKILL_NAME_SIZE == 0)
                    cb.Items.Add(new ParamItem
                    {
                        Text = string.Format("---{0}---", Meta.ClassName((uint)p.ClassId)),
                        Value = i
                    });
                cb.Items.Add(new ParamItem { Text = p.Name, Value = i });
                if (value == i) r = cb.Items.Count - 1;
            }
            return r;
        }

        private int AddRangeOther(ComboBox cb, int from, int to, int value)
        {
            var r = -1;
            for (var i = from; i < to; ++i)
            {
                var name = Meta.NormalSkillName((uint)i);
                if (string.IsNullOrEmpty(name)) continue;
                cb.Items.Add(new ParamItem { Text = name, Value = i });
                if (value == i) r = cb.Items.Count - 1;
            }
            return r;
        }

        private void SetupParamAuraSkill(int idx, bool enabled, int value)
        {
            SetupParamListGeneric(idx, enabled, cb =>
            {
                var r = -1;
                for (var i = 96; i < 126; ++i)
                {
                    var k = MetaDatabase.ClassSkillIndex[3, i - 96];
                    if (k < 10) continue;   // 只要圣骑士的攻击/防御灵气（技能树 1、2）
                    var p = Meta.ClassSkillName((uint)i);
                    cb.Items.Add(new ParamItem { Text = p.Name, Value = i });
                    if (value == i) r = cb.Items.Count - 1;
                }
                return r;
            });
        }

        private void SetupParamMonster(int idx, bool enabled, int value)
        {
            SetupParamListGeneric(idx, enabled, cb =>
            {
                for (uint i = 0; i < Meta.MonsterNameSize(); ++i)
                    cb.Items.Add(new ParamItem { Text = Meta.MonsterName(i), Value = (int)i });
                return value >= 0 && value < cb.Items.Count ? value : -1;
            });
        }

        private void SetupParamTime(int idx, bool enabled, int value)
        {
            SetupParamListGeneric(idx, enabled, cb =>
            {
                for (uint i = 0; i < Meta.TimeNameSize; ++i)
                    cb.Items.Add(new ParamItem { Text = Meta.TimeName(i), Value = (int)i });
                return value >= 0 && value < cb.Items.Count ? value : -1;
            });
        }

        private void SetupParamSkillTab(int idx, bool enabled, int value)
        {
            SetupParamListGeneric(idx, enabled, cb =>
            {
                var r = -1;
                for (uint klass = 0; klass < MetaDatabase.CLASS_NAME_SIZE; ++klass)
                {
                    cb.Items.Add(new ParamItem
                    {
                        Text = string.Format("--- {0} ---", Meta.ClassName(klass)),
                        Value = (int)(klass * MetaDatabase.CLASS_SKILL_TAB_SIZE)
                    });
                    for (uint t = 0; t < MetaDatabase.CLASS_SKILL_TAB_SIZE; ++t)
                    {
                        var globalTab = (int)(klass * MetaDatabase.CLASS_SKILL_TAB_SIZE + t);
                        cb.Items.Add(new ParamItem
                        {
                            Text = "  " + Meta.ClassSkillTabName(t, klass),
                            Value = globalTab
                        });
                        if (globalTab == value) r = cb.Items.Count - 1;
                    }
                }
                return r < 0 ? 0 : r;
            });
        }

        private int ExtendSockets()
        {
            var r = 0;
            for (var i = 0; i < _props.Length; ++i)
            {
                if (!_enabled[i]) continue;
                foreach (var p in _props[i])
                    if (p.Id == 194) r += (int)p.Value;
            }
            return r;
        }

        // ============ 收集并写回 ============

        private void OnOk(object sender, RoutedEventArgs e)
        {
            if (!GatherData()) return;
            DialogResult = true;
        }

        // 属性候选、参数装配、描述一律用“有效版本”：
        //  1) 物品自带 dwVersion 优先（从存档读出的物品就是真实版本）；
        //  2) 新建/粘贴/导入得到的物品 dwVersion=0：一律按 1.09(0x5C) 处理。
        //     编辑器属性表在 1.09 档最完整——92~106 速度档、107~109 单项技能等
        //     都有位宽与正式名称；而 0 或 1.10(0x60) 表里这些 ID 位宽为 0，会把
        //     #95/#100/#101/#103/#104/#106 显示成“未知属性”。
        //     原版 MFC 对新建物品用 dwVersion=0，走的也是“<=0x5C”这条分支
        //     （候选过滤、候选名、107~109 专用名完全一致），这里用 0x5C 只是补上位宽。
        private uint Ver
        {
            get
            {
                if (_item.DwVersion != 0) return _item.DwVersion;
                return 0x5Cu;
            }
        }

        // 单条属性取“能解析它的版本”：当前版本位宽为 0（多为 1.10 表缺行）时退到
        // 1.09(0x5C) 表；仍为 0 就保持原样（真正越界、无定义的垃圾 ID）。
        private uint VerFor(ushort code)
        {
            if (Meta == null) return Ver;
            if (Meta.PropertyMetaData(Ver, code).Bits != 0) return Ver;
            if (Ver != 0x5Cu && Meta.PropertyMetaData(0x5Cu, code).Bits != 0) return 0x5Cu;
            return Ver;
        }

        // 写盘/.d2i 导出需要的真实版本：物品自带优先，否则取当前人物版本，再退到 1.10(0x60)。
        private uint EffectiveSaveVersion
        {
            get
            {
                if (_item.DwVersion != 0) return _item.DwVersion;
                var ch = AppState.Character?.DwVersion ?? 0;
                return ch != 0 ? ch : 0x60u;
            }
        }

        private bool Check(bool ok, int msgIndex)
        {
            if (ok) return true;
            DarkMessageBox.Show(
                Meta != null ? Meta.MsgBoxInfo((uint)msgIndex) : "数据不合法",
                Ui.Error, MessageBoxButton.OK, MessageBoxImage.Error);
            return false;
        }

        private static bool CheckCharName(string name) => name.Length > 1 && name.Length < 16;

        private static bool CheckPersonalizedName(string name)
        {
            if (name.Length < 1 || name.Length > 15) return false;
            foreach (var ch in name)
                if (ch < 32 || ch > 126) return false;
            return true;
        }

        private static int ParseInt(string s) => int.TryParse(s, out var v) ? v : 0;

        private bool GatherData()
        {
            var meta = _item.ItemData ?? CD2Item.EmptyMeta;
            var isGold = !_item.Ear && _item.ItemInfo != null && _item.ItemInfo.IsGold();

            // ---- 阶段一：读取并校验（不改动物品）----
            var level = ParseInt(txtLevel.Text);
            var owner = txtOwner.Text ?? "";
            var quality = cbQuality.SelectedIndex + 1;
            var subType = cbSubType.SelectedIndex;
            var setName = cbSetName.SelectedIndex;
            var uniqueName = cbUniqueName.SelectedIndex;
            var monster = cbMonster.SelectedIndex;

            if (_item.Ear)
            {
                if (!Check(level > 0 && level <= 99, 22)) return false;
                if (!Check(CheckCharName(owner), 0)) return false;
                if (!Check(cbClass.SelectedIndex >= 0 && cbClass.SelectedIndex < 7, 23)) return false;
            }
            else if (!_item.Simple && !isGold)
            {
                if (!Check(level > 0 && level <= 99, 24)) return false;
                if (!Check(quality > 0 && quality < 9, 25)) return false;
                switch (quality)
                {
                    case 1:
                    case 3:
                        if (!Check(subType >= 0 && subType < 8, 26)) return false;
                        break;
                    case 4:
                        if (!Check(cbPrefix1.SelectedIndex >= 0 && cbPrefix1.SelectedIndex < Meta.MagicPrefixSize, 44))
                            return false;
                        if (!Check(cbSuffix1.SelectedIndex >= 0 && cbSuffix1.SelectedIndex < Meta.MagicSuffixSize, 45))
                            return false;
                        break;
                    case 5:
                        if (!Check(setName >= 0 && setName < Meta.SetItemNameFullSize(), 42)) return false;
                        break;
                    case 6:
                    case 8:
                        if (!CheckLongName()) return false;
                        break;
                    case 7:
                        if (!Check(uniqueName >= 0 && uniqueName < Meta.UniqueNameFullSize(), 43)) return false;
                        break;
                }
                if (owner.Length > 0 && !Check(CheckPersonalizedName(owner), 27)) return false;
                if (meta.HasMonsterID && !Check(monster >= 0 && monster < Meta.MonsterNameSize(), 33)) return false;
            }

            var hasDur = !_item.Simple && !isGold && meta.HasDur;
            if (!_item.Simple && !isGold)
            {
                if (meta.HasDef && !Check(ParseInt(txtDefence.Text) >= 0 && ParseInt(txtDefence.Text) < 2038, 28))
                    return false;
                if (meta.HasDur)
                {
                    var maxDur = ParseInt(txtMaxDurability.Text);
                    if (!Check(maxDur >= 0 && maxDur < 256, 29)) return false;
                    if (maxDur > 0 && !Check(ParseInt(txtDurability.Text) < 256, 29)) return false;
                }
                var s2 = ExtendSockets();
                var s1 = Math.Max(ParseInt(txtSockets.Text), s2 > 0 ? 1 : 0);
                if (!Check(s1 >= 0 && s2 >= 0 && s1 + s2 <= CTypeSpecificInfo.MaxSockets, 31)) return false;
                if (!Check(_item.GemCount() <= s1 + s2, 48)) return false;
                if (meta.IsStacked && !Check(ParseInt(txtQuantity.Text) >= 0 && ParseInt(txtQuantity.Text) < 512, 32))
                    return false;
            }
            if (isGold && !Check(ParseInt(txtQuantity.Text) >= 0 && ParseInt(txtQuantity.Text) < 4096, 32))
                return false;
            _ = hasDur;

            // ---- 阶段二：写回 ----
            // 1.09 档暗金：先按 uniqueitems.txt 的 code 切底材，否则会按旧底材位结构写出。
            if (!_item.Ear && EffectiveSaveVersion < 0x5F && quality == 7 && Meta != null)
            {
                var uniId = (uint)Math.Max(0, uniqueName);
                if (Meta.UniqueBaseCode109(uniId, out var baseCode))
                    _item.SwitchBaseType(baseCode);
            }

            // 固化有效版本：新建物品原本 DwVersion=0，写盘与 .d2i 导出都需要真实版本号。
            if (_item.DwVersion == 0) _item.DwVersion = EffectiveSaveVersion;

            _item.Identified = chkUnidentified.IsChecked != true;
            _item.Ethereal = chkEthereal.IsChecked == true;
            _item.RuneWord = chkRuneWord.IsChecked == true;

            if (_item.Ear)
            {
                _item.EarData ??= new CEar();
                WriteItemEar(_item.EarData);
                _item.ItemInfo = null;
            }
            else
            {
                _item.ItemInfo ??= new CItemInfo(meta);
                WriteItemInfo(_item.ItemInfo, _item.Simple, meta);
                _item.EarData = null;
            }
            return true;
        }

        private bool CheckLongName()
        {
            if (!Check(cbFirstName.SelectedIndex >= 0 && cbFirstName.SelectedIndex < Meta.RareCraftedNameSize, 34))
                return false;
            if (!Check(cbSecondName.SelectedIndex >= 0 && cbSecondName.SelectedIndex < Meta.RareCraftedNameSize, 35))
                return false;
            return CheckPreSuffix(cbPrefix1, Meta.MagicPrefixSize, 36)
                && CheckPreSuffix(cbPrefix2, Meta.MagicPrefixSize, 37)
                && CheckPreSuffix(cbPrefix3, Meta.MagicPrefixSize, 38)
                && CheckPreSuffix(cbSuffix1, Meta.MagicSuffixSize, 39)
                && CheckPreSuffix(cbSuffix2, Meta.MagicSuffixSize, 40)
                && CheckPreSuffix(cbSuffix3, Meta.MagicSuffixSize, 41);
        }

        private bool CheckPreSuffix(ComboBox cb, uint max, int msg)
        {
            if (cb.SelectedIndex <= 0) return true;
            return Check((uint)cb.SelectedIndex < max, msg);
        }

        private void WriteItemEar(CEar ear)
        {
            ear.EarLevel = (byte)ParseInt(txtLevel.Text);
            ear.EarName = txtOwner.Text ?? "";
            ear.EarClass = (byte)Math.Max(0, cbClass.SelectedIndex);
        }

        private void WriteItemInfo(CItemInfo info, bool simple, CItemMetaData meta)
        {
            if (info.IsGold())
            {
                info.Gold ??= new CGoldQuantity();
                info.Gold.Quantity = (ushort)ParseInt(txtQuantity.Text);
            }
            else
            {
                info.Gold = null;
            }

            if (simple)
            {
                info.ExtItemInfo = null;
                info.TypeSpecificInfo = null;
            }
            else
            {
                info.ExtItemInfo ??= new CExtItemInfo(meta);
                WriteExtItemInfo(info.ExtItemInfo, meta);
                info.TypeSpecificInfo ??= new CTypeSpecificInfo(meta);
                WriteTypeSpecificInfo(info.TypeSpecificInfo, meta, info.ExtItemInfo.IsSet);
            }
        }

        private void WriteExtItemInfo(CExtItemInfo ext, CItemMetaData meta)
        {
            ext.DropLevel = (byte)ParseInt(txtLevel.Text);
            ext.Quality = (byte)(cbQuality.SelectedIndex + 1);

            ext.LoQual = 0;
            ext.HiQual = 0;
            ext.Prefix = 0;
            ext.Suffix = 0;
            ext.SetId = 0;
            ext.RareName = null;
            ext.UniId = 0;
            ext.CraftName = null;

            switch (ext.Quality)
            {
                case 1: ext.LoQual = (byte)Math.Max(0, cbSubType.SelectedIndex); break;
                case 3: ext.HiQual = (byte)Math.Max(0, cbSubType.SelectedIndex); break;
                case 4:
                    ext.Prefix = (ushort)Math.Max(0, cbPrefix1.SelectedIndex);
                    ext.Suffix = (ushort)Math.Max(0, cbSuffix1.SelectedIndex);
                    break;
                case 5: ext.SetId = (ushort)Math.Max(0, cbSetName.SelectedIndex); break;
                case 6: ext.RareName = BuildLongName(); break;
                case 7: ext.UniId = (ushort)Math.Max(0, cbUniqueName.SelectedIndex); break;
                case 8: ext.CraftName = BuildLongName(); break;
            }

            var name = txtOwner.Text ?? "";
            _item.Personalized = name.Length > 0;
            if (_item.Personalized)
            {
                var bytes = new byte[16];
                for (var i = 0; i < name.Length && i < bytes.Length; ++i)
                    bytes[i] = (byte)name[i];
                ext.PersonName = bytes;
            }
            else
            {
                ext.PersonName = null;
            }

            if (meta.HasMonsterID)
                ext.MonsterId = (ushort)Math.Max(0, cbMonster.SelectedIndex);
            else
                ext.MonsterId = 0;
        }

        private CLongName BuildLongName()
        {
            var ln = new CLongName
            {
                Name1 = (byte)Math.Max(0, cbFirstName.SelectedIndex),
                Name2 = (byte)Math.Max(0, cbSecondName.SelectedIndex)
            };
            ln.Pref1 = cbPrefix1.SelectedIndex > 0;
            if (ln.Pref1) ln.Pref1Value = (ushort)cbPrefix1.SelectedIndex;
            ln.Pref2 = cbPrefix2.SelectedIndex > 0;
            if (ln.Pref2) ln.Pref2Value = (ushort)cbPrefix2.SelectedIndex;
            ln.Pref3 = cbPrefix3.SelectedIndex > 0;
            if (ln.Pref3) ln.Pref3Value = (ushort)cbPrefix3.SelectedIndex;
            ln.Suff1 = cbSuffix1.SelectedIndex > 0;
            if (ln.Suff1) ln.Suff1Value = (ushort)cbSuffix1.SelectedIndex;
            ln.Suff2 = cbSuffix2.SelectedIndex > 0;
            if (ln.Suff2) ln.Suff2Value = (ushort)cbSuffix2.SelectedIndex;
            ln.Suff3 = cbSuffix3.SelectedIndex > 0;
            if (ln.Suff3) ln.Suff3Value = (ushort)cbSuffix3.SelectedIndex;
            return ln;
        }

        private void WriteTypeSpecificInfo(CTypeSpecificInfo spec, CItemMetaData meta, bool isSet)
        {
            if (meta.HasDef) spec.Defence = (ushort)(ParseInt(txtDefence.Text) + 10); // 防御 +10 偏置
            else spec.Defence = 0;

            if (meta.HasDur)
            {
                // 对齐 MFC：进入铸造台保存即表示该物品携带耐久字段（MayExist.ensure）；
                // “无法破坏”= 最大耐久 0。取消勾选而输入框仍为 0/空时，取耐久基线，
                // 否则会再次写 0，用户表现为“取消不掉无法破坏”。
                spec.HasDurability = true;
                if (chkIndestructible.IsChecked == true)
                {
                    spec.MaxDurability = 0;
                }
                else
                {
                    var v = ParseInt(txtMaxDurability.Text);
                    if (v <= 0) v = _durBase > 0 ? _durBase : 10;
                    spec.MaxDurability = (ushort)Math.Min(v, 255);
                }
            }
            else
            {
                spec.HasDurability = false;
                spec.MaxDurability = 0;
            }

            if (spec.HasDurability && spec.MaxDurability > 0)
            {
                var c = ParseInt(txtDurability.Text);
                if (c <= 0) c = spec.MaxDurability;
                spec.CurDur = (ushort)Math.Min(c, 255);
            }
            else
            {
                spec.CurDur = 0;
            }

            var s2 = ExtendSockets();
            var s1 = Math.Max(ParseInt(txtSockets.Text), s2 > 0 ? 1 : 0);
            _item.Socketed = s1 + s2 > 0;
            spec.Socket = (byte)(_item.Socketed ? s1 : 0);

            spec.Quantity = (ushort)(meta.IsStacked ? ParseInt(txtQuantity.Text) : 0);

            FillProps(spec.PropertyList, _props[0]);

            if (isSet)
            {
                if (spec.HasSetPropList.Length != 5) spec.HasSetPropList = new bool[5];
                for (var i = 0; i < 5; ++i)
                {
                    spec.SetProperty[i] = null;
                    if (_enabled[i])
                    {
                        var props = Filter(_props[i + 1]);
                        if (props.Count > 0)
                        {
                            spec.SetProperty[i] = new CPropertyList();
                            FillProps(spec.SetProperty[i], props);
                        }
                    }
                    spec.HasSetPropList[i] = spec.SetProperty[i] != null;
                }
            }

            if (_item.RuneWord)
            {
                spec.RuneWordPropertyList = new CPropertyList();
                FillProps(spec.RuneWordPropertyList, _props[6]);
            }
            else
            {
                spec.RuneWordPropertyList = null;
            }
        }

        private void FillProps(CPropertyList target, List<(ushort Id, uint Value)> src)
        {
            target.Properties.Clear();
            target.DwVersion = Ver;
            foreach (var p in Filter(src)) target.Properties.Add(p);
        }

        private static List<(ushort Id, uint Value)> Filter(List<(ushort Id, uint Value)> src)
        {
            var ret = new List<(ushort, uint)>();
            foreach (var p in src)
                if (p.Id != NoCode) ret.Add(p);
            return ret;
        }

        private static string DecodePersonName(byte[] bytes)
        {
            var sb = new System.Text.StringBuilder();
            for (var i = 0; i < bytes.Length; ++i)
            {
                if (bytes[i] == 0) break;
                sb.Append((char)bytes[i]);
            }
            return sb.ToString();
        }

        private void OnExtSocketsChanged(object sender, TextChangedEventArgs e)
        {
            if (_noParamChange) return;
            if (ParseInt(txtSockets.Text) < 1 && ParseInt(_extSockets) > 0) txtSockets.Text = "1";
        }
    }

    /// <summary>属性行：既表示已选中的属性（Index&gt;0），也表示未选中的候选（Index==0）。</summary>
    public sealed class PropRow : INotifyPropertyChanged
    {
        public int Id { get; set; }
        public string IdText { get; set; }
        public int Index { get; set; }
        private string _desc;
        private bool _checked;

        public string Desc
        {
            get => _desc;
            set { _desc = value; Raise(nameof(Desc)); }
        }

        public bool IsChecked
        {
            get => _checked;
            set
            {
                if (_checked == value) return;
                _checked = value;
                Raise(nameof(IsChecked));
                CheckChanged?.Invoke(this);
            }
        }

        public event Action<PropRow> CheckChanged;
        public event PropertyChangedEventHandler PropertyChanged;

        private void Raise(string name) => PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(name));
    }

    /// <summary>参数下拉项：文本 + 实际写入存档的数值。</summary>
    public sealed class ParamItem
    {
        public string Text { get; set; }
        public int Value { get; set; }

        // 兜底：任何未设 DisplayMemberPath 的下拉框都不会漏出内部类名。
        public override string ToString() => Text ?? string.Empty;
    }
}
