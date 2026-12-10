using System.Windows;
using System.Windows.Input;
using D2Save.Core;

namespace DiabloEdit.App.Dialogs
{
    /// <summary>新建人物时选择角色（对应原 CDlgSelectChar）。</summary>
    public partial class SelectCharDialog : Window
    {
        /// <summary>选中的角色索引（0..6）。</summary>
        public int SelectedIndex { get; private set; }

        public SelectCharDialog()
        {
            InitializeComponent();
            var m = AppState.Meta;
            if (m != null)
                for (uint i = 0; i < MetaDatabase.CLASS_NAME_SIZE; ++i)
                    cbClass.Items.Add(m.ClassName(i));
            cbClass.SelectedIndex = 0;

            LoadText();
            DarkDialogHelper.EnableClip(this, RootBorder);
        }

        /// <summary>按当前语言刷新窗口文字。</summary>
        private void LoadText()
        {
            var m = AppState.Meta;
            var title = m != null ? m.OtherUI(0) : string.Empty;
            if (string.IsNullOrEmpty(title)) title = "请选择角色";
            Title = title;
            txtCaption.Text = title;
            lRole.Text = UiText.CharacterClass;
            btnOk.Content = UiText.Confirm;
            btnCancel.Content = UiText.Cancel;
        }

        private void OnCaptionDrag(object sender, MouseButtonEventArgs e)
            => DarkDialogHelper.OnCaptionDrag(e);

        private void OnClose(object sender, RoutedEventArgs e) => Close();

        private void OnOk(object sender, RoutedEventArgs e)
        {
            SelectedIndex = cbClass.SelectedIndex < 0 ? 0 : cbClass.SelectedIndex;
            DialogResult = true;
        }

        private void OnCancel(object sender, RoutedEventArgs e) => DialogResult = false;
    }
}
