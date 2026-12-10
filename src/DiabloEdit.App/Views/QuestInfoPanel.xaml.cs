using System.Windows;
using System.Windows.Controls;
using D2Save.Core;

namespace DiabloEdit.App.Views
{
    /// <summary>
    /// 任务页（对应原 CDlgQuestInfo）。29 个数据位：0..26=六幕任务，27=杀死母牛之王，28=重置技能点。
    /// </summary>
    public partial class QuestInfoPanel : UserControl, ICharacterView
    {
        private const int LevelCount = 3;
        private const int SlotCount = 29;

        /// <summary>各任务完成时写入的完整标志位表（原 QUEST_COMPLETE[27]）。</summary>
        private static readonly ushort[] QuestComplete =
        {
            0x1001,0x101d,0x900d,0x101d,0x1055,0x101d, // Act I
            0x101d,0x1c39,0x100d,0x1181,0x1005,0x1e25, // Act II
            0x1001,0x10fd,0x11d9,0x1001,0x100d,0x1871, // Act III
            0x1001,0x1301,0x1001,                        // Act IV
            0x9021,0x1001,0x178d,0x901d,0x132d,0x169d, // Act V
        };

        private readonly bool[][] _data = new bool[LevelCount][];
        private readonly CheckBox[] _checks = new CheckBox[SlotCount];
        private CheckBox _reset;
        private int _level;
        private bool _loading;

        public QuestInfoPanel()
        {
            InitializeComponent();
            for (var i = 0; i < LevelCount; ++i) _data[i] = new bool[SlotCount];
            BuildChecks();
        }

        private static MetaDatabase Meta => AppState.Meta;

        private void AddOne(WrapPanel panel, int slot, bool enabledDefault = true)
        {
            var cb = new CheckBox
            {
                Margin = new Thickness(0, 1, 16, 1),
                IsEnabled = enabledDefault,
            };
            cb.Checked += OnItemChanged;
            cb.Unchecked += OnItemChanged;
            _checks[slot] = cb;
            panel.Children.Add(cb);
        }

        private void BuildChecks()
        {
            // ACT I：0..5，外加「重置技能和属性点」(slot 28)
            for (var i = 0; i < 6; ++i) AddOne(q1, i);
            _reset = new CheckBox { Margin = new Thickness(0, 1, 16, 1) };
            _reset.Checked += OnItemChanged;
            _reset.Unchecked += OnItemChanged;
            _checks[28] = _reset;
            q1.Children.Add(_reset);

            // ACT II..V
            for (var i = 6; i <= 11; ++i) AddOne(q2, i);
            for (var i = 12; i <= 17; ++i) AddOne(q3, i);
            for (var i = 18; i <= 20; ++i) AddOne(q4, i);
            for (var i = 21; i <= 27; ++i) AddOne(q5, i); // 27=杀死母牛之王
        }

        public void LoadText()
        {
            var m = Meta;
            if (m == null) return;

            rbNormal.Content = m.DifficultyName(0);
            rbNightmare.Content = m.DifficultyName(1);
            rbHell.Content = m.DifficultyName(2);

            for (var i = 0; i < SlotCount; ++i)
            {
                if (_checks[i] == null) continue;
                _checks[i].Content = m.QuestName((uint)i);
            }
            ApplyToUi();
        }

        public void UpdateUI()
        {
            var c = AppState.Character;
            var q = c?.QuestInfo?.QIData;
            if (q == null) return;

            for (var i = 0; i < LevelCount; ++i)
            {
                var d = q[i];
                if (d == null) continue;
                for (var j = 0; j < 6; ++j)
                {
                    _data[i][j] = (d.WActI[j] & 1) != 0;
                    _data[i][6 + j] = (d.WActII[j] & 1) != 0;
                    _data[i][12 + j] = (d.WActIII[j] & 1) != 0;
                    _data[i][21 + j] = (d.WActV[j] & 1) != 0;
                    if (j < 3) _data[i][18 + j] = (d.WActIV[j] & 1) != 0;
                }
                _data[i][27] = (d.WActI[3] & 0x400) != 0;
                _data[i][28] = d.BResetStats == 1;
            }
            _level = 0;
            // 同小站：屏蔽单选框赋值时提前触发的 OnLevelChanged 回写，避免覆盖已读入的普通难度任务状态。
            _loading = true;
            rbNormal.IsChecked = true;
            ApplyToUi();
        }

        private void ApplyToUi()
        {
            if (_checks[0] == null) return;
            _loading = true;
            for (var i = 0; i < SlotCount; ++i)
                if (_checks[i] != null) _checks[i].IsChecked = _data[_level][i];
            SyncResetEnabled();
            _loading = false;
        }

        private void SyncResetEnabled()
        {
            if (_reset != null) _reset.IsEnabled = _data[_level][0];
        }

        private void OnItemChanged(object sender, RoutedEventArgs e)
        {
            if (_loading) return;
            for (var i = 0; i < SlotCount; ++i)
                if (_checks[i] != null) _data[_level][i] = _checks[i].IsChecked == true;
            SyncResetEnabled();
        }

        private void OnLevelChanged(object sender, RoutedEventArgs e)
        {
            if (_loading) return;
            for (var i = 0; i < SlotCount; ++i)
                if (_checks[i] != null) _data[_level][i] = _checks[i].IsChecked == true;
            if (rbNightmare.IsChecked == true) _level = 1;
            else if (rbHell.IsChecked == true) _level = 2;
            else _level = 0;
            ApplyToUi();
        }

        public bool GatherData()
        {
            for (var i = 0; i < SlotCount; ++i)
                if (_checks[i] != null) _data[_level][i] = _checks[i].IsChecked == true;

            var c = AppState.Character;
            var q = c?.QuestInfo?.QIData;
            if (q == null) return true;

            for (var i = 0; i < LevelCount; ++i)
            {
                var d = q[i];
                if (d == null) continue;
                for (var j = 0; j < 6; ++j)
                {
                    if ((d.WActI[j] & 1) != (_data[i][j] ? 1 : 0))
                        d.WActI[j] = (ushort)(_data[i][j] ? QuestComplete[j] : 0);
                    if ((d.WActII[j] & 1) != (_data[i][6 + j] ? 1 : 0))
                        d.WActII[j] = (ushort)(_data[i][6 + j] ? QuestComplete[6 + j] : 0);
                    if ((d.WActIII[j] & 1) != (_data[i][12 + j] ? 1 : 0))
                        d.WActIII[j] = (ushort)(_data[i][12 + j] ? QuestComplete[12 + j] : 0);
                    if ((d.WActV[j] & 1) != (_data[i][21 + j] ? 1 : 0))
                        d.WActV[j] = (ushort)(_data[i][21 + j] ? QuestComplete[21 + j] : 0);
                    if (j < 3 && (d.WActIV[j] & 1) != (_data[i][18 + j] ? 1 : 0))
                        d.WActIV[j] = (ushort)(_data[i][18 + j] ? QuestComplete[18 + j] : 0);

                    if (_data[i][27]) d.WActI[3] |= 0x400;
                    else d.WActI[3] = (ushort)(d.WActI[3] & ~0x400);
                }
                d.BResetStats = (byte)(_data[i][0] ? (_data[i][28] ? 1 : 2) : 0);
            }
            return true;
        }

        public void ResetAll()
        {
            _level = 0;
            for (var i = 0; i < LevelCount; ++i) System.Array.Clear(_data[i], 0, _data[i].Length);
            rbNormal.IsChecked = true;
            ApplyToUi();
        }
    }
}
