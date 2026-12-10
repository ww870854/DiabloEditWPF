using System.Windows;
using System.Windows.Input;
using Microsoft.Win32;

namespace DiabloEdit.App.Dialogs
{
    /// <summary>
    /// 战网路径配置窗口：一个「启用战网修改」总开关，加「存档路径」「角色信息路径」两项。
    /// 勾选总开关时两项路径生效（保存 .d2s 后据此同步角色信息档），不勾选时这两项不生效、同步直接跳过。
    /// 点「确定」写回 AppSettings 并持久化到 settings.json。
    /// </summary>
    public partial class NetPathDialog : Window
    {
        public NetPathDialog()
        {
            InitializeComponent();
            LoadText();

            chkNet.IsChecked = AppSettings.NetModeEnabled;
            txtSave.Text = AppSettings.SavePath ?? string.Empty;
            txtHero.Text = AppSettings.HeroInfoPath ?? string.Empty;
            UpdateEnabled();

            DarkDialogHelper.EnableClip(this, RootBorder);
        }

        /// <summary>按当前语言刷新窗口文字（本窗口为迁移期新增，文案取自语言表补全段）。</summary>
        private void LoadText()
        {
            Title = UiText.NetPathSettings;
            txtCaption.Text = UiText.NetPathSettings;
            chkNet.Content = UiText.EnableNetEdit;
            lSave.Text = UiText.SavePath;
            lHero.Text = UiText.HeroInfoPath;
            btnSave.Content = UiText.Browse;
            btnHero.Content = UiText.Browse;
            lHint.Text = UiText.NetPathNote;
            btnOk.Content = UiText.Confirm;
            btnCancel.Content = UiText.Cancel;
        }

        private void OnCaptionDrag(object sender, MouseButtonEventArgs e)
            => DarkDialogHelper.OnCaptionDrag(e);

        private void OnClose(object sender, RoutedEventArgs e) => Close();

        /// <summary>总开关变化：两项路径与浏览按钮的可用状态跟随勾选。</summary>
        private void OnNetChecked(object sender, RoutedEventArgs e) => UpdateEnabled();

        private void UpdateEnabled()
        {
            if (txtSave == null) return;
            var on = chkNet.IsChecked == true;
            txtSave.IsEnabled = on;
            btnSave.IsEnabled = on;
            txtHero.IsEnabled = on;
            btnHero.IsEnabled = on;
            lSave.Opacity = on ? 1.0 : 0.5;
            lHero.Opacity = on ? 1.0 : 0.5;
        }

        private void OnBrowseSave(object sender, RoutedEventArgs e)
        {
            var dlg = new OpenFolderDialog { Title = UiText.ChooseSaveFolder };
            if (dlg.ShowDialog(this) == true) txtSave.Text = dlg.FolderName;
        }

        private void OnBrowseHero(object sender, RoutedEventArgs e)
        {
            // 选目录而非单个文件：战网把角色信息档放在账号子目录中，指定所在目录（或其上级存档目录）更实用
            var dlg = new OpenFolderDialog { Title = UiText.ChooseHeroInfoFolder };
            if (dlg.ShowDialog(this) == true) txtHero.Text = dlg.FolderName;
        }

        private void OnOk(object sender, RoutedEventArgs e)
        {
            AppSettings.NetModeEnabled = chkNet.IsChecked == true;
            AppSettings.SavePath = (txtSave.Text ?? string.Empty).Trim();
            AppSettings.HeroInfoPath = (txtHero.Text ?? string.Empty).Trim();
            AppSettings.Save();
            DialogResult = true;
            Close();
        }
    }
}
