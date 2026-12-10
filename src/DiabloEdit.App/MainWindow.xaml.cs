using System;
using System.Collections.Generic;
using System.Windows;
using System.Windows.Input;
using System.Windows.Media;
using Microsoft.Win32;
using D2Save.Core;
using DiabloEdit.App.Views;

namespace DiabloEdit.App
{
    /// <summary>
    /// 主窗口：自绘标题栏、菜单栏、工具栏、两个属性页（基本信息[内嵌小站/任务]、物品）、状态栏。
    /// 对应原 CDiabloEdit2View + CMainFrame 的文件、视图与语言命令。
    /// </summary>
    public partial class MainWindow : Window
    {
        private readonly List<ICharacterView> _views = new List<ICharacterView>();

        public MainWindow()
        {
            InitializeComponent();

            // 仅基本信息（内部已聚合小站/任务）与物品两页，避免小站/任务出现两份
            _views.Add(basicView);
            _views.Add(itemsView);

            SourceInitialized += OnSourceInitialized;
            Loaded += (s, e) => UpdateRoundClip();
            StateChanged += OnStateChanged;
            LocationChanged += OnWindowGeometryChanged;
            SizeChanged += OnWindowGeometryChanged;
            AppState.TextChanged += OnTextChanged;

            LoadText();
            UpdateTitle();
            UpdateRoundClip();
            App.Trace("MainWindow: 初始化完成");
        }

        private void OnTextChanged() => LoadText();

        // ---------- 圆角裁剪：内容统一按根 Border 的实际矩形裁圆角 ----------

        private void OnSourceInitialized(object sender, EventArgs e) => UpdateRoundClip();

        private void OnWindowGeometryChanged(object sender, EventArgs e) => UpdateRoundClip();

        private void OnStateChanged(object sender, EventArgs e)
        {
            if (btnMax == null) return;
            // 最大化铺满工作区（不挡任务栏），还原回圆角
            if (WindowState == WindowState.Maximized)
            {
                RootBorder.CornerRadius = new CornerRadius(0);
                btnMax.Content = "❐";
            }
            else
            {
                RootBorder.CornerRadius = new CornerRadius(12);
                btnMax.Content = "▢";
            }
            UpdateRoundClip();
        }

        private void UpdateRoundClip()
        {
            if (RootBorder == null) return;
            // 只读实际布局尺寸做几何裁剪，绝不能在此手动 Measure/Arrange：
            // 强制重排会用当时的固定尺寸排布内部内容，切换 Tab 后内容量错、被裁掉，
            // 直到点标题栏引发窗口尺寸/状态变化重新布局才恢复——即用户反馈的问题1。
            double w = RootBorder.ActualWidth;
            double h = RootBorder.ActualHeight;
            if (w <= 0 || h <= 0) return;
            var r = RootBorder.CornerRadius.TopLeft;
            var clip = new RectangleGeometry(new Rect(0, 0, w, h), r, r);
            clip.Freeze();
            RootBorder.Clip = clip;
        }

        protected override void OnStateChanged(EventArgs e)
        {
            base.OnStateChanged(e);
            // 最大化时限制在工作区内，避免无边框窗口盖住任务栏
            if (WindowState == WindowState.Maximized)
            {
                var work = SystemParameters.WorkArea;
                MaxWidth = work.Width;
                MaxHeight = work.Height;
                Margin = new Thickness(0);
            }
            else
            {
                MaxWidth = double.PositiveInfinity;
                MaxHeight = double.PositiveInfinity;
            }
        }

        // ---------- 自绘标题栏 ----------

        private void OnTitleBarDrag(object sender, MouseButtonEventArgs e)
        {
            if (e.ChangedButton != MouseButton.Left) return;
            if (e.ClickCount == 2) ToggleMaxRestore();
            else if (WindowState == WindowState.Maximized)
            {
                // 最大化时按下先还原到光标所在位置，再跟随拖动
                var pt = PointToScreen(e.GetPosition(this));
                WindowState = WindowState.Normal;
                Left = pt.X - ActualWidth / 2;
                Top = pt.Y - 30;
                DragMove();
            }
            else DragMove();
        }

        private void OnMinimize(object sender, RoutedEventArgs e)
            => WindowState = WindowState.Minimized;

        private void OnMaxRestore(object sender, RoutedEventArgs e) => ToggleMaxRestore();

        private void ToggleMaxRestore()
            => WindowState = WindowState == WindowState.Maximized
                ? WindowState.Normal
                : WindowState.Maximized;

        private void OnCloseWindow(object sender, RoutedEventArgs e) => Close();

        // ---------- 视图 / 工具栏开关 ----------

        // 关键修复：XAML 中这四项带 IsChecked="True"，WPF 在 InitializeComponent 解析
        // 期间会立刻触发一次 Checked；此时窗口尚未初始化完成，工具栏/状态栏/内容页字段
        // 仍为 null，直接访问会抛 NullReferenceException，主窗口根本建不出来（表现为双击无反应）。
        // 统一加守卫：未初始化或目标控件缺失时直接返回，初始可见性由 XAML 默认值保证。
        private void OnToggleStatusBar(object sender, RoutedEventArgs e)
        {
            if (!IsInitialized || statusBar == null) return;
            statusBar.Visibility = miStatusBar.IsChecked ? Visibility.Visible : Visibility.Collapsed;
        }

        private void OnToggleToolBar(object sender, RoutedEventArgs e)
        {
            if (!IsInitialized || toolBar == null) return;
            toolBar.Visibility = miToolbar.IsChecked ? Visibility.Visible : Visibility.Collapsed;
        }

        private void OnToolbarUndo(object sender, RoutedEventArgs e)
        {
            // 撤销修改：从磁盘重新载入当前档案，放弃内存改动
            if (!AppState.HasTitle || string.IsNullOrEmpty(AppState.PathName))
            {
                ResetViews();
                return;
            }
            if (!AppState.OpenFrom(AppState.PathName, out var err))
            {
                Ui.ShowError(err);
                return;
            }
            RefreshViews();
        }

        //private void OnToolbarReset(object sender, RoutedEventArgs e)
        //{
        //    if (!AppState.HasTitle) return;
        //    if (!Ui.Confirm(ResetConfirmText())) return;
        //    ResetViews();
        //}
        private void OnToolbarReset(object sender, RoutedEventArgs e)
        {
            // 「重置」按钮改为「关闭存档」：卸载当前打开的人物存档
            if (!AppState.HasTitle) return;          // 没打开存档，直接忽略

            // 关闭前处理未保存改动：选「取消」则中止关闭
            //if (!ConfirmDiscard()) return;

            AppState.CloseFile();                    // 清空人物 / 路径 / 标题（AppState 自带）
            ResetViews();                            // 清空各视图控件
            UpdateTitle();                           // 标题回到 "Diablo Edit"
            statusText.Text = string.Empty;          // 状态栏清空
        }

        private void OnToolbarSkills(object sender, RoutedEventArgs e)
        {
            if (!AppState.HasTitle) return;
            var c = AppState.Character;
            var dlg = new Dialogs.SkillsDialog(c.CharClass, c.Skills.BSkillLevel) { Owner = this };
            dlg.ShowDialog();
        }

        /// <summary>按当前语言刷新全部界面文字（对应原 CDiabloEdit2View::LoadText）。</summary>
        public void LoadText()
        {
            var m = AppState.Meta;
            if (m == null) return;

            // 顶层菜单
            menuFile.Header = Ui.Mnemonic(m.SystemMenu(0));
            menuView.Header = Ui.Mnemonic(m.SystemMenu(1));
            menuHelp.Header = Ui.Mnemonic(m.SystemMenu(2));
            miNew.Header = Ui.Mnemonic(m.SystemMenu(3));
            miOpen.Header = Ui.Mnemonic(m.SystemMenu(4));
            miSave.Header = Ui.Mnemonic(m.SystemMenu(5));
            miSaveAs.Header = Ui.Mnemonic(m.SystemMenu(6));
            miExit.Header = Ui.Mnemonic(m.SystemMenu(8));
            miToolbar.Header = Ui.Mnemonic(m.SystemMenu(9));
            miStatusBar.Header = Ui.Mnemonic(m.SystemMenu(10));
            miLanguage.Header = Ui.Mnemonic(m.SystemMenu(11));
            miAbout.Header = Ui.Mnemonic(m.SystemMenu(12));
            miNetCfg.Header = UiText.NetPathSettings;

            // 语言子菜单
            miLang1.Header = Ui.Mnemonic(m.LangTitle(0));
            miLang2.Header = Ui.Mnemonic(m.LangTitle(1));
            miLang3.Header = Ui.Mnemonic(m.LangTitle(2));
            miLang1.IsChecked = m.LangIndex == 0;
            miLang2.IsChecked = m.LangIndex == 1;
            miLang3.IsChecked = m.LangIndex == 2;
            miLang2.IsEnabled = m.LangCount() > 1;
            miLang3.IsEnabled = m.LangCount() > 2;

            // 顶层属性页：基本信息（内嵌小站/任务）与人物物品两页
            tabBasic.Header = Ui.Mnemonic(m.CharBasicInfoUI(0));
            tabItems.Header = Ui.Mnemonic(m.OtherUI(9));

            // 工具栏与状态栏
            tbNew.Content = UiText.NewButton;
            tbOpen.Content = UiText.OpenButton;
            tbSave.Content = UiText.SaveButton;
            tbUndo.Content = UiText.Undo;
            tbReset.Content = UiText.CloseButton;
            tbSkills.Content = m.CharBasicInfoUI(3);

            foreach (var v in _views) v.LoadText();
            statusText.Text = string.IsNullOrEmpty(AppState.PathName) ? UiText.Ready : AppState.PathName;
        }

        private void UpdateTitle()
        {
            string t = AppState.HasTitle ? AppState.Title + " - Diablo Edit" : "Diablo Edit";
            Title = t;
            if (txtTitle != null) txtTitle.Text = t;
        }

        private void SetLanguage(int index)
        {
            if (AppState.Meta == null || AppState.Meta.LangIndex == index) return;
            AppState.Meta.LangIndex = index;
            AppState.RaiseTextChanged();
        }

        private void OnLanguage1(object sender, RoutedEventArgs e) => SetLanguage(0);
        private void OnLanguage2(object sender, RoutedEventArgs e) => SetLanguage(1);
        private void OnLanguage3(object sender, RoutedEventArgs e) => SetLanguage(2);

        private void ResetViews()
        {
            foreach (var v in _views) v.ResetAll();
        }

        private void RefreshViews()
        {
            foreach (var v in _views) v.UpdateUI();
        }

        private bool GatherAll()
        {
            foreach (var v in _views)
                if (!v.GatherData()) return false;
            return true;
        }

        /// <summary>若有未保存改动，返回是否应继续（Cancel 时返回 false）。</summary>
        private bool ConfirmDiscard()
        {
            if (!AppState.HasTitle) return true;
            var r = Ui.ConfirmSave(Ui.Format(AppState.Meta.MsgBoxInfo(8), AppState.Title));
            if (r == MessageBoxResult.Cancel) return false;
            if (r == MessageBoxResult.Yes) return SaveCurrent();
            return true;
        }

        private void OnFileNew(object sender, RoutedEventArgs e)
        {
            if (!ConfirmDiscard()) return;

            var dlg = new Dialogs.SelectCharDialog { Owner = this };
            if (dlg.ShowDialog() != true) return;

            var sel = dlg.SelectedIndex;
            var ch = new CCharacter();
            // 复用元数据层构造的默认人物骨架，再套用所选角色的初始属性
            var tpl = AppState.Meta?.NewCharacter;
            if (tpl != null) ch = CloneNewCharacter(tpl);

            ch.DwVersion = 0x5C;
            ch.PlayerStats.AdwValue[0] = (uint)D2Constants.InitPoints[sel, 0];
            ch.PlayerStats.AdwValue[1] = (uint)D2Constants.InitPoints[sel, 1];
            ch.PlayerStats.AdwValue[2] = (uint)D2Constants.InitPoints[sel, 2];
            ch.PlayerStats.AdwValue[3] = (uint)D2Constants.InitPoints[sel, 3];
            ch.PlayerStats.AdwValue[0xA] = ch.PlayerStats.AdwValue[0xB] = (uint)D2Constants.InitPoints[sel, 4];
            ch.PlayerStats.AdwValue[6] = ch.PlayerStats.AdwValue[7] = (uint)D2Constants.InitPoints[sel, 5];
            ch.PlayerStats.AdwValue[8] = ch.PlayerStats.AdwValue[9] = (uint)D2Constants.InitPoints[sel, 6];
            ch.CharClass = (byte)sel;
            ch.DwTime = (uint)DateTimeOffset.UtcNow.ToUnixTimeSeconds();

            AppState.Character = ch;
            AppState.PathName = string.Empty;
            AppState.Title = "new";
            RefreshViews();
            UpdateTitle();
            statusText.Text = string.Empty;
        }

        /// <summary>把元数据层的新建人物模板深拷贝一份（避免后续编辑污染模板）。</summary>
        private static CCharacter CloneNewCharacter(CCharacter src)
        {
            var tmp = System.IO.Path.Combine(System.IO.Path.GetTempPath(), Guid.NewGuid().ToString("N") + ".d2s");
            try
            {
                src.WriteFile(tmp);
                return CCharacter.ReadFile(tmp);
            }
            catch
            {
                return new CCharacter();
            }
            finally
            {
                try { if (System.IO.File.Exists(tmp)) System.IO.File.Delete(tmp); } catch { }
            }
        }

        private void OnFileOpen(object sender, RoutedEventArgs e)
        {
            if (!ConfirmDiscard()) return;

            var dlg = new OpenFileDialog
            {
                Filter = "Diablo II Character(*.d2s)|*.d2s|All File(*.*)|*.*",
                CheckFileExists = true,
            };
            if (dlg.ShowDialog(this) != true) return;

            if (!AppState.OpenFrom(dlg.FileName, out var err))
            {
                Ui.ShowError(err);
                AppState.PathName = string.Empty;
                return;
            }

            AppState.Title = System.IO.Path.GetFileNameWithoutExtension(dlg.FileName);
            RefreshViews();
            UpdateTitle();
            statusText.Text = AppState.PathName;
        }

        private bool SaveCurrent()
        {
            if (!AppState.HasTitle) return true;
            if (!GatherAll()) return false;

            if (AppState.PathName.Length > 0)
            {
                var sameName = string.Equals(AppState.Title, AppState.Character.GetName(),
                    StringComparison.OrdinalIgnoreCase);
                if (!sameName && !Ui.Confirm(AppState.Meta.MsgBoxInfo(9)))
                    return false;
                if (!AppState.TrySaveTo(AppState.PathName, out var err))
                {
                    Ui.ShowError(err);
                    return false;
                }
                AppState.Title = AppState.Character.GetName();
                UpdateTitle();
                ShowSaveNote();
                return true;
            }
            return SaveAs();
        }

        private bool SaveAs()
        {
            var dlg = new SaveFileDialog
            {
                Filter = "Diablo II Character(*.d2s)|*.d2s|All File(*.*)|*.*",
                FileName = AppState.Character.GetName() + ".d2s",
                OverwritePrompt = true,
            };
            if (dlg.ShowDialog(this) != true) return false;

            if (!GatherAll()) return false;
            if (!AppState.TrySaveTo(dlg.FileName, out var err))
            {
                Ui.ShowError(err);
                return false;
            }
            AppState.Title = AppState.Character.GetName();
            UpdateTitle();
            ShowSaveNote();
            return true;
        }

        /// <summary>保存后刷新状态栏：显示路径，并附上角色信息档（战网专家/普通登记）的同步结果。</summary>
        private void ShowSaveNote()
        {
            statusText.Text = AppState.PathName;
            if (!string.IsNullOrEmpty(AppState.LastHeroInfoNote))
                statusText.Text = AppState.PathName + "  ·  " + AppState.LastHeroInfoNote;
        }

        private void OnFileSave(object sender, RoutedEventArgs e) => SaveCurrent();

        private void OnFileSaveAs(object sender, RoutedEventArgs e)
        {
            if (AppState.HasTitle)
            {
                if (!GatherAll()) return;
                SaveAs();
            }
        }

        private void OnExit(object sender, RoutedEventArgs e) => Close();

        /// <summary>打开「战网路径配置」窗口；确定后把启用状态提示到状态栏。</summary>
        private void OnNetConfig(object sender, RoutedEventArgs e)
        {
            var dlg = new Dialogs.NetPathDialog { Owner = this };
            if (dlg.ShowDialog() == true)
                statusText.Text = AppSettings.NetModeEnabled
                    ? UiText.NetEnabled
                    : UiText.NetDisabled;
        }

        private void OnAbout(object sender, RoutedEventArgs e)
        {
            Dialogs.DarkMessageBox.Show(
                UiText.AboutText,
                AppState.Meta.SystemMenu(12), MessageBoxButton.OK, MessageBoxImage.Information);
        }
    }
}
