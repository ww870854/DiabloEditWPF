using System;
using System.Windows;
using System.Windows.Controls;
using D2Save.Core;
using DiabloEdit.App.Dialogs;

namespace DiabloEdit.App.Views
{
    /// <summary>
    /// 人物基本信息页（对应原 CDlgCharBasicInfo），底部内嵌小站 / 任务两个子页。
    /// </summary>
    public partial class BasicCharInfoView : UserControl, ICharacterView
    {
        private const int LevelExpCount = 99;

        // 最近游戏时间：Core 里是 Unix 秒，界面用只读文本+弹层日历，避免自定义 DatePicker 模板不回显的问题
        private DateTime _time = DateTime.Now;

        public BasicCharInfoView()
        {
            InitializeComponent();
            InitStaticItems();
            HookAutoStat();
        }

        // ===== 耐力/生命/法力基础值自动计算 =====
        // 加载存档时用代码给各 TextBox 赋值也会触发 TextChanged，用此标志屏蔽，
        // 只有用户在界面上实际修改、且勾选了「自动计算」时才重算。
        private bool _loading;

        private void HookAutoStat()
        {
            txtStrength.TextChanged += OnStatSourceChanged;
            txtDexterity.TextChanged += OnStatSourceChanged;
            txtVitality.TextChanged += OnStatSourceChanged;
            txtEnergy.TextChanged += OnStatSourceChanged;
            txtLevel.TextChanged += OnStatSourceChanged;
            cbCharClass.SelectionChanged += OnStatSourceChanged;
        }

        private void OnAutoStatToggled(object sender, RoutedEventArgs e)
        {
            if (_loading) return;
            // 勾选的瞬间立即按当前四围/等级算一次，让用户立刻看到结果
            RecalcBaseStats();
        }

        private void OnStatSourceChanged(object sender, EventArgs e)
        {
            if (_loading) return;
            RecalcBaseStats();
        }

        /// <summary>按职业、等级、体力、精力重算耐力/生命/法力三个基础值框，当前值框不动。</summary>
        private void RecalcBaseStats()
        {
            if (chkAutoStat.IsChecked != true) return;
            if (AppState.Character == null) return;

            var cls = Math.Max(0, cbCharClass.SelectedIndex);
            var level = (int)ParseUint(txtLevel.Text, 1);
            var str = (int)ParseUint(txtStrength.Text);
            var dex = (int)ParseUint(txtDexterity.Text);
            var vit = (int)ParseUint(txtVitality.Text);
            var ene = (int)ParseUint(txtEnergy.Text);

            var (stamina, life, mana) = CharStatCalculator.Compute(cls, level, str, dex, vit, ene);

            var legacy = cbVersion.SelectedIndex >= 0 &&
                         D2Constants.IsLegacy109ByVersion(D2Constants.VersionOptions[cbVersion.SelectedIndex].Version);
            var lim = (int)(legacy ? D2Constants.LifeManaStamMax109 : D2Constants.LifeManaStamMax110);

            txtMaxStamina.Text = Math.Min(stamina, lim).ToString();
            txtMaxLife.Text = Math.Min(life, lim).ToString();
            txtMaxMana.Text = Math.Min(mana, lim).ToString();
        }

        private static MetaDatabase Meta => AppState.Meta;

        private void ApplyTime()
        {
            if (txtTime != null) txtTime.Text = _time.ToString("yyyy年M月d日HH:mm:ss");
            BuildCalendar();
        }

        private void OnTimeBoxClick(object sender, System.Windows.Input.MouseButtonEventArgs e)
        {
            _calMonth = new DateTime(_time.Year, _time.Month, 1);
            popCalendar.IsOpen = true;
            BuildCalendar();
        }

        private void OnTimePick(object sender, RoutedEventArgs e)
        {
            _calMonth = new DateTime(_time.Year, _time.Month, 1);
            popCalendar.IsOpen = true;
            BuildCalendar();
        }

        private void OnPrevMonth(object sender, RoutedEventArgs e)
        {
            _calMonth = _calMonth.AddMonths(-1);
            BuildCalendar();
        }

        private void OnNextMonth(object sender, RoutedEventArgs e)
        {
            _calMonth = _calMonth.AddMonths(1);
            BuildCalendar();
        }

        // 自绘月历当前显示的月份（每月 1 号）。用基础控件 Button/UniformGrid，
        // 不依赖 WPF 内置 Calendar（其默认模板在部分发布环境下抛 XAML 解析异常）。
        private DateTime _calMonth = DateTime.Today;
        // 星期标题随语言切换：优先取语言表补全段的「Week Days」，取不到时退回中文默认值。
        private static string[] WeekNames
        {
            get
            {
                var w = (UiText.WeekDays ?? string.Empty).Split(',');
                return w.Length >= 7 ? w : new[] { "日", "一", "二", "三", "四", "五", "六" };
            }
        }

        private void BuildCalendar()
        {
            if (tbCalTitle == null || gridCalDays == null) return;
            tbCalTitle.Text = _calMonth.ToString(UiText.MonthTitleFormat);

            gridCalWeek.Children.Clear();
            var weekBrush = new System.Windows.Media.SolidColorBrush(
                System.Windows.Media.Color.FromRgb(0x9A, 0x9A, 0xA8));
            weekBrush.Freeze();
            foreach (var w in WeekNames)
            {
                gridCalWeek.Children.Add(new TextBlock
                {
                    Text = w,
                    Foreground = weekBrush,
                    HorizontalAlignment = HorizontalAlignment.Center,
                    Margin = new Thickness(0, 2, 0, 2),
                    IsHitTestVisible = false
                });
            }

            gridCalDays.Children.Clear();
            var first = new DateTime(_calMonth.Year, _calMonth.Month, 1);
            int lead = (int)first.DayOfWeek;                 // 1 号前面的空白格数
            int days = DateTime.DaysInMonth(_calMonth.Year, _calMonth.Month);
            for (int i = 0; i < lead; ++i)
                gridCalDays.Children.Add(new UIElement());   // 占位空格
            for (int d = 1; d <= days; ++d)
            {
                var day = new DateTime(_calMonth.Year, _calMonth.Month, d);
                var btn = new Button
                {
                    Content = d.ToString(),
                    Width = 28,
                    Height = 24,
                    Padding = new Thickness(0),
                    Margin = new Thickness(1),
                    Tag = day
                };
                btn.Click += OnDayClick;
                if (day.Date == _time.Date) btn.FontWeight = FontWeights.Bold;
                gridCalDays.Children.Add(btn);
            }
        }

        private void OnDayClick(object sender, RoutedEventArgs e)
        {
            if (sender is Button b && b.Tag is DateTime d)
            {
                // 只改日期，保留原来的时分秒
                _time = d.Date.AddHours(_time.Hour).AddMinutes(_time.Minute).AddSeconds(_time.Second);
                ApplyTime();
                popCalendar.IsOpen = false;
            }
        }

        private void InitStaticItems()
        {
            cbLastAct.Items.Clear();
            foreach (var s in new[] { "I", "II", "III", "IV", "V" }) cbLastAct.Items.Add(s);
        }

        /// <summary>右侧「技能」按钮：打开人物技能对话框（对应原 IDC_BUTTON1 / CDlgSkills）。</summary>
        private void OnSkills(object sender, RoutedEventArgs e)
        {
            if (!AppState.HasTitle) return;
            var c = AppState.Character;
            var dlg = new Dialogs.SkillsDialog(c.CharClass, c.Skills.BSkillLevel)
            {
                Owner = Window.GetWindow(this)
            };
            dlg.ShowDialog();
        }

        public void LoadText()
        {
            var m = Meta;
            if (m == null) return;

            var ui = new Func<int, string>(i => m.CharBasicInfoUI((uint)(4 + i)));

            lMana.Text = ui(0);
            lVersion.Text = ui(1);
            lCharacter.Text = ui(2);
            lName.Text = ui(3);
            lTitle.Text = ui(4);
            lLastTime.Text = ui(6);
            lLastPos.Text = ui(7);
            lLevel.Text = ui(8);
            lExp.Text = ui(9);
            lLevelExp.Text = ui(10);
            lAttributes.Text = ui(11);
            lStr.Text = ui(12);
            lDex.Text = ui(13);
            lVit.Text = ui(14);
            lEne.Text = ui(15);
            lStatPoints.Text = ui(16);
            lBase.Text = ui(17);
            lCur.Text = ui(18);
            lStamina.Text = ui(19);
            lLife.Text = ui(20);
            chkLadder.Content = ui(21);
            chkExpansion.Content = ui(22);
            chkHardcore.Content = ui(23);
            chkDied.Content = ui(24);
            chkAutoStat.Content = UiText.AutoCalculate;
            chkAutoStat.ToolTip = UiText.AutoCalculateTip;
            lSkillPoints.Text = ui(25);
            lGoldBody.Text = ui(26);
            lGoldStash.Text = ui(27);
            // ACT 在原版里是写死在对话框资源里的静态文字 "ACT"，不读语言表；
            // 旧实现误取 OtherUI(0)（"请选择角色"）导致标签串位。
            lAct.Text = "ACT：";

            // 底部子页
            tabWayPoints.Header = m.CharBasicInfoUI(1);
            tabQuest.Header = m.CharBasicInfoUI(2);

            // 版本下拉
            var verSel = cbVersion.SelectedIndex;
            cbVersion.Items.Clear();
            foreach (var v in D2Constants.VersionOptions) cbVersion.Items.Add(v.Label);
            cbVersion.SelectedIndex = verSel < 0 ? 0 : verSel;

            // 角色下拉
            var clsSel = cbCharClass.SelectedIndex;
            cbCharClass.Items.Clear();
            for (uint i = 0; i < MetaDatabase.CLASS_NAME_SIZE; ++i) cbCharClass.Items.Add(m.ClassName(i));
            cbCharClass.SelectedIndex = clsSel < 0 ? 0 : clsSel;

            // 难度下拉
            var difSel = cbLastDiff.SelectedIndex;
            cbLastDiff.Items.Clear();
            for (uint i = 0; i < m.DifficultyNameSize; ++i) cbLastDiff.Items.Add(m.DifficultyName(i));
            cbLastDiff.SelectedIndex = difSel < 0 ? 0 : difSel;

            // 等级与经验对照表下拉
            var levSel = cbLevelExp.SelectedIndex;
            cbLevelExp.Items.Clear();
            for (var i = 0; i < LevelExpCount; ++i)
                cbLevelExp.Items.Add($"{i + 1}    {D2Constants.LevelAndExperience[i]}");
            cbLevelExp.SelectedIndex = levSel < 0 ? 0 : levSel;

            wayPoints.LoadText();
            questInfo.LoadText();
            RefreshRangeLabels();
        }

        private void RefreshRangeLabels()
        {
            lLevelRange.Text = " 1-127";
            lStrRange.Text = lDexRange.Text = lVitRange.Text = lEneRange.Text = " 0-1023";
            lStatRange.Text = " 0-1023";
            lSkillRange.Text = " 0-255";
            lLifeRange.Text = "";

            var legacy = cbVersion.SelectedIndex >= 0 &&
                         D2Constants.IsLegacy109ByVersion(D2Constants.VersionOptions[cbVersion.SelectedIndex].Version);
            var lim = legacy ? D2Constants.LifeManaStamMax109 : D2Constants.LifeManaStamMax110;
            lLifeRange.Text = " 0-" + lim;

            var phys = legacy ? D2Constants.GoldPhysicalMax109 : D2Constants.GoldPhysicalMax110;
            var maxBody = Math.Min(D2Constants.GoldModBodyLimit, phys);
            var maxStash = Math.Min(D2Constants.GoldModStashLimit, phys);
            lGoldBodyRange.Text = " 0-" + maxBody;
            lGoldStashRange.Text = " 0-" + maxStash;
        }

        public void UpdateUI()
        {
            var c = AppState.Character;
            if (c == null) return;

            _loading = true;
            try
            {
            cbVersion.SelectedIndex = D2Constants.VersionIndexFromCode(c.DwVersion);
            cbCharClass.SelectedIndex = c.CharClass < cbCharClass.Items.Count ? c.CharClass : 0;
            chkLadder.IsChecked = c.IsLadder();
            chkExpansion.IsChecked = c.IsExpansion();
            chkHardcore.IsChecked = c.IsHardcore();
            chkDied.IsChecked = c.IsDiedBefore();
            txtName.Text = c.GetName();

            if (c.CharTitle == 0xF) txtTitle.Text = "Patriarch/Matriarch";
            else if (c.CharTitle >= 0xA) txtTitle.Text = "Champion";
            else if (c.CharTitle >= 5) txtTitle.Text = "Slayer";
            else txtTitle.Text = "";

            try { _time = DateTimeOffset.FromUnixTimeSeconds(c.DwTime).LocalDateTime; }
            catch { _time = DateTime.Now; }
            ApplyTime();

            cbLastDiff.SelectedIndex = 0;
            cbLastAct.SelectedIndex = 0;
            for (var i = 0; i < 3; ++i)
            {
                if (c.Town[i] != 0)
                {
                    cbLastDiff.SelectedIndex = i;
                    cbLastAct.SelectedIndex = c.Town[i] & 7;
                }
            }

            var v = c.PlayerStats.AdwValue;
            txtStrength.Text = v[0].ToString();
            txtEnergy.Text = v[1].ToString();
            txtDexterity.Text = v[2].ToString();
            txtVitality.Text = v[3].ToString();
            txtStatPoints.Text = v[4].ToString();
            txtSkillPoints.Text = v[5].ToString();
            txtCurLife.Text = (v[6] >> 8).ToString();
            txtMaxLife.Text = (v[7] >> 8).ToString();
            txtCurMana.Text = (v[8] >> 8).ToString();
            txtMaxMana.Text = (v[9] >> 8).ToString();
            txtCurStamina.Text = (v[0xA] >> 8).ToString();
            txtMaxStamina.Text = (v[0xB] >> 8).ToString();
            txtLevel.Text = v[0xC].ToString();
            txtExp.Text = v[0xD].ToString();
            txtGoldBody.Text = v[0xE].ToString();
            txtGoldStash.Text = v[0xF].ToString();
            cbLevelExp.SelectedIndex = Math.Clamp((int)v[0xC] - 1, 0, LevelExpCount - 1);

            // 打开存档默认不自动计算，保留存档里已有的基础值；用户需要时自行勾选
            chkAutoStat.IsChecked = false;

            wayPoints.UpdateUI();
            questInfo.UpdateUI();
            RefreshRangeLabels();
            }
            finally { _loading = false; }
        }

        private static uint ParseUint(string s, uint def = 0)
            => uint.TryParse(s, out var v) ? v : def;

        public bool GatherData()
        {
            var c = AppState.Character;
            if (c == null) return true;

            var sel = cbVersion.SelectedIndex;
            if (sel < 0 || sel >= D2Constants.VersionOptions.Length) sel = 0;
            c.DwVersion = D2Constants.VersionOptions[sel].Version;

            if (!D2Encoding.CheckCharName(txtName.Text))
            {
                Ui.ShowError(Meta.MsgBoxInfo(0));
                return false;
            }
            c.SetName(txtName.Text);

            var level = ParseUint(txtLevel.Text);
            if (level < 1 || level > 127)
            {
                Ui.ShowError(Meta.MsgBoxInfo(1));
                return false;
            }

            var legacy = D2Constants.IsLegacy109ByVersion(c.DwVersion);
            var lim = legacy ? D2Constants.LifeManaStamMax109 : D2Constants.LifeManaStamMax110;
            if (ParseUint(txtCurLife.Text) > lim || ParseUint(txtMaxLife.Text) > lim ||
                ParseUint(txtCurMana.Text) > lim || ParseUint(txtMaxMana.Text) > lim ||
                ParseUint(txtCurStamina.Text) > lim || ParseUint(txtMaxStamina.Text) > lim)
            {
                Ui.ShowError(Meta.MsgBoxInfo(5));
                return false;
            }

            var phys = legacy ? D2Constants.GoldPhysicalMax109 : D2Constants.GoldPhysicalMax110;
            var maxBody = Math.Min(D2Constants.GoldModBodyLimit, phys);
            var maxStash = Math.Min(D2Constants.GoldModStashLimit, phys);
            var goldBody = ParseUint(txtGoldBody.Text);
            var goldStash = ParseUint(txtGoldStash.Text);
            if (goldBody > maxBody || goldStash > maxStash)
            {
                Ui.ShowError(Meta.MsgBoxInfo(5));
                return false;
            }
            if ((goldBody > D2Constants.GoldVanillaBodyLimit && goldBody <= D2Constants.GoldModBodyLimit) ||
                (goldStash > D2Constants.GoldVanillaStashLimit && goldStash <= D2Constants.GoldModStashLimit))
            {
                var r = DarkMessageBox.Show(
                    UiText.GoldTooMuchText,
                    UiText.GoldTooMuchTitle, MessageBoxButton.YesNo, MessageBoxImage.Warning);
                if (r != MessageBoxResult.Yes) return false;
            }

            c.CharClass = (byte)Math.Max(0, cbCharClass.SelectedIndex);
            SetBit(ref c.CharType, 0x40, chkLadder.IsChecked == true);
            SetBit(ref c.CharType, 0x20, chkExpansion.IsChecked == true);
            SetBit(ref c.CharType, 0x04, chkHardcore.IsChecked == true);
            SetBit(ref c.CharType, 0x08, chkDied.IsChecked == true);

            c.DwTime = (uint)new DateTimeOffset(
                new DateTime(_time.Year, _time.Month, _time.Day, _time.Hour, _time.Minute, _time.Second,
                             DateTimeKind.Local)).ToUnixTimeSeconds();

            c.Town[0] = c.Town[1] = c.Town[2] = 0;
            var d = Math.Max(0, cbLastDiff.SelectedIndex);
            c.Town[d] = (byte)(0x80 + Math.Max(0, cbLastAct.SelectedIndex));

            var v = c.PlayerStats.AdwValue;
            v[0] = ParseUint(txtStrength.Text);
            v[1] = ParseUint(txtEnergy.Text);
            v[2] = ParseUint(txtDexterity.Text);
            v[3] = ParseUint(txtVitality.Text);
            v[4] = ParseUint(txtStatPoints.Text);
            v[5] = ParseUint(txtSkillPoints.Text);
            v[6] = ParseUint(txtCurLife.Text) << 8;
            v[7] = ParseUint(txtMaxLife.Text) << 8;
            v[8] = ParseUint(txtCurMana.Text) << 8;
            v[9] = ParseUint(txtMaxMana.Text) << 8;
            v[0xA] = ParseUint(txtCurStamina.Text) << 8;
            v[0xB] = ParseUint(txtMaxStamina.Text) << 8;
            v[0xC] = c.CharLevel = (byte)level;
            v[0xD] = ParseUint(txtExp.Text);
            v[0xE] = goldBody;
            v[0xF] = goldStash;

            if (!wayPoints.GatherData()) return false;
            if (!questInfo.GatherData()) return false;
            return true;
        }

        private static void SetBit(ref byte value, byte mask, bool on)
        {
            if (on) value |= mask; else value = (byte)(value & ~mask);
        }

        public void ResetAll()
        {
            _loading = true;
            try
            {
            chkAutoStat.IsChecked = false;
            cbVersion.SelectedIndex = 0;
            cbCharClass.SelectedIndex = 0;
            cbLastDiff.SelectedIndex = 0;
            cbLastAct.SelectedIndex = 0;
            cbLevelExp.SelectedIndex = 0;
            chkLadder.IsChecked = chkExpansion.IsChecked = chkHardcore.IsChecked = chkDied.IsChecked = false;
            txtName.Text = txtTitle.Text = "";
            txtLevel.Text = "1";
            txtExp.Text = "0";
            foreach (var box in new[]
            {
                txtStrength, txtDexterity, txtEnergy, txtVitality, txtStatPoints,
                txtMaxStamina, txtCurStamina, txtMaxLife, txtCurLife, txtMaxMana, txtCurMana,
                txtSkillPoints, txtGoldBody, txtGoldStash,
            })
                box.Text = "0";
            _time = DateTime.Now;
            ApplyTime();
            wayPoints.ResetAll();
            questInfo.ResetAll();
            }
            finally { _loading = false; }
        }

        /// <summary>视图菜单：显示/隐藏内嵌的小站子页签（小站只保留本页这一份）。</summary>
        public void SetWaypointsVisible(bool visible)
        {
            tabWayPoints.Visibility = visible ? Visibility.Visible : Visibility.Collapsed;
        }

        /// <summary>视图菜单：显示/隐藏内嵌的任务子页签（任务只保留本页这一份）。</summary>
        public void SetQuestVisible(bool visible)
        {
            tabQuest.Visibility = visible ? Visibility.Visible : Visibility.Collapsed;
        }
    }
}
