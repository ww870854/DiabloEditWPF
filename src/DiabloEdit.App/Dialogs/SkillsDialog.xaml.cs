using System;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using D2Save.Core;

namespace DiabloEdit.App.Dialogs
{
    /// <summary>
    /// 人物技能对话框（对应原 CDlgSkills）：30 个技能分 3 棵技能树，按角色顺序显示与写回。
    /// </summary>
    public partial class SkillsDialog : Window
    {
        private const int SkillCount = MetaDatabase.CLASS_SKILL_NAME_SIZE; // 30
        private const int TabCount = MetaDatabase.CLASS_SKILL_TAB_SIZE;    // 3

        private readonly int _charClass;
        private readonly byte[] _target;              // 存档中的绝对技能数组
        private readonly byte[] _skills = new byte[SkillCount]; // 按「角色内顺序」的技能等级
        private readonly TextBox[] _boxes = new TextBox[SkillCount];

        public SkillsDialog(int charClass, byte[] skills)
        {
            InitializeComponent();
            _charClass = charClass;
            _target = skills;

            for (var i = 0; i < SkillCount; ++i)
                _skills[i] = skills[MetaDatabase.ClassSkillIndex[charClass, i]];

            BuildRows();
            LoadText();

            DarkDialogHelper.EnableClip(this, RootBorder);
        }

        private void OnCaptionDrag(object sender, MouseButtonEventArgs e)
            => DarkDialogHelper.OnCaptionDrag(e);

        private void OnClose(object sender, RoutedEventArgs e) => Close();

        private static MetaDatabase Meta => AppState.Meta;

        /// <summary>取「其他窗口UI」段词条，缺失时回退到内置文本。</summary>
        private static string Other(MetaDatabase m, uint index, string fallback)
        {
            var s = m != null ? m.OtherUI(index) : string.Empty;
            return string.IsNullOrEmpty(s) ? fallback : s;
        }

        private void BuildRows()
        {
            var cols = new[] { col0, col1, col2 };
            for (var i = 0; i < SkillCount; ++i)
            {
                var row = new Grid { Margin = new Thickness(0, 2, 0, 2) };
                row.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(34) });
                row.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });

                var box = new TextBox { Text = "0", Width = 30, HorizontalAlignment = HorizontalAlignment.Left };
                Grid.SetColumn(box, 0);
                row.Children.Add(box);
                _boxes[i] = box;

                var label = new TextBlock { VerticalAlignment = VerticalAlignment.Center, TextWrapping = TextWrapping.NoWrap };
                Grid.SetColumn(label, 1);
                row.Children.Add(label);

                cols[i / 10].Children.Add(row);
            }
        }

        private void LoadText()
        {
            var m = Meta;

            var title = m != null ? m.CharBasicInfoUI(3) : string.Empty;
            if (string.IsNullOrEmpty(title)) title = "人物技能";
            Title = title;
            txtCaption.Text = title;
            btnAll.Content = Other(m, 10, "全");
            btnOk.Content = Other(m, 11, "确认");
            btnCancel.Content = Other(m, 12, "取消");

            if (m == null) return;

            h0.Text = m.ClassSkillTabName(0, (uint)_charClass);
            h1.Text = m.ClassSkillTabName(1, (uint)_charClass);
            h2.Text = m.ClassSkillTabName(2, (uint)_charClass);

            for (var i = 0; i < SkillCount; ++i)
            {
                var row = (Grid)_boxes[i].Parent;
                ((TextBlock)row.Children[1]).Text = m.ClassSkillName((uint)i, (uint)_charClass);
                _boxes[i].Text = _skills[i].ToString();
            }
        }

        private void OnAll(object sender, RoutedEventArgs e)
        {
            if (!byte.TryParse(txtAll.Text, out var v) || v > 127)
            {
                DarkMessageBox.Show(Ui.Format(Meta.MsgBoxInfo(5)), Ui.Warning, MessageBoxButton.OK, MessageBoxImage.Warning);
                return;
            }
            for (var i = 0; i < SkillCount; ++i)
            {
                _skills[i] = v;
                _boxes[i].Text = v.ToString();
            }
        }

        private void OnOk(object sender, RoutedEventArgs e)
        {
            for (var i = 0; i < SkillCount; ++i)
            {
                if (!byte.TryParse(_boxes[i].Text, out var v) || v > 127)
                {
                    DarkMessageBox.Show(Ui.Format(Meta.MsgBoxInfo(5)), Ui.Warning, MessageBoxButton.OK, MessageBoxImage.Warning);
                    return;
                }
                _skills[i] = v;
            }
            for (var i = 0; i < SkillCount; ++i)
                _target[MetaDatabase.ClassSkillIndex[_charClass, i]] = _skills[i];
            DialogResult = true;
        }

        private void OnCancel(object sender, RoutedEventArgs e) => DialogResult = false;
    }
}
