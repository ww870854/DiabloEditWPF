using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using D2Save.Core;

namespace DiabloEdit.App.Dialogs
{
    /// <summary>
    /// 新建物品窗口，对应原 CDlgNewItem：左侧按分类列出全部物品，右侧预览所选物品的图标与占格。
    /// 确定时以所选物品 code 构造一个全新 CD2Item，由调用方放入网格。
    /// </summary>
    public partial class NewItemDialog : Window
    {
        private const int Cell = 32;   // 预览网格每格边长
        private const int Cols = 2;    // 物品栏宽度（格）
        private const int Rows = 4;    // 物品栏高度（格）

        /// <summary>确定时选中物品的构造结果；未选具体物品或取消时为 null。</summary>
        public CD2Item ResultItem { get; private set; }

        public NewItemDialog()
        {
            InitializeComponent();
            LoadText();
            BuildTree();
            LayoutPreview();

            DarkDialogHelper.EnableClip(this, RootBorder);
        }

        private void OnCaptionDrag(object sender, MouseButtonEventArgs e)
            => DarkDialogHelper.OnCaptionDrag(e);

        private void OnClose(object sender, RoutedEventArgs e) => Close();

        private static MetaDatabase Meta => AppState.Meta;

        private void LoadText()
        {
            var i = 0u;
            Title = Meta != null ? Meta.NewItemUI(i++) : "新建物品";
            txtCaption.Text = Title;
            btnOk.Content = Meta != null ? Meta.NewItemUI(i++) : "确定";
            btnCancel.Content = Meta != null ? Meta.NewItemUI(i++) : "取消";
        }

        // ---- 符文/宝石归类（与存档物品库一致：r01~r33 为符文，其余 IsGem 为宝石）----
        private static bool IsRune(CItemMetaData m)
        {
            var c = m.TypeName;
            if (c[0] != (byte)'r' || c[1] < (byte)'0' || c[1] > (byte)'9' || c[2] < (byte)'0' || c[2] > (byte)'9')
                return false;
            var n = (c[1] - (byte)'0') * 10 + (c[2] - (byte)'0');
            return n >= 1 && n <= 33;
        }

        private static bool IsGemLike(CItemMetaData m) => m.IsGem && !IsRune(m);

        private void BuildTree()
        {
            if (Meta == null) return;

            var rune = new TreeViewItem { Header = UiText.Rune, Tag = 0u };
            var gem = new TreeViewItem { Header = UiText.Gem, Tag = 0u };
            treeItems.Items.Add(rune);
            treeItems.Items.Add(gem);

            var idx = 0u;
            foreach (var cat in Meta.ItemCatagories())
            {
                TreeViewItem catNode = null;
                foreach (var m in cat)
                {
                    if (IsRune(m)) rune.Items.Add(Leaf(m));
                    else if (IsGemLike(m)) gem.Items.Add(Leaf(m));
                    else
                    {
                        if (catNode == null)
                        {
                            catNode = new TreeViewItem { Header = Meta.ItemCatagoryName(idx), Tag = 0u };
                            treeItems.Items.Add(catNode);
                        }
                        catNode.Items.Add(Leaf(m));
                    }
                }
                ++idx;
            }
        }

        private TreeViewItem Leaf(CItemMetaData m)
            => new TreeViewItem { Header = Meta.ItemName(m.NameIndex), Tag = m.TypeId };

        private void LayoutPreview()
        {
            var w = Cell * Cols;
            var h = Cell * Rows;
            previewHost.Width = w;
            previewHost.Height = h;
            previewCanvas.Width = w;
            previewCanvas.Height = h;
            previewHost.Background = MakeGridBrush();
        }

        /// <summary>绿色网格（对应原 DrawGrid 的 RGB(0,200,100) 边框）。</summary>
        private static Brush MakeGridBrush()
        {
            var pen = new Pen(new SolidColorBrush(Color.FromRgb(0, 200, 100)), 1);
            var dg = new DrawingGroup();
            var w = (double)Cell * Cols;
            var h = (double)Cell * Rows;
            dg.Children.Add(new GeometryDrawing(null, pen, new RectangleGeometry(new Rect(0, 0, w, h))));
            for (var c = 1; c < Cols; ++c)
                dg.Children.Add(new GeometryDrawing(null, pen,
                    new LineGeometry(new Point(c * Cell, 0), new Point(c * Cell, h))));
            for (var r = 1; r < Rows; ++r)
                dg.Children.Add(new GeometryDrawing(null, pen,
                    new LineGeometry(new Point(0, r * Cell), new Point(w, r * Cell))));
            return new DrawingBrush(dg);
        }

        private void ShowItem(uint id)
        {
            previewCanvas.Children.Clear();
            if (id == 0 || Meta == null) return;
            var meta = Meta.ItemMetaData(id);
            if (meta == null) return;
            var src = IconProvider.Get(meta.PicIndex);
            if (src == null) return;

            var w = ((meta.Range >> 4) & 0xF) * Cell;
            var h = (meta.Range & 0xF) * Cell;
            if (w <= 0) w = Cell;
            if (h <= 0) h = Cell;
            var img = new Image { Source = src, Width = w, Height = h, Stretch = Stretch.Fill };
            Canvas.SetLeft(img, (Cell * Cols - w) / 2.0);
            Canvas.SetTop(img, (Cell * Rows - h) / 2.0);
            previewCanvas.Children.Add(img);
        }

        private uint SelectedId()
        {
            var tvi = treeItems.SelectedItem as TreeViewItem;
            return tvi != null && tvi.Tag is uint u ? u : 0u;
        }

        private void OnTreeSelected(object sender, RoutedPropertyChangedEventArgs<object> e)
        {
            var tvi = e.NewValue as TreeViewItem;
            ShowItem(tvi != null && tvi.Tag is uint u ? u : 0u);
        }

        private void OnTreeDoubleClick(object sender, MouseButtonEventArgs e)
        {
            if (SelectedId() > 0) Accept();
        }

        private void OnOk(object sender, RoutedEventArgs e) => Accept();

        private void Accept()
        {
            var id = SelectedId();
            if (id > 0) ResultItem = new CD2Item(id);
            DialogResult = true;
        }
    }
}
