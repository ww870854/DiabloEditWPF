using System.Collections.Generic;
using System.Windows;
using System.Windows.Controls;
using D2Save.Core;

namespace DiabloEdit.App.Views
{
    /// <summary>
    /// 小站页（对应原 CDlgWayPoints）。三种难度各自一组 39 个站点，位流按「低字节在前」展开。
    /// </summary>
    public partial class WayPointsPanel : UserControl, ICharacterView
    {
        private const int LevelCount = 3;
        private const int WaypointCount = 39; // 站点数量

        private readonly byte[][] _origin = new byte[LevelCount][]; // 原始 5 字节
        private readonly bool[][] _data = new bool[LevelCount][];   // [level][0..39]，0=全选

        private readonly CheckBox[] _checks = new CheckBox[WaypointCount + 1]; // 下标=数据位
        private int _level;
        private bool _loading;

        public WayPointsPanel()
        {
            InitializeComponent();
            for (var i = 0; i < LevelCount; ++i)
            {
                _origin[i] = new byte[5];
                _data[i] = new bool[WaypointCount + 1];
            }
            BuildChecks();
        }

        private static MetaDatabase Meta => AppState.Meta;

        private void BuildChecks()
        {
            // ACT 内站点数：I=9, II=9, III=9, IV=3, V=9
            var panels = new[] { wp1, wp2, wp3, wp4, wp5 };
            var counts = new[] { 9, 9, 9, 3, 9 };
            var idx = 1;
            for (var a = 0; a < panels.Length; ++a)
            {
                for (var k = 0; k < counts[a]; ++k)
                {
                    var cb = new CheckBox { Margin = new Thickness(0, 1, 16, 1), Tag = idx };
                    cb.Checked += OnItemChanged;
                    cb.Unchecked += OnItemChanged;
                    cb.IsEnabled = false; // LoadText 后再启用
                    _checks[idx] = cb;
                    panels[a].Children.Add(cb);
                    ++idx;
                }
            }
        }

        public void LoadText()
        {
            var m = Meta;
            if (m == null) return;

            _loading = true;
            rbNormal.Content = m.DifficultyName(0);
            rbNightmare.Content = m.DifficultyName(1);
            rbHell.Content = m.DifficultyName(2);
            chkAll.Content = m.OtherUI(8);

            for (var i = 1; i <= WaypointCount; ++i)
            {
                if (_checks[i] == null) continue;
                _checks[i].Content = m.WayPointName((uint)(i - 1));
                _checks[i].IsEnabled = true;
            }
            _loading = false;
        }

        public void UpdateUI()
        {
            var c = AppState.Character;
            if (c == null) return;

            var ids = c.Waypoints?.Wp;
            if (ids == null) return;
            for (var i = 0; i < LevelCount; ++i)
            {
                if (ids[i]?.Waypoints == null) continue;
                System.Array.Copy(ids[i].Waypoints, _origin[i], 5);
                Expand(_origin[i], _data[i]);
            }
            _level = 0;
            // 关键：设置单选框会同步触发 OnLevelChanged，若不屏蔽，它会把此刻仍是空白的
            // 勾选框 SaveUiToData 回写、覆盖刚展开好的 _data[0]，导致普通难度小站全部不显示。
            _loading = true;
            rbNormal.IsChecked = true;
            ApplyToUi();
        }

        /// <summary>把 5 字节按位展开到 40 个布尔（bit 从最低位起）。</summary>
        private static void Expand(byte[] raw, bool[] way)
        {
            way[0] = false;
            var index = 0;
            byte mask = 1;
            for (var j = 1; j <= WaypointCount; ++j)
            {
                way[j] = (raw[index] & mask) != 0;
                if (mask == 0x80) { mask = 1; ++index; }
                else mask <<= 1;
            }
        }

        /// <summary>把 40 个布尔按位压缩回 5 字节。</summary>
        private static void Compress(bool[] way, byte[] raw)
        {
            System.Array.Clear(raw, 0, raw.Length);
            var index = 0;
            byte mask = 1;
            for (var j = 1; j <= WaypointCount; ++j)
            {
                if (way[j]) raw[index] |= mask;
                if (mask == 0x80) { mask = 1; ++index; }
                else mask <<= 1;
            }
        }

        private void ApplyToUi()
        {
            _loading = true;
            for (var i = 1; i <= WaypointCount; ++i)
                if (_checks[i] != null) _checks[i].IsChecked = _data[_level][i];

            var all = true;
            for (var i = 1; i <= WaypointCount; ++i)
                if (!_data[_level][i]) { all = false; break; }
            var none = true;
            for (var i = 1; i <= WaypointCount; ++i)
                if (_data[_level][i]) { none = false; break; }

            chkAll.IsThreeState = true;
            chkAll.IsChecked = all ? true : (none ? false : (bool?)null);
            _loading = false;
        }

        private void SaveUiToData()
        {
            for (var i = 1; i <= WaypointCount; ++i)
                if (_checks[i] != null) _data[_level][i] = _checks[i].IsChecked == true;
        }

        private void OnItemChanged(object sender, RoutedEventArgs e)
        {
            if (_loading) return;
            SaveUiToData();
            _loading = true;
            var all = true;
            for (var i = 1; i <= WaypointCount; ++i)
                if (!_data[_level][i]) { all = false; break; }
            var none = true;
            for (var i = 1; i <= WaypointCount; ++i)
                if (_data[_level][i]) { none = false; break; }
            chkAll.IsChecked = all ? true : (none ? false : (bool?)null);
            _loading = false;
        }

        private void OnAll(object sender, RoutedEventArgs e)
        {
            if (_loading) return;
            // chkAll 是三态框：当前全选(true)时点击要清空；其余(部分 null / 全不选 false)一律全选。
            // 不能用“点击后的 IsChecked”判断——从 true 点击会先进入 null，导致永远清不掉。
            var allNow = true;
            for (var i = 1; i <= WaypointCount; ++i)
                if (!_data[_level][i]) { allNow = false; break; }
            var target = !allNow;
            _data[_level][0] = target;
            for (var i = 1; i <= WaypointCount; ++i) _data[_level][i] = target;
            ApplyToUi();
        }

        private void OnLevelChanged(object sender, RoutedEventArgs e)
        {
            if (_loading) return;
            SaveUiToData();
            if (rbNightmare.IsChecked == true) _level = 1;
            else if (rbHell.IsChecked == true) _level = 2;
            else _level = 0;
            ApplyToUi();
        }

        public bool GatherData()
        {
            SaveUiToData();
            var c = AppState.Character;
            if (c?.Waypoints?.Wp == null) return true;

            for (var i = 0; i < LevelCount; ++i)
            {
                var wd = c.Waypoints.Wp[i].Waypoints;
                System.Array.Clear(wd, 0, wd.Length);
                Compress(_data[i], wd);

                // 同步 QuestInfo 中的传送标记
                var q = c.QuestInfo?.QIData?[i];
                if (q != null)
                {
                    q.WTraval1 = (ushort)(_data[i][10] ? 1 : 0);
                    q.WTraval2 = (ushort)(_data[i][19] ? 1 : 0);
                    q.WTraval3 = (ushort)(_data[i][28] ? 1 : 0);
                    q.WTraval4 = (ushort)(_data[i][31] ? 1 : 0);
                }
            }
            return true;
        }

        public void ResetAll()
        {
            for (var i = 0; i < LevelCount; ++i)
            {
                System.Array.Clear(_origin[i], 0, _origin[i].Length);
                System.Array.Clear(_data[i], 0, _data[i].Length);
            }
            _level = 0;
            rbNormal.IsChecked = true;
            ApplyToUi();
        }
    }
}
