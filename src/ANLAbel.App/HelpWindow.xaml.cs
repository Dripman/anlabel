using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Media;
using System.Windows.Shapes;

namespace ANLAbel.App;

public partial class HelpWindow : Window
{
    private Dictionary<string, UIElement> _enSections = new();
    private Dictionary<string, UIElement> _viSections = new();
    private bool _isVietnamese = true;
    private string _currentKey = "overview";
    private bool _initialized;

    public HelpWindow()
    {
        InitializeComponent();
        _enSections = BuildSections(false);
        _viSections = BuildSections(true);
        _initialized = true;
        GuideTitle.Text = "📖 使用指南";
        UpdateNavLabels();
        ShowSection("overview");
    }

    private void NavListBox_SelectionChanged(object sender, SelectionChangedEventArgs e)
    {
        if (!_initialized) return;
        if (NavListBox.SelectedItem is ListBoxItem item && item.Tag is string tag)
        {
            _currentKey = tag;
            ShowSection(tag);
        }
    }

    private void LangEn_Checked(object sender, RoutedEventArgs e)
    {
        if (!_initialized) return;
        _isVietnamese = true;
        GuideTitle.Text = "📖 使用指南";
        UpdateNavLabels();
        ShowSection(_currentKey);
    }

    private void LangVi_Checked(object sender, RoutedEventArgs e)
    {
        if (!_initialized) return;
        _isVietnamese = false;
        GuideTitle.Text = "📖 User Guide";
        UpdateNavLabels();
        ShowSection(_currentKey);
    }

    private void UpdateNavLabels()
    {
        var items = NavListBox.Items.OfType<ListBoxItem>().ToArray();
        var vi = _isVietnamese;
        for (var i = 0; i < items.Length; i++)
        {
            items[i].Content = (items[i].Tag?.ToString()) switch
            {
                "overview" => vi ? "🏠 概览" : "🏠 Overview",
                "quickstart" => vi ? "⚡ 快速入门" : "⚡ Quick Start",
                "ribbon" => vi ? "🔧 功能区工具栏" : "🔧 Ribbon Toolbar",
                "canvas" => vi ? "🎨 设计画布" : "🎨 Design Canvas",
                "objects" => vi ? "📦 标签对象" : "📦 Objects",
                "properties" => vi ? "🎛️ 属性面板" : "🎛️ Properties Panel",
                "barcode" => vi ? "📊 条形码与二维码" : "📊 Barcode & QR",
                "binding" => vi ? "🔗 数据绑定" : "🔗 Data Binding",
                "excel" => vi ? "📑 Excel 数据" : "📑 Excel Data",
                "printer" => vi ? "🖨️ 打印设置" : "🖨️ Printing",
                "calibration" => vi ? "🎯 打印校准" : "🎯 Calibration",
                "shortcuts" => vi ? "⌨️ 快捷键" : "⌨️ Keyboard Shortcuts",
                "faq" => vi ? "❓ 常见问题" : "❓ FAQ",
                "about" => vi ? "ℹ️ 关于" : "ℹ️ About",
                _ => items[i].Content?.ToString() ?? ""
            };
        }
    }

    private void ShowSection(string key)
    {
        ContentStack.Children.Clear();
        var sections = _isVietnamese ? _viSections : _enSections;
        if (sections.TryGetValue(key, out var section))
        {
            ContentStack.Children.Add(section);
        }
    }

    // =====================================================================
    //  TEXT HELPERS
    // =====================================================================
    private static SolidColorBrush Hex(string s) => (SolidColorBrush)new BrushConverter().ConvertFromString(s)!;

    private static TextBlock H1(string text) => new()
    {
        Text = text, FontSize = 21, FontWeight = FontWeights.Bold,
        Foreground = Hex("#0F172A"),
        Margin = new Thickness(0, 0, 0, 4)
    };

    private static TextBlock Sub(string text) => new()
    {
        Text = text, FontSize = 13, TextWrapping = TextWrapping.Wrap,
        Foreground = Hex("#64748B"),
        Margin = new Thickness(0, 0, 0, 14)
    };

    private static TextBlock H2(string text) => new()
    {
        Text = text, FontSize = 15, FontWeight = FontWeights.SemiBold,
        Foreground = Hex("#1E40AF"),
        Margin = new Thickness(0, 20, 0, 6)
    };

    private static TextBlock P(string text) => new()
    {
        Text = text, TextWrapping = TextWrapping.Wrap,
        Foreground = Hex("#334155"), LineHeight = 19,
        Margin = new Thickness(0, 0, 0, 7)
    };

    private static TextBlock Key(string text) => new()
    {
        Text = text, FontSize = 12,
        Foreground = Hex("#475569"),
        Margin = new Thickness(16, 0, 0, 4)
    };

    private static Border InfoBox(string text, string color = "#EFF6FF", string border = "#93C5FD", string emoji = "💡")
    {
        var panel = new StackPanel { Orientation = Orientation.Horizontal };
        panel.Children.Add(new TextBlock { Text = emoji, FontSize = 14, Margin = new Thickness(0, 0, 8, 0), VerticalAlignment = VerticalAlignment.Top });
        panel.Children.Add(new TextBlock
        {
            Text = text, TextWrapping = TextWrapping.Wrap, FontSize = 12.5,
            Foreground = Hex("#1E293B"), MaxWidth = 540
        });
        return new Border
        {
            Background = Hex(color), BorderBrush = Hex(border),
            BorderThickness = new Thickness(1), CornerRadius = new CornerRadius(6),
            Padding = new Thickness(11, 9, 11, 9), Margin = new Thickness(0, 8, 0, 8),
            HorizontalAlignment = HorizontalAlignment.Left, Child = panel
        };
    }

    // A numbered step card: blue circle badge + title + body.
    private static Border StepCard(int n, string title, string body)
    {
        var grid = new Grid();
        grid.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
        grid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });

        var badge = new Border
        {
            Width = 30, Height = 30, CornerRadius = new CornerRadius(15),
            Background = Hex("#1464D2"), Margin = new Thickness(0, 0, 13, 0),
            VerticalAlignment = VerticalAlignment.Top,
            Child = new TextBlock
            {
                Text = n.ToString(), Foreground = Brushes.White, FontWeight = FontWeights.Bold,
                FontSize = 14, HorizontalAlignment = HorizontalAlignment.Center, VerticalAlignment = VerticalAlignment.Center
            }
        };
        Grid.SetColumn(badge, 0);

        var txt = new StackPanel();
        txt.Children.Add(new TextBlock
        {
            Text = title, FontWeight = FontWeights.SemiBold, FontSize = 13.5,
            Foreground = Hex("#0F172A"), TextWrapping = TextWrapping.Wrap, Margin = new Thickness(0, 4, 0, 3)
        });
        if (!string.IsNullOrEmpty(body))
            txt.Children.Add(new TextBlock { Text = body, TextWrapping = TextWrapping.Wrap, Foreground = Hex("#334155"), FontSize = 12.5, LineHeight = 18 });
        Grid.SetColumn(txt, 1);

        grid.Children.Add(badge);
        grid.Children.Add(txt);

        return new Border
        {
            Child = grid, Background = Hex("#F8FAFC"), BorderBrush = Hex("#E2E8F0"),
            BorderThickness = new Thickness(1), CornerRadius = new CornerRadius(9),
            Padding = new Thickness(13, 10, 13, 11), Margin = new Thickness(0, 0, 0, 8)
        };
    }

    // Wraps a drawn illustration with a small italic caption underneath.
    private static StackPanel Figure(UIElement fig, string caption)
    {
        var sp = new StackPanel { Margin = new Thickness(0, 8, 0, 16), HorizontalAlignment = HorizontalAlignment.Left };
        var frame = new Border
        {
            Background = Hex("#FFFFFF"), BorderBrush = Hex("#CBD5E1"),
            BorderThickness = new Thickness(1), CornerRadius = new CornerRadius(8),
            Padding = new Thickness(14), Child = fig,
            HorizontalAlignment = HorizontalAlignment.Left,
            Effect = new System.Windows.Media.Effects.DropShadowEffect { BlurRadius = 14, ShadowDepth = 2, Opacity = 0.10, Color = Color.FromRgb(0x33, 0x41, 0x55) }
        };
        sp.Children.Add(frame);
        sp.Children.Add(new TextBlock
        {
            Text = "🖼  " + caption, FontSize = 11.5, FontStyle = FontStyles.Italic,
            Foreground = Hex("#64748B"), Margin = new Thickness(2, 7, 0, 0),
            TextWrapping = TextWrapping.Wrap, MaxWidth = 560
        });
        return sp;
    }

    // =====================================================================
    //  ILLUSTRATION BUILDERS (drawn with WPF primitives — no image files)
    // =====================================================================

    private static Border Zone(string label, string sub, string bg, string fg, double? height = null)
    {
        var sp = new StackPanel { HorizontalAlignment = HorizontalAlignment.Center, VerticalAlignment = VerticalAlignment.Center };
        sp.Children.Add(new TextBlock { Text = label, FontWeight = FontWeights.SemiBold, FontSize = 12, Foreground = Hex(fg), HorizontalAlignment = HorizontalAlignment.Center, TextAlignment = TextAlignment.Center });
        if (!string.IsNullOrEmpty(sub))
            sp.Children.Add(new TextBlock { Text = sub, FontSize = 10, Foreground = Hex(fg), Opacity = 0.85, HorizontalAlignment = HorizontalAlignment.Center, TextAlignment = TextAlignment.Center, TextWrapping = TextWrapping.Wrap });
        var b = new Border
        {
            Background = Hex(bg), BorderBrush = Hex("#94A3B8"), BorderThickness = new Thickness(1),
            CornerRadius = new CornerRadius(5), Margin = new Thickness(3), Child = sp
        };
        if (height.HasValue) b.Height = height.Value;
        return b;
    }

    // Whole-app wireframe: title bar, ribbon, toolbox / canvas / properties, status bar.
    private static UIElement FigAppLayout(bool vi)
    {
        var root = new Grid { Width = 540, Height = 330 };
        root.RowDefinitions.Add(new RowDefinition { Height = new GridLength(26) });
        root.RowDefinitions.Add(new RowDefinition { Height = new GridLength(48) });
        root.RowDefinitions.Add(new RowDefinition { Height = new GridLength(1, GridUnitType.Star) });
        root.RowDefinitions.Add(new RowDefinition { Height = new GridLength(22) });

        var title = Zone(vi ? "① 标题栏 — 打印机名称与纸张尺寸" : "① Title bar — printer name & paper size", "", "#0D237A", "#FFFFFF");
        Grid.SetRow(title, 0); root.Children.Add(title);

        var ribbon = Zone(vi ? "② 功能区工具栏 — 模板 · 数据 · 打印 · 工作区 · 帮助" : "② Ribbon — File · Edit · Data · Printer · View · Zoom · Help", "", "#EAF3FF", "#0F4EA8");
        Grid.SetRow(ribbon, 1); root.Children.Add(ribbon);

        var mid = new Grid();
        mid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(150) });
        mid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
        mid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(140) });

        var toolbox = Zone(vi ? "③ 工具箱" : "③ Toolbox", vi ? "插入对象 + 数据源" : "Tools + Data sources", "#F8FAFC", "#334155");
        Grid.SetColumn(toolbox, 0); mid.Children.Add(toolbox);

        var canvas = Zone(vi ? "④ 设计画布 (Canvas)" : "④ Design Canvas", vi ? "带毫米标尺的标签绘制区" : "Where you draw the label, with mm rulers", "#FFFFFF", "#0F172A");
        Grid.SetColumn(canvas, 1); mid.Children.Add(canvas);

        var props = Zone(vi ? "⑤ 属性面板" : "⑤ Properties", vi ? "编辑所选对象" : "Edit selected object", "#F8FAFC", "#334155");
        Grid.SetColumn(props, 2); mid.Children.Add(props);

        Grid.SetRow(mid, 2); root.Children.Add(mid);

        var status = Zone(vi ? "⑥ 状态栏 — 状态提示与缩放滑块" : "⑥ Status bar — messages & Zoom slider", "", "#F1F5F9", "#64748B");
        Grid.SetRow(status, 3); root.Children.Add(status);

        return root;
    }

    // Mock of a single ribbon button (icon glyph + 2 lines).
    private static Border RibbonBtn(string glyph, string l1, string l2, string glyphColor = "#1464D2")
    {
        var sp = new StackPanel { HorizontalAlignment = HorizontalAlignment.Center };
        sp.Children.Add(new TextBlock { Text = glyph, FontSize = 18, HorizontalAlignment = HorizontalAlignment.Center, Foreground = Hex(glyphColor), Margin = new Thickness(0, 0, 0, 1) });
        sp.Children.Add(new TextBlock { Text = l1, FontSize = 10, HorizontalAlignment = HorizontalAlignment.Center, Foreground = Hex("#334155") });
        if (!string.IsNullOrEmpty(l2))
            sp.Children.Add(new TextBlock { Text = l2, FontSize = 9, HorizontalAlignment = HorizontalAlignment.Center, Foreground = Hex("#94A3B8") });
        return new Border { Width = 56, Height = 52, Background = Hex("#FFFFFF"), BorderBrush = Hex("#E2E8F0"), BorderThickness = new Thickness(1), CornerRadius = new CornerRadius(5), Margin = new Thickness(2, 0, 2, 0), Child = sp };
    }

    private static Border RibbonGroup(string name, params Border[] buttons)
    {
        var row = new StackPanel { Orientation = Orientation.Horizontal };
        foreach (var b in buttons) row.Children.Add(b);
        var outer = new StackPanel { Margin = new Thickness(4, 0, 4, 0) };
        outer.Children.Add(row);
        outer.Children.Add(new TextBlock { Text = name, FontSize = 9, Foreground = Hex("#94A3B8"), HorizontalAlignment = HorizontalAlignment.Center, Margin = new Thickness(0, 2, 0, 0) });
        return new Border { Child = outer };
    }

    private static UIElement FigRibbon(bool vi)
    {
        var row = new StackPanel { Orientation = Orientation.Horizontal };
        void Divider() => row.Children.Add(new Border { Width = 1, Background = Hex("#E5EAF1"), Margin = new Thickness(6, 4, 6, 4) });

        row.Children.Add(RibbonGroup("File",
            RibbonBtn("🗎", "New", "Ctrl+N"), RibbonBtn("📂", "Open", "Ctrl+O"), RibbonBtn("💾", "Save", "Ctrl+S")));
        Divider();
        row.Children.Add(RibbonGroup("Edit",
            RibbonBtn("↶", "Undo", "Ctrl+Z"), RibbonBtn("↷", "Redo", "Ctrl+Y")));
        Divider();
        row.Children.Add(RibbonGroup("Data",
            RibbonBtn("📊", "Import", "Excel", "#1A7F37"), RibbonBtn("↻", "Update", "Excel", "#1A7F37")));
        Divider();
        row.Children.Add(RibbonGroup("Printer",
            RibbonBtn("🖨", "Printer", "Setup"), RibbonBtn("🔍", "Preview", "Ctrl+P"),
            RibbonBtn("▶", "Print", "Current"), RibbonBtn("⏩", "Print", "All Rows")));
        Divider();
        row.Children.Add(RibbonGroup("Help", RibbonBtn("?", "Help", "F1", "#2563EB")));

        var sv = new ScrollViewer { HorizontalScrollBarVisibility = ScrollBarVisibility.Auto, VerticalScrollBarVisibility = ScrollBarVisibility.Disabled, Content = row, MaxWidth = 560 };
        return sv;
    }

    // Toolbox 2×3 tool grid.
    private static Border ToolTile(string glyph, string name)
    {
        var sp = new StackPanel { HorizontalAlignment = HorizontalAlignment.Center, VerticalAlignment = VerticalAlignment.Center };
        sp.Children.Add(new TextBlock { Text = glyph, FontSize = 20, HorizontalAlignment = HorizontalAlignment.Center, Foreground = Hex("#1464D2") });
        sp.Children.Add(new TextBlock { Text = name, FontSize = 11, HorizontalAlignment = HorizontalAlignment.Center, Foreground = Hex("#334155") });
        return new Border { Width = 96, Height = 58, Background = Hex("#FFFFFF"), BorderBrush = Hex("#DFE8F2"), BorderThickness = new Thickness(1), CornerRadius = new CornerRadius(6), Margin = new Thickness(4), Child = sp };
    }

    private static UIElement FigToolbox(bool vi)
    {
        var grid = new UniformGrid { Columns = 2, Rows = 3, Width = 230 };
        grid.Children.Add(ToolTile("T", vi ? "Static Text" : "Static Text"));
        grid.Children.Add(ToolTile("🔤", "Text Box"));
        grid.Children.Add(ToolTile("|||", "Barcode"));
        grid.Children.Add(ToolTile("╱", "Line"));
        grid.Children.Add(ToolTile("▭", "Rectangle"));
        grid.Children.Add(ToolTile("◯", "Ellipse"));
        return grid;
    }

    // Canvas with rulers, a label sheet, and a selected object with handles.
    private static UIElement FigCanvas(bool vi)
    {
        var root = new Grid { Width = 420, Height = 250, Background = Hex("#EEF2F6") };
        root.RowDefinitions.Add(new RowDefinition { Height = new GridLength(20) });
        root.RowDefinitions.Add(new RowDefinition { Height = new GridLength(1, GridUnitType.Star) });
        root.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(28) });
        root.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });

        var corner = new Border { Background = Hex("#F8FAFC"), BorderBrush = Hex("#D9E2EC"), BorderThickness = new Thickness(0, 0, 1, 1), Child = new TextBlock { Text = "mm", FontSize = 9, Foreground = Hex("#94A3B8"), HorizontalAlignment = HorizontalAlignment.Center, VerticalAlignment = VerticalAlignment.Center } };
        Grid.SetRow(corner, 0); Grid.SetColumn(corner, 0); root.Children.Add(corner);

        Border Ruler(bool horizontal)
        {
            var b = new Border { Background = Hex("#F8FAFC"), BorderBrush = Hex("#D9E2EC"), BorderThickness = horizontal ? new Thickness(0, 0, 0, 1) : new Thickness(0, 0, 1, 0) };
            var ticks = new StackPanel { Orientation = horizontal ? Orientation.Horizontal : Orientation.Vertical, Margin = new Thickness(4, 2, 0, 0) };
            for (int i = 0; i <= 8; i++)
            {
                var t = new TextBlock { Text = (i * 5).ToString(), FontSize = 8, Foreground = Hex("#94A3B8") };
                t.Margin = horizontal ? new Thickness(0, 0, 32, 0) : new Thickness(0, 0, 0, 18);
                ticks.Children.Add(t);
            }
            b.Child = ticks;
            return b;
        }
        var hr = Ruler(true); Grid.SetRow(hr, 0); Grid.SetColumn(hr, 1); root.Children.Add(hr);
        var vr = Ruler(false); Grid.SetRow(vr, 1); Grid.SetColumn(vr, 0); root.Children.Add(vr);

        // The label sheet
        var sheet = new Border
        {
            Background = Hex("#FFFFFF"), BorderBrush = Hex("#94A3B8"), BorderThickness = new Thickness(1),
            Width = 300, Height = 160, HorizontalAlignment = HorizontalAlignment.Center, VerticalAlignment = VerticalAlignment.Center,
            Effect = new System.Windows.Media.Effects.DropShadowEffect { BlurRadius = 12, ShadowDepth = 3, Opacity = 0.18, Color = Color.FromRgb(0x33, 0x41, 0x55) }
        };
        var inner = new Canvas();
        // a sample text object
        inner.Children.Add(new TextBlock { Text = "PRODUCT NAME", FontWeight = FontWeights.Bold, FontSize = 13, Foreground = Hex("#0F172A") });
        Canvas.SetLeft(inner.Children[0], 18); Canvas.SetTop(inner.Children[0], 16);
        // barcode bars
        var bars = MakeBars(110, 36);
        inner.Children.Add(bars); Canvas.SetLeft(bars, 18); Canvas.SetTop(bars, 60);

        // a "selected" object with dashed border + handles
        var selected = new Border { Width = 96, Height = 30, BorderBrush = Hex("#1464D2"), BorderThickness = new Thickness(1.5), Background = Hex("#EAF3FF") };
        selected.Child = new TextBlock { Text = "12.50 ₫", FontWeight = FontWeights.SemiBold, Foreground = Hex("#0F4EA8"), HorizontalAlignment = HorizontalAlignment.Center, VerticalAlignment = VerticalAlignment.Center };
        inner.Children.Add(selected); Canvas.SetLeft(selected, 180); Canvas.SetTop(selected, 110);
        foreach (var (hx, hy) in new[] { (180.0, 110.0), (276.0, 110.0), (180.0, 140.0), (276.0, 140.0) })
        {
            var handle = new Rectangle { Width = 7, Height = 7, Fill = Brushes.White, Stroke = Hex("#1464D2"), StrokeThickness = 1.5 };
            inner.Children.Add(handle); Canvas.SetLeft(handle, hx - 3.5); Canvas.SetTop(handle, hy - 3.5);
        }
        sheet.Child = inner;
        Grid.SetRow(sheet, 1); Grid.SetColumn(sheet, 1); root.Children.Add(sheet);

        return root;
    }

    // Draw a fake 1D barcode of the given size.
    private static FrameworkElement MakeBars(double width, double height)
    {
        var panel = new StackPanel { Orientation = Orientation.Horizontal, Height = height };
        int[] pattern = { 2, 1, 3, 1, 1, 2, 1, 4, 1, 2, 3, 1, 1, 2, 4, 1, 2, 1, 3, 2, 1, 2, 3, 1, 2, 1, 4, 1, 1, 2 };
        bool black = true;
        double scale = width / pattern.Sum();
        foreach (var w in pattern)
        {
            panel.Children.Add(new Rectangle { Width = w * scale, Height = height, Fill = black ? Brushes.Black : Brushes.White });
            black = !black;
        }
        return panel;
    }

    private static UIElement FigBarcode()
    {
        var sp = new StackPanel { HorizontalAlignment = HorizontalAlignment.Center };
        sp.Children.Add(MakeBars(220, 70));
        sp.Children.Add(new TextBlock { Text = "8 935049 501280", FontFamily = new FontFamily("Consolas"), FontSize = 14, HorizontalAlignment = HorizontalAlignment.Center, Margin = new Thickness(0, 4, 0, 0), Foreground = Hex("#0F172A") });
        return sp;
    }

    // Draw a fake QR code grid.
    private static UIElement FigQr()
    {
        const int n = 15;
        var grid = new UniformGrid { Rows = n, Columns = n, Width = 150, Height = 150, HorizontalAlignment = HorizontalAlignment.Center };
        bool Finder(int r, int c) // 7×7 finder pattern
        {
            if (r == 0 || r == 6 || c == 0 || c == 6) return true;
            if (r >= 2 && r <= 4 && c >= 2 && c <= 4) return true;
            return false;
        }
        for (int r = 0; r < n; r++)
        {
            for (int c = 0; c < n; c++)
            {
                bool on;
                if (r < 7 && c < 7) on = Finder(r, c);
                else if (r < 7 && c >= n - 7) on = Finder(r, c - (n - 7));
                else if (r >= n - 7 && c < 7) on = Finder(r - (n - 7), c);
                else on = ((r * 3 + c * 5 + r * c) % 3 == 0);
                grid.Children.Add(new Border { Background = on ? Brushes.Black : Brushes.White });
            }
        }
        return new Border { Background = Brushes.White, Padding = new Thickness(6), Child = grid, HorizontalAlignment = HorizontalAlignment.Center };
    }

    // Object-type gallery: small visual of each shape.
    private static UIElement FigObjectGallery(bool vi)
    {
        var wrap = new WrapPanel { Width = 540 };
        Border Cell(UIElement visual, string name, string note)
        {
            var sp = new StackPanel { Width = 160, Margin = new Thickness(6) };
            var box = new Border { Height = 64, Background = Hex("#FFFFFF"), BorderBrush = Hex("#E2E8F0"), BorderThickness = new Thickness(1), CornerRadius = new CornerRadius(6), Child = visual };
            sp.Children.Add(box);
            sp.Children.Add(new TextBlock { Text = name, FontWeight = FontWeights.SemiBold, FontSize = 12, Foreground = Hex("#0F172A"), Margin = new Thickness(2, 5, 0, 1) });
            sp.Children.Add(new TextBlock { Text = note, FontSize = 11, Foreground = Hex("#64748B"), TextWrapping = TextWrapping.Wrap });
            return new Border { Child = sp };
        }
        UIElement Center(UIElement e) { e.SetValue(FrameworkElement.HorizontalAlignmentProperty, HorizontalAlignment.Center); e.SetValue(FrameworkElement.VerticalAlignmentProperty, VerticalAlignment.Center); return e; }

        wrap.Children.Add(Cell(Center(new TextBlock { Text = "Hello", FontWeight = FontWeights.Bold, FontSize = 18, Foreground = Hex("#0F172A") }), vi ? "静态文本" : "Static Text", vi ? "固定文字，保持不变" : "Fixed text, never changes"));
        wrap.Children.Add(Cell(Center(new TextBlock { Text = "{Field}", FontSize = 16, Foreground = Hex("#0F4EA8") }), vi ? "文本框" : "Text Box", vi ? "从 Excel 读取动态文字" : "Text fed from Excel"));
        wrap.Children.Add(Cell(Center(MakeBars(110, 38)), vi ? "条形码" : "Barcode", vi ? "一维 / 二维条码" : "1D / 2D barcode"));
        wrap.Children.Add(Cell(Center(new Rectangle { Width = 110, Height = 2, Fill = Hex("#0F172A") }), vi ? "直线" : "Line", vi ? "分隔线" : "Divider line"));
        wrap.Children.Add(Cell(Center(new Rectangle { Width = 100, Height = 36, Stroke = Hex("#0F172A"), StrokeThickness = 1.5 }), vi ? "矩形" : "Rectangle", vi ? "边框 / 矩形框" : "Border / frame"));
        wrap.Children.Add(Cell(Center(new Ellipse { Width = 56, Height = 38, Stroke = Hex("#0F172A"), StrokeThickness = 1.5 }), vi ? "椭圆" : "Ellipse", vi ? "圆形 / 椭圆" : "Circle / ellipse"));
        return wrap;
    }

    // Data binding flow: Excel column → arrow → label field.
    private static UIElement FigBindingFlow(bool vi)
    {
        var row = new StackPanel { Orientation = Orientation.Horizontal, VerticalAlignment = VerticalAlignment.Center };

        var excel = new StackPanel();
        excel.Children.Add(new TextBlock { Text = vi ? "Excel 列 \"Price\"" : "Excel column \"Price\"", FontSize = 11, Foreground = Hex("#1A7F37"), FontWeight = FontWeights.SemiBold, Margin = new Thickness(0, 0, 0, 3) });
        foreach (var v in new[] { "12.50", "8.00", "25.90" })
            excel.Children.Add(new Border { Background = Hex("#F0FDF4"), BorderBrush = Hex("#86EFAC"), BorderThickness = new Thickness(1), Padding = new Thickness(10, 4, 10, 4), Margin = new Thickness(0, 0, 0, 2), Child = new TextBlock { Text = v, FontFamily = new FontFamily("Consolas") } });
        row.Children.Add(new Border { Child = excel });

        var arrowSp = new StackPanel { VerticalAlignment = VerticalAlignment.Center, Margin = new Thickness(16, 0, 16, 0), HorizontalAlignment = HorizontalAlignment.Center };
        arrowSp.Children.Add(new TextBlock { Text = vi ? "绑定" : "Bind", FontSize = 10, Foreground = Hex("#64748B"), HorizontalAlignment = HorizontalAlignment.Center });
        arrowSp.Children.Add(new TextBlock { Text = "➜", FontSize = 30, Foreground = Hex("#1464D2"), HorizontalAlignment = HorizontalAlignment.Center });
        arrowSp.Children.Add(new TextBlock { Text = "Source = Excel Field", FontSize = 9, Foreground = Hex("#94A3B8") });
        row.Children.Add(arrowSp);

        var labelBox = new Border
        {
            Background = Hex("#FFFFFF"), BorderBrush = Hex("#1464D2"), BorderThickness = new Thickness(1.5), CornerRadius = new CornerRadius(6),
            Width = 150, Height = 96, VerticalAlignment = VerticalAlignment.Center
        };
        var lbl = new StackPanel { HorizontalAlignment = HorizontalAlignment.Center, VerticalAlignment = VerticalAlignment.Center };
        lbl.Children.Add(new TextBlock { Text = vi ? "打印标签" : "Printed label", FontSize = 10, Foreground = Hex("#64748B") });
        lbl.Children.Add(new TextBlock { Text = "12.50 ₫", FontSize = 20, FontWeight = FontWeights.Bold, Foreground = Hex("#0F172A"), HorizontalAlignment = HorizontalAlignment.Center });
        labelBox.Child = lbl;
        row.Children.Add(labelBox);

        return row;
    }

    // Mock Excel data grid.
    private static UIElement FigDataGrid(bool vi)
    {
        var grid = new Grid { Width = 420 };
        string[] headers = { "Name", "Price", "SKU", vi ? "Copies" : "Copies" };
        string[,] data = { { "Milk 1L", "12.50", "8935049501280", "1 ▲▼" }, { "Bread", "8.00", "8935049512345", "2 ▲▼" }, { "Eggs ×10", "25.90", "8935049599887", "1 ▲▼" } };
        for (int c = 0; c < headers.Length; c++) grid.ColumnDefinitions.Add(new ColumnDefinition());
        grid.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });
        for (int r = 0; r < data.GetLength(0); r++) grid.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });

        for (int c = 0; c < headers.Length; c++)
        {
            var h = new Border { Background = Hex("#EAF3FF"), BorderBrush = Hex("#CBD5E1"), BorderThickness = new Thickness(0.5), Padding = new Thickness(8, 5, 8, 5), Child = new TextBlock { Text = headers[c], FontWeight = FontWeights.SemiBold, FontSize = 11, Foreground = Hex("#0F4EA8") } };
            Grid.SetRow(h, 0); Grid.SetColumn(h, c); grid.Children.Add(h);
        }
        for (int r = 0; r < data.GetLength(0); r++)
        {
            for (int c = 0; c < headers.Length; c++)
            {
                var cell = new Border { Background = r % 2 == 0 ? Hex("#FFFFFF") : Hex("#F8FAFC"), BorderBrush = Hex("#E5EDF5"), BorderThickness = new Thickness(0.5), Padding = new Thickness(8, 4, 8, 4), Child = new TextBlock { Text = data[r, c], FontSize = 11, Foreground = c == headers.Length - 1 ? Hex("#1464D2") : Hex("#334155") } };
                Grid.SetRow(cell, r + 1); Grid.SetColumn(cell, c); grid.Children.Add(cell);
            }
        }
        return grid;
    }

    // Print preview layout: preview left, settings right, data table bottom.
    private static UIElement FigPrintPreview(bool vi)
    {
        var root = new Grid { Width = 480, Height = 270 };
        root.RowDefinitions.Add(new RowDefinition { Height = new GridLength(1, GridUnitType.Star) });
        root.RowDefinitions.Add(new RowDefinition { Height = new GridLength(70) });
        root.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
        root.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(150) });

        var previewArea = new Border { Background = Hex("#EEF2F6"), BorderBrush = Hex("#D9E2EC"), BorderThickness = new Thickness(1), Margin = new Thickness(2) };
        var label = new Border { Background = Brushes.White, Width = 180, Height = 110, BorderBrush = Hex("#94A3B8"), BorderThickness = new Thickness(1), HorizontalAlignment = HorizontalAlignment.Center, VerticalAlignment = VerticalAlignment.Center, Effect = new System.Windows.Media.Effects.DropShadowEffect { BlurRadius = 10, ShadowDepth = 2, Opacity = 0.15 } };
        var ls = new StackPanel { HorizontalAlignment = HorizontalAlignment.Center, VerticalAlignment = VerticalAlignment.Center };
        ls.Children.Add(new TextBlock { Text = "Milk 1L", FontWeight = FontWeights.Bold, FontSize = 13, HorizontalAlignment = HorizontalAlignment.Center });
        ls.Children.Add(MakeBars(120, 30));
        ls.Children.Add(new TextBlock { Text = "8935049501280", FontFamily = new FontFamily("Consolas"), FontSize = 9, HorizontalAlignment = HorizontalAlignment.Center });
        label.Child = ls;
        previewArea.Child = label;
        Grid.SetRow(previewArea, 0); Grid.SetColumn(previewArea, 0); root.Children.Add(previewArea);

        var settings = new Border { Background = Hex("#F8FAFC"), BorderBrush = Hex("#D9E2EC"), BorderThickness = new Thickness(1), Margin = new Thickness(2), Padding = new Thickness(8) };
        var ss = new StackPanel();
        ss.Children.Add(new TextBlock { Text = vi ? "⚙ 打印设置" : "⚙ Print settings", FontWeight = FontWeights.SemiBold, FontSize = 11, Foreground = Hex("#0F4EA8"), Margin = new Thickness(0, 0, 0, 6) });
        foreach (var t in new[] { vi ? "○ 仅当前行" : "○ Current row only", vi ? "● 全部行" : "● All rows", vi ? "▸ 打印校准" : "▸ Calibration", vi ? "▸ 标签设置" : "▸ Label setup" })
            ss.Children.Add(new TextBlock { Text = t, FontSize = 11, Foreground = Hex("#334155"), Margin = new Thickness(0, 0, 0, 4) });
        settings.Child = ss;
        Grid.SetRow(settings, 0); Grid.SetColumn(settings, 1); root.Children.Add(settings);

        var bottom = new Border { Background = Hex("#FFFFFF"), BorderBrush = Hex("#D9E2EC"), BorderThickness = new Thickness(1), Margin = new Thickness(2) };
        var bs = new StackPanel { Margin = new Thickness(6) };
        bs.Children.Add(new TextBlock { Text = vi ? "📑 Excel 数据表 — “份数”列可设置每行打印张数" : "📑 Excel data table — \"Copies\" column sets prints per row", FontSize = 10.5, Foreground = Hex("#64748B"), Margin = new Thickness(0, 0, 0, 4) });
        bs.Children.Add(FigDataGrid(vi));
        bottom.Child = bs;
        Grid.SetRow(bottom, 1); Grid.SetColumn(bottom, 0); Grid.SetColumnSpan(bottom, 2); root.Children.Add(bottom);

        return root;
    }

    // Calibration diagram: design position vs printed position with offset arrows.
    private static UIElement FigCalibration(bool vi)
    {
        var canvas = new Canvas { Width = 360, Height = 180, Background = Hex("#FAFCFF") };
        // Designed position (blue dashed)
        var designed = new Rectangle { Width = 120, Height = 64, Stroke = Hex("#1464D2"), StrokeThickness = 1.5, StrokeDashArray = new DoubleCollection { 3, 2 } };
        canvas.Children.Add(designed); Canvas.SetLeft(designed, 60); Canvas.SetTop(designed, 50);
        var dlbl = new TextBlock { Text = vi ? "设计位置" : "Designed", FontSize = 10, Foreground = Hex("#1464D2") };
        canvas.Children.Add(dlbl); Canvas.SetLeft(dlbl, 60); Canvas.SetTop(dlbl, 34);

        // Printed position (red solid), shifted right+down
        var printed = new Rectangle { Width = 120, Height = 64, Stroke = Hex("#EF4444"), StrokeThickness = 1.5 };
        canvas.Children.Add(printed); Canvas.SetLeft(printed, 96); Canvas.SetTop(printed, 78);
        var plbl = new TextBlock { Text = vi ? "实际打印位置（偏移）" : "Printed (drifted)", FontSize = 10, Foreground = Hex("#EF4444") };
        canvas.Children.Add(plbl); Canvas.SetLeft(plbl, 150); Canvas.SetTop(plbl, 146);

        // Offset arrow
        var arrow = new Line { X1 = 120, Y1 = 82, X2 = 156, Y2 = 110, Stroke = Hex("#64748B"), StrokeThickness = 1.5 };
        canvas.Children.Add(arrow);
        var off = new TextBlock { Text = vi ? "Offset X / Y" : "Offset X / Y", FontSize = 10, FontWeight = FontWeights.SemiBold, Foreground = Hex("#64748B") };
        canvas.Children.Add(off); Canvas.SetLeft(off, 200); Canvas.SetTop(off, 80);

        return canvas;
    }

    // A pressable keyboard key cap.
    private static Border KeyCap(string t) => new()
    {
        Background = Hex("#FFFFFF"), BorderBrush = Hex("#94A3B8"), BorderThickness = new Thickness(1, 1, 1, 2.5),
        CornerRadius = new CornerRadius(5), Padding = new Thickness(9, 3, 9, 4), Margin = new Thickness(0, 0, 5, 6),
        Child = new TextBlock { Text = t, FontSize = 12, FontWeight = FontWeights.SemiBold, Foreground = Hex("#334155") }
    };

    private static UIElement ShortcutRow(string combo, string desc)
    {
        var sp = new StackPanel { Orientation = Orientation.Horizontal, Margin = new Thickness(0, 0, 0, 4) };
        var keys = combo.Split('+');
        for (int i = 0; i < keys.Length; i++)
        {
            sp.Children.Add(KeyCap(keys[i].Trim()));
            if (i < keys.Length - 1)
                sp.Children.Add(new TextBlock { Text = "+", Margin = new Thickness(0, 0, 5, 6), VerticalAlignment = VerticalAlignment.Bottom, Foreground = Hex("#94A3B8") });
        }
        sp.Children.Add(new TextBlock { Text = "—  " + desc, VerticalAlignment = VerticalAlignment.Center, Margin = new Thickness(6, 0, 0, 6), Foreground = Hex("#334155") });
        return sp;
    }

    // FAQ accordion-style item.
    private static UIElement FaqItem(string q, string a)
    {
        var sp = new StackPanel { Margin = new Thickness(0, 0, 0, 10) };
        sp.Children.Add(new TextBlock { Text = "❓ " + q, FontWeight = FontWeights.SemiBold, FontSize = 13, Foreground = Hex("#0F172A"), TextWrapping = TextWrapping.Wrap, Margin = new Thickness(0, 0, 0, 3) });
        sp.Children.Add(new TextBlock { Text = a, FontSize = 12.5, Foreground = Hex("#334155"), TextWrapping = TextWrapping.Wrap, LineHeight = 18, Margin = new Thickness(16, 0, 0, 0) });
        return new Border { Background = Hex("#F8FAFC"), BorderBrush = Hex("#E2E8F0"), BorderThickness = new Thickness(1), CornerRadius = new CornerRadius(8), Padding = new Thickness(12, 10, 12, 11), Margin = new Thickness(0, 0, 0, 8), Child = sp };
    }

    private static Border LicenseBox(string title, string licenseText)
    {
        var inner = new StackPanel();
        inner.Children.Add(new TextBlock { Text = title, FontWeight = FontWeights.SemiBold, FontSize = 12, Foreground = Hex("#1E40AF"), Margin = new Thickness(0, 0, 0, 4) });
        inner.Children.Add(new TextBlock { Text = licenseText, FontFamily = new FontFamily("Consolas, Courier New"), FontSize = 11, TextWrapping = TextWrapping.Wrap, Foreground = Hex("#334155") });
        return new Border
        {
            Background = Hex("#F8FAFC"), BorderBrush = Hex("#CBD5E1"), BorderThickness = new Thickness(1),
            CornerRadius = new CornerRadius(5), Padding = new Thickness(10, 8, 10, 8), Margin = new Thickness(0, 6, 0, 6), Child = inner
        };
    }

    // =====================================================================
    //  BILINGUAL SECTION BUILDER
    // =====================================================================
    private Dictionary<string, UIElement> BuildSections(bool vi)
    {
        var d = new Dictionary<string, UIElement>();

        // ---------- OVERVIEW ----------
        var s = new StackPanel();
        s.Children.Add(H1(vi ? "欢迎使用 ANLAbel 👋" : "Welcome to ANLAbel 👋"));
        s.Children.Add(Sub(vi
            ? "ANLAbel 是一款专业的工业标签设计与打印软件。您可以通过拖拽绘制标签、关联 Excel 数据，然后批量打印到任意 Windows 打印机。本指南专为新手编写，按顺序阅读即可快速上手。"
            : "ANLAbel is a professional label design and printing app. You draw a label by dragging objects, feed it data from Excel, then print in bulk to any Windows printer. This guide is written for absolute beginners — read top to bottom and you'll be productive."));
        s.Children.Add(InfoBox(vi
            ? "提示：可在左上角切换 简体中文 / English。随时按 F1 可重新打开本使用指南。"
            : "Tip: Switch English / 简体中文 at the top-left. Press F1 anytime to reopen this guide."));
        s.Children.Add(H2(vi ? "工作区界面概览" : "The workspace at a glance"));
        s.Children.Add(P(vi ? "主窗口分为 6 个区域。记住下面这张示意图，后续章节将引用这些区域：" : "The main window has 6 areas. Memorize this map — the rest of the guide refers to them:"));
        s.Children.Add(Figure(FigAppLayout(vi), vi ? "ANLAbel 主窗口的 6 个区域示意图。" : "The 6 areas of the ANLAbel window."));
        s.Children.Add(H2(vi ? "ANLAbel 可以做什么？" : "What ANLAbel can do"));
        s.Children.Add(P(vi ? "• 通过拖拽文本、条形码、直线与图形直观地设计标签。" : "• Design labels visually by dragging text, barcodes, lines and shapes."));
        s.Children.Add(P(vi ? "• 支持一维条码（Code 128、EAN-13、UPC-A、Code 39、ITF-14 等）与二维码（QR Code、Data Matrix）。" : "• 1D barcodes (Code 128, EAN-13, UPC-A, Code 39, ITF-14…) and 2D (QR Code, DataMatrix)."));
        s.Children.Add(P(vi ? "• 将标签上的对象绑定到 Excel 列 — 每行数据打印为一张独立标签。" : "• Bind label fields to Excel columns — print one different label per row."));
        s.Children.Add(P(vi ? "• 支持打印当前行或全部行，并可为每一行单独设置打印份数。" : "• Print the current row or all rows, with a per-row copy count."));
        s.Children.Add(P(vi ? "• 支持打印校准（Calibration），确保实际出纸位置与屏幕设计精确对齐。" : "• Calibrate so the print matches the on-screen design exactly."));
        d["overview"] = s;

        // ---------- QUICK START ----------
        var qs = new StackPanel();
        qs.Children.Add(H1(vi ? "⚡ 5 步快速上手" : "⚡ Get started in 5 steps"));
        qs.Children.Add(Sub(vi ? "按顺序完成以下 5 个步骤，即可打印出您的第一张标签。" : "Follow these 5 cards in order and you'll print your first label."));
        qs.Children.Add(StepCard(1, vi ? "新建或打开模板" : "Create or open a template",
            vi ? "点击“新建”(Ctrl+N) 创建空白标签，或点击“打开”(Ctrl+O) 打开已有的 .anlabel 文件。新建时可设置标签尺寸（宽 × 高，单位 mm）。" : "Click New (Ctrl+N) for a blank label, or Open (Ctrl+O) for an existing .anlabel file. When creating, choose the label size (width × height in mm)."));
        qs.Children.Add(StepCard(2, vi ? "选择打印机与标签尺寸" : "Pick the printer & label size",
            vi ? "点击“打印机设置”，选择打印机、标签尺寸与 DPI 分辨率。所选打印机名称与纸张尺寸会显示在顶部标题栏。" : "Click Printer Setup, choose your printer, label size and DPI. The printer name and paper size appear on the title bar."));
        qs.Children.Add(StepCard(3, vi ? "绘制标签" : "Design the label",
            vi ? "在左侧工具箱中点击所需工具（文本框、条形码等），在画布上拖拽放置对象；选中对象后可在右侧属性面板中调整。" : "In the Toolbox (left), click a tool (Text Box, Barcode…). The cursor becomes a crosshair — click-drag on the canvas to place it. Select it to edit in the Properties panel on the right."));
        qs.Children.Add(StepCard(4, vi ? "导入 Excel 数据并绑定" : "Import Excel & bind",
            vi ? "点击“导入 Excel”，选择 .xlsx 文件和工作表（首行为列名）。选中标签对象后，在“内容 → 数据来源”中选择“Excel 字段”，再指定对应列。" : "Click Import Excel, pick a .xlsx file and sheet (first row = column names). Select an object, set Content → Source to \"Excel Field\", then choose the column."));
        qs.Children.Add(StepCard(5, vi ? "预览与打印" : "Preview & print",
            vi ? "点击“预览”(Ctrl+P) 查看真实数据渲染效果。勾选需要打印的行并调整份数，然后点击“打印”。别忘了按 Ctrl+S 保存模板。" : "Click Preview (Ctrl+P) to see real data. Choose \"Current row\" or \"All rows\", set the Copies column, then Print. Save (Ctrl+S) to reuse later."));
        qs.Children.Add(InfoBox(vi ? "无需一次性记住所有细节，左侧菜单的每一项都有详细图文说明。" : "You don't need to understand everything yet. Each left-menu topic explains the details with pictures.", "#ECFDF5", "#6EE7B7", "✅"));
        d["quickstart"] = qs;

        // ---------- RIBBON ----------
        var rb = new StackPanel();
        rb.Children.Add(H1(vi ? "🔧 功能区工具栏" : "🔧 Ribbon Toolbar"));
        rb.Children.Add(Sub(vi ? "位于窗口顶部的工具栏，按功能分组，用于执行常用命令。" : "The top toolbar, split into groups. This is where you trigger the main commands."));
        rb.Children.Add(Figure(FigRibbon(vi), vi ? "功能区工具栏分组与主要按钮示意图。" : "Mock-up of the ribbon with its groups and main buttons."));
        rb.Children.Add(H2(vi ? "快速访问（文件）" : "File group"));
        rb.Children.Add(P("• 新建 (Ctrl+N) — " + (vi ? "创建新的空白标签模板。" : "create a new blank template.")));
        rb.Children.Add(P("• 打开 (Ctrl+O) — " + (vi ? "打开 .anlabel 模板文件。" : "open an .anlabel template file.")));
        rb.Children.Add(P("• 保存 (Ctrl+S) — " + (vi ? "保存当前标签模板。" : "save the current template.")));
        rb.Children.Add(H2(vi ? "编辑" : "Edit group"));
        rb.Children.Add(P("• 撤销 (Ctrl+Z) / 重做 (Ctrl+Y) — " + (vi ? "撤销或重做上一步操作。" : "undo / redo your last action.")));
        rb.Children.Add(H2(vi ? "数据分组" : "Data group"));
        rb.Children.Add(P("• 导入 Excel — " + (vi ? "关联一个 Excel 工作簿 (.xlsx/.xlsm/.csv) 作为数据源。" : "link an Excel workbook (.xlsx) as the data source.")));
        rb.Children.Add(P("• 更新 Excel — " + (vi ? "当外部 Excel 文件修改后重新加载最新数据。" : "reload data when the Excel file changed.")));
        rb.Children.Add(H2(vi ? "打印与输出分组" : "Printer group"));
        rb.Children.Add(P("• 打印机设置 — " + (vi ? "选择打印机、标签尺寸、DPI 与方向。" : "choose printer, label size, DPI, orientation.")));
        rb.Children.Add(P("• 预览 (Ctrl+P) — " + (vi ? "打开打印预览窗口。" : "open the print preview window.")));
        rb.Children.Add(P("• 打印当前行 / 打印全部行 — " + (vi ? "直接打印当前选中行或全部导入行。" : "print the selected row / every row.")));
        rb.Children.Add(P("• 打印历史 — " + (vi ? "查看只读打印历史与溯源记录。" : "open the CSV print-history log.")));
        rb.Children.Add(P("• 导出 Excel — " + (vi ? "将打印历史导出为格式化的 Excel 报表。" : "export the print history to a nicely formatted Excel report.")));
        rb.Children.Add(P("• 测试打印 — " + (vi ? "打印校准测试标签以核对出纸位置。" : "print a calibration test pattern.")));
        rb.Children.Add(H2(vi ? "工作区 · 选中项 · 缩放 · 帮助" : "View · Edit object · Zoom · Help"));
        rb.Children.Add(P("• 恢复面板 — " + (vi ? "如果隐藏了工具箱或属性面板，可一键恢复显示。" : "re-show the Toolbox and Properties panels if hidden.")));
        rb.Children.Add(P("• 删除所选 — " + (vi ? "删除当前选中的对象（或按 Delete 键）。" : "delete the selected object (or press Delete).")));
        rb.Children.Add(P("• 缩放滑块 — " + (vi ? "放大或缩小设计画布。" : "zoom the canvas in/out.")));
        rb.Children.Add(P("• 帮助 (F1) — " + (vi ? "打开本使用指南窗口。" : "open this guide.")));
        d["ribbon"] = rb;

        // ---------- CANVAS ----------
        var cv = new StackPanel();
        cv.Children.Add(H1(vi ? "🎨 设计画布 (Canvas)" : "🎨 Design Canvas"));
        cv.Children.Add(Sub(vi ? "位于界面中央的标签绘制与排版区域，顶部与左侧配有毫米（mm）标尺。" : "The central area where you draw and arrange the label. mm rulers run across the top and down the left."));
        cv.Children.Add(Figure(FigCanvas(vi), vi ? "画布：毫米标尺（灰色）、标签纸张（白色）及带 4 个蓝色缩放控制点的选中对象。" : "Canvas: mm rulers (grey), the white label sheet, and a selected object with 4 blue handles to resize."));
        cv.Children.Add(H2(vi ? "绘制新对象" : "Drawing a new object"));
        cv.Children.Add(StepCard(1, vi ? "选择工具" : "Pick a tool", vi ? "在工具箱中点击一个工具（例如“条形码”）。" : "Click a button in the Toolbox (e.g. Barcode)."));
        cv.Children.Add(StepCard(2, vi ? "在画布上拖拽" : "Drag on the canvas", vi ? "按住鼠标左键拖拽确定大小，松开即可放置。" : "The cursor becomes a crosshair. Press and hold the left button, drag to size, then release."));
        cv.Children.Add(StepCard(3, vi ? "自动退出绘制" : "Tool auto-deactivates", vi ? "放置完成后工具会自动取消激活，避免误画第二个对象。" : "After placing one object the tool turns off, so you don't accidentally draw a second one."));
        cv.Children.Add(H2(vi ? "选择、移动与删除" : "Select, move, delete"));
        cv.Children.Add(P(vi ? "• 单击对象即可选中，四角会出现蓝色控制点。" : "• Click an object to select it — four square handles appear at the corners."));
        cv.Children.Add(P(vi ? "• 拖动对象主体可移动位置；拖动控制点可调整大小。" : "• Drag the body to move; drag a handle to resize."));
        cv.Children.Add(P(vi ? "• 按 Delete 键（或点击工具栏“删除所选”）即可删除。" : "• Press Delete (or the Delete Selection button) to remove it."));
        cv.Children.Add(H2(vi ? "画布缩放" : "Zooming"));
        cv.Children.Add(P(vi ? "• 按住 Ctrl 键并滚动鼠标滚轮，可围绕光标位置缩放。" : "• Hold Ctrl and scroll the wheel to zoom around the cursor."));
        cv.Children.Add(P(vi ? "• 也可使用右下角状态栏的缩放滑块调整比例。" : "• Use the Zoom − / + buttons on the ribbon, or the slider at the bottom-right."));
        cv.Children.Add(InfoBox(vi ? "标尺单位始终为毫米 (mm)，与实际物理打印尺寸一致，而非屏幕像素。" : "Rulers are always in millimeters (mm) — matching the real printed size, not screen pixels."));
        d["canvas"] = cv;

        // ---------- OBJECTS ----------
        var ob = new StackPanel();
        ob.Children.Add(H1(vi ? "📦 标签对象类型" : "📦 Object types"));
        ob.Children.Add(Sub(vi ? "以下对象是构成标签的基本元素，各自适用于不同用途。" : "These are the 6 building blocks of every label. Each has its own purpose."));
        ob.Children.Add(Figure(FigObjectGallery(vi), vi ? "工具箱中提供的标签对象类型。" : "The gallery of 6 object types in the Toolbox."));
        ob.Children.Add(H2(vi ? "静态文本 (Static Text)" : "Static Text"));
        ob.Children.Add(P(vi ? "固定不变的文字，每张标签上内容相同。适合标题、公司名称、固定说明等。" : "Fixed text, identical on every label. Use for titles, shop name, notes."));
        ob.Children.Add(H2(vi ? "文本框 (Text Box)" : "Text Box"));
        ob.Children.Add(P(vi ? "带有固定边框的文本区域，支持绑定 Excel 数据并自动换行或缩放，绝不会超出边框。" : "Text that can be bound to Excel; the content changes per data row (e.g. product name, price)."));
        ob.Children.Add(H2(vi ? "条形码 (Barcode)" : "Barcode"));
        ob.Children.Add(P(vi ? "一维码或二维码（QR / Data Matrix），内容同样支持绑定 Excel 列。详见“条形码与二维码”章节。" : "A 1D or 2D (QR) barcode. Its content can also come from Excel. See the \"Barcode & QR\" topic for details."));
        ob.Children.Add(H2(vi ? "直线 / 矩形 / 椭圆" : "Line / Rectangle / Ellipse"));
        ob.Children.Add(P(vi ? "用于分隔区域、绘制边框或装饰排版。" : "Lines, rectangles and ellipses — for dividing sections, drawing borders, or decoration."));
        d["objects"] = ob;

        // ---------- PROPERTIES PANEL ----------
        var pp = new StackPanel();
        pp.Children.Add(H1(vi ? "🎛️ 属性面板" : "🎛️ Properties Panel"));
        pp.Children.Add(Sub(vi ? "位于窗口右侧。选中画布上的对象后，此处会显示该对象对应的全部参数设置。" : "The right-hand panel. When you select an object it shows exactly the options for that object type."));
        pp.Children.Add(InfoBox(vi ? "面板为空？当提示“未选中对象”时，请先在画布上点击一个对象。" : "Nothing selected? The panel says \"No object selected\". Click an object on the canvas first.", "#FEF9C3", "#FDE047", "ℹ️"));
        pp.Children.Add(H2(vi ? "内容与数据来源" : "Content — text & source"));
        pp.Children.Add(P(vi ? "• 固定文本：手动输入固定内容。" : "• Source = Text: you type fixed content yourself."));
        pp.Children.Add(P(vi ? "• Excel 字段：自动从指定的 Excel 列读取内容。" : "• Source = Excel Field: content is pulled from the chosen Excel column."));
        pp.Children.Add(H2(vi ? "高级 — 旋转与对齐" : "Transform — rotation"));
        pp.Children.Add(P(vi ? "支持 0° / 90° / 180° / 270° 旋转，方便制作竖向条码，并支持多种对齐与分布操作。" : "Rotate the object 0° / 90° / 180° / 270°. Handy for vertical barcodes."));
        pp.Children.Add(H2(vi ? "文本样式" : "Text Style"));
        pp.Children.Add(P(vi ? "仅对文本类对象显示：可设置字体、字号 (pt)、对齐方式及粗体/斜体/下划线。" : "Only for Text/Text Box: choose Font, Size (points), alignment, and Bold / Italic / Underline."));
        pp.Children.Add(H2(vi ? "条形码 / 二维码设置" : "Barcode options"));
        pp.Children.Add(P(vi ? "仅对条码显示：可选择码制标准、2D 尺寸模式、纠错等级、DPI、模块宽度及保护框线等。" : "Only for barcodes: choose the Standard; for QR you also get sizing mode, EC level, DPI, Version and Module px."));
        pp.Children.Add(H2(vi ? "数据绑定与公式" : "Binding & Formula"));
        pp.Children.Add(P(vi ? "当对象已绑定数据时，会显示来源字段、实时预览值，以及缺失字段或格式错误的红色警告。" : "Shown when an object is bound: it reveals the source column, a preview value, and red warnings if a column is missing or a value is invalid."));
        d["properties"] = pp;

        // ---------- BARCODE ----------
        var bc = new StackPanel();
        bc.Children.Add(H1(vi ? "📊 条形码与二维码" : "📊 Barcode & QR Code"));
        bc.Children.Add(Sub(vi ? "ANLAbel 可根据固定文本或 Excel 数据生成高清晰度、可扫描的工业条码。" : "ANLAbel generates crisp, scannable barcodes from text you type or pull from Excel."));
        var bcRow = new StackPanel { Orientation = Orientation.Horizontal };
        bcRow.Children.Add(Figure(FigBarcode(), vi ? "一维条形码（例如 EAN-13）。" : "A 1D barcode (e.g. EAN-13)."));
        bcRow.Children.Add(new Border { Width = 18 });
        bcRow.Children.Add(Figure(FigQr(), vi ? "二维 QR 码 — 可容纳更多数据。" : "A 2D QR code — holds much more data."));
        bc.Children.Add(bcRow);
        bc.Children.Add(H2(vi ? "支持的码制" : "Supported symbologies"));
        bc.Children.Add(P("1D: Code 128, EAN-13, EAN-8, UPC-A, UPC-E, Code 39, ITF-14, Codabar"));
        bc.Children.Add(P("2D: QR Code, DataMatrix"));
        bc.Children.Add(H2(vi ? "二维码设置" : "QR Code settings"));
        bc.Children.Add(P(vi ? "• 2D 尺寸模式：自动（按数据量自适应）或固定尺寸。" : "• Sizing Mode: Auto (size by data amount) or Fixed (constant size)."));
        bc.Children.Add(P(vi ? "• 纠错等级：L 7% · M 15% · Q 25% · H 30%。等级越高抗污损能力越强，但码点越密集。" : "• Error Correction: L 7% · M 15% · Q 25% · H 30%. Higher levels still scan when scratched/dirty, but make a denser code."));
        bc.Children.Add(P(vi ? "• 支持固定符号版本 (1–40)、模块大小 (1–10 px) 与 DPI 设置。" : "• Fixed Version 1–40, Module Size 1–10 px, and DPI."));
        bc.Children.Add(InfoBox(vi ? "重要提示：使用固定尺寸时，数据长度必须不超过所选版本的容量，否则属性面板会显示红色错误。" : "Important: in Fixed mode the data must fit the chosen Version's capacity — otherwise a red error shows in the Properties panel.", "#FEF2F2", "#FCA5A5", "⚠️"));
        d["barcode"] = bc;

        // ---------- DATA BINDING ----------
        var bd = new StackPanel();
        bd.Children.Add(H1(vi ? "🔗 数据绑定" : "🔗 Data Binding"));
        bd.Children.Add(Sub(vi ? "核心高效功能：无需逐张输入标签，只需将对象绑定到 Excel 列，每行数据自动生成一张标签。" : "This is the most powerful feature: instead of typing each label, you connect a label field to an Excel column. Each Excel row becomes a label."));
        bd.Children.Add(Figure(FigBindingFlow(vi), vi ? "打印时 Excel 列中的数据会自动填充到对应的标签对象中。" : "Values from the Excel column flow into the matching label field at print time."));
        bd.Children.Add(H2(vi ? "绑定步骤" : "How to bind"));
        bd.Children.Add(StepCard(1, vi ? "导入 Excel" : "Import Excel", vi ? "点击功能区“导入 Excel”，选择文件与工作表。" : "Click Import Excel on the ribbon, choose the file and sheet."));
        bd.Children.Add(StepCard(2, vi ? "选中对象" : "Select the object", vi ? "在画布上点击文本框或条形码。" : "Click the Text Box or Barcode on the canvas."));
        bd.Children.Add(StepCard(3, vi ? "切换数据来源" : "Change Source", vi ? "在属性面板“内容 → 数据来源”中选择“Excel 字段”。" : "In Content, set Source = \"Excel Field\"."));
        bd.Children.Add(StepCard(4, vi ? "选择对应列" : "Pick the column", vi ? "从“Excel 字段”下拉列表中选择列名，即可完成绑定并预览。" : "Choose the Excel column from the \"Excel field\" list. Done! Preview to verify."));
        bd.Children.Add(InfoBox(vi ? "如果绑定检查显示红色警告，说明 Excel 中的对应列缺失或已重命名，请重新选择字段。" : "If a field shows a red background in the Objects tree or Properties, the column is missing or renamed — rebind it.", "#FEF2F2", "#FCA5A5", "⚠️"));
        d["binding"] = bd;

        // ---------- EXCEL ----------
        var xl = new StackPanel();
        xl.Children.Add(H1(vi ? "📑 Excel 数据" : "📑 Excel Data"));
        xl.Children.Add(Sub(vi ? "ANLAbel 可将 Excel (.xlsx/.xlsm) 或 CSV 文件作为标签数据库：每行对应一张标签，每列对应一个字段。" : "ANLAbel uses an Excel (.xlsx) file as the label database. Each row = one label, each column = one field."));
        xl.Children.Add(Figure(FigDataGrid(vi), vi ? "导入后的 Excel 数据表。首行为列名；可在预览中调整每行的打印份数。" : "The imported Excel data. The first row holds column names; the Copies column is added by ANLAbel to set prints per row."));
        xl.Children.Add(H2(vi ? "准备 Excel 文件" : "Preparing the Excel file"));
        xl.Children.Add(P(vi ? "• 标题行应包含清晰的列名，例如：物料编码、品名、数量。" : "• The first row must be column headers, e.g. Name, Price, SKU."));
        xl.Children.Add(P(vi ? "• 随后的每一行代表一条标签数据。" : "• Each following row is the data for one label."));
        xl.Children.Add(P(vi ? "• 建议避免使用合并单元格和中间穿插空行。" : "• Avoid merged cells and blank rows in the middle."));
        xl.Children.Add(H2(vi ? "导入与更新" : "Import & update"));
        xl.Children.Add(P(vi ? "点击“导入 Excel”关联文件。在外部修改并保存 Excel 后，点击“更新 Excel”即可重新加载最新数据。" : "Click Import Excel to link the file. After editing the Excel file externally, click Update Excel to reload the new data."));
        d["excel"] = xl;

        // ---------- PRINTING ----------
        var pr = new StackPanel();
        pr.Children.Add(H1(vi ? "🖨️ 打印设置" : "🖨️ Printing"));
        pr.Children.Add(Sub(vi ? "完成标签设计后，按以下步骤将标签打印到工业打印机。" : "Once the design is ready, here's how to get labels onto paper/decal."));
        pr.Children.Add(Figure(FigPrintPreview(vi), vi ? "打印预览窗口：中央为标签效果，右侧为打印设置，下方为 Excel 数据表。" : "Print Preview window: the label in the middle, print settings on the right, the Excel data table at the bottom."));
        pr.Children.Add(H2(vi ? "1. 打印机设置" : "1. Printer setup"));
        pr.Children.Add(P(vi ? "点击“打印机设置”选择打印机、标签尺寸、DPI 与方向，并在顶部标题栏确认。" : "Click Printer Setup to choose printer, label size, DPI and orientation. Check the printer name & paper size on the title bar."));
        pr.Children.Add(H2(vi ? "2. 打印预览 (Ctrl+P)" : "2. Preview (Ctrl+P)"));
        pr.Children.Add(P(vi ? "• 中央：实时渲染的标签效果，支持翻页查看。" : "• Center: the label with real data, with page navigation."));
        pr.Children.Add(P(vi ? "• 右侧：打印设置、打印校准、标签尺寸。" : "• Right: print settings, calibration, label setup."));
        pr.Children.Add(P(vi ? "• 下方：Excel 数据表，支持搜索筛选与勾选。" : "• Bottom: the Excel data table showing all columns."));
        pr.Children.Add(H2(vi ? "3. 每行打印份数" : "3. Copies per row"));
        pr.Children.Add(P(vi ? "每行可通过 ▲▼ 按钮调整打印份数（默认为 1 份）。" : "Each row has a Copies column with ▲▼ buttons. Default is 1. Increase it to print the same label multiple times."));
        pr.Children.Add(H2(vi ? "4. 执行打印" : "4. Print mode & print"));
        pr.Children.Add(P(vi ? "勾选需要打印的数据行后点击“打印”，也可在主界面直接使用“打印当前行”或“打印全部行”。" : "Choose \"Current row only\" or \"All rows\", then Print. You can also print directly from Print Current / Print All Rows on the ribbon."));
        pr.Children.Add(InfoBox(vi ? "每次打印都会记入本地历史记录，点击“打印历史”即可查看与导出。" : "Every print is logged to a history file — click Print History to open and review it.", "#EFF6FF", "#93C5FD", "🗒️"));
        d["printer"] = pr;

        // ---------- CALIBRATION ----------
        var ca = new StackPanel();
        ca.Children.Add(H1(vi ? "🎯 打印校准 (Calibration)" : "🎯 Calibration"));
        ca.Children.Add(Sub(vi ? "当实际出纸位置与设计位置存在几毫米偏差时，可通过校准功能进行微调对齐。" : "Sometimes the print drifts a few millimeters from the design (printer quirk). Calibration nudges it back into place."));
        ca.Children.Add(Figure(FigCalibration(vi), vi ? "蓝色虚线框 = 设计位置；红色实线框 = 实际偏移位置。通过偏移 X/Y 将打印内容拉回正确位置。" : "Blue dashed box = designed position; red box = drifted print. Offset X/Y shifts the print back into alignment."));
        ca.Children.Add(H2(vi ? "校准步骤" : "How to calibrate"));
        ca.Children.Add(StepCard(1, vi ? "打开预览" : "Open Preview", "Ctrl+P"));
        ca.Children.Add(StepCard(2, vi ? "展开打印校准" : "Expand Calibration", vi ? "位于右侧打印设置面板中。" : "In the print settings on the right."));
        ca.Children.Add(StepCard(3, vi ? "打印测试页" : "Print the test pattern", vi ? "点击“打印校准页”（或功能区“测试打印”），用尺子测量实际偏差。" : "Click \"Print calibration\" (or Test Print on the ribbon) and measure the drift on paper with a ruler."));
        ca.Children.Add(StepCard(4, vi ? "输入偏移与缩放" : "Enter Offset & Scale", vi ? "偏移 X/Y 控制平移 (mm)；缩放 X/Y 修正尺寸误差。" : "Offset X/Y shifts (mm); Scale X/Y corrects size error."));
        ca.Children.Add(InfoBox(vi ? "示例：若打印结果向右偏移了 2mm，可将偏移 X 设为 -2.00 以向左修正。" : "Example: if the label prints 2mm too far right, set Offset X = -2.00 to pull it back."));
        d["calibration"] = ca;

        // ---------- SHORTCUTS ----------
        var sh = new StackPanel();
        sh.Children.Add(H1(vi ? "⌨️ 快捷键" : "⌨️ Keyboard Shortcuts"));
        sh.Children.Add(Sub(vi ? "掌握常用快捷键可显著提升标签设计效率。" : "A few shortcuts make you much faster."));
        sh.Children.Add(H2(vi ? "全局快捷键" : "Global"));
        sh.Children.Add(ShortcutRow("Ctrl+N", vi ? "新建模板" : "New template"));
        sh.Children.Add(ShortcutRow("Ctrl+O", vi ? "打开模板" : "Open template"));
        sh.Children.Add(ShortcutRow("Ctrl+S", vi ? "保存模板" : "Save template"));
        sh.Children.Add(ShortcutRow("Ctrl+Z", vi ? "撤销" : "Undo"));
        sh.Children.Add(ShortcutRow("Ctrl+Y", vi ? "重做" : "Redo"));
        sh.Children.Add(ShortcutRow("Ctrl+P", vi ? "打印预览" : "Print Preview"));
        sh.Children.Add(ShortcutRow("F1", vi ? "打开帮助" : "Open Help"));
        sh.Children.Add(ShortcutRow("Delete", vi ? "删除所选对象" : "Delete selected object"));
        sh.Children.Add(H2(vi ? "画布" : "Canvas"));
        sh.Children.Add(ShortcutRow("Ctrl+Wheel", vi ? "放大 / 缩小" : "Zoom in/out"));
        d["shortcuts"] = sh;

        // ---------- FAQ ----------
        var fq = new StackPanel();
        fq.Children.Add(H1(vi ? "❓ 常见问题" : "❓ Quick FAQ"));
        fq.Children.Add(Sub(vi ? "新手常见疑问与快速排查方法。" : "Common beginner snags and how to fix them."));
        fq.Children.Add(FaqItem(
            vi ? "属性面板是空的？" : "The Properties panel is empty?",
            vi ? "当前未选中任何对象。请先在画布上点击一个对象；若面板被隐藏，请点击功能区的“恢复面板”。" : "Nothing is selected. Click an object on the canvas. If the panel is hidden, click Panels restore on the ribbon."));
        fq.Children.Add(FaqItem(
            vi ? "Excel 绑定显示红色警告？" : "An Excel binding shows red?",
            vi ? "源列在 Excel 文件中缺失或已被重命名。请在“内容 → Excel 字段”中重新选择列，或点击“更新 Excel”。" : "The source column is missing or was renamed in the Excel file. Re-pick it in Content → Excel field, or click Update Excel."));
        fq.Children.Add(FaqItem(
            vi ? "条形码显示红色错误？" : "The barcode shows a red error?",
            vi ? "数据不符合所选码制规范（如 EAN-13 需 13 位数字），或二维码固定版本容量过小。请更换码制或调大版本号。" : "The data is invalid for the chosen symbology (e.g. EAN-13 needs exactly 13 digits), or the QR Fixed Version is too small. Change the symbology or raise the Version."));
        fq.Children.Add(FaqItem(
            vi ? "打印位置与设计有偏移？" : "The print is offset from the design?",
            vi ? "请使用打印校准功能：打印测试页，测量偏差后输入偏移 X/Y。详见“🎯 打印校准”。" : "Use Calibration: print the test pattern, measure the drift, then enter Offset X/Y. See the 🎯 Calibration topic."));
        fq.Children.Add(FaqItem(
            vi ? "修改了 Excel 但标签内容没更新？" : "Edited Excel but the labels didn't change?",
            vi ? "请点击功能区的“更新 Excel”以重新加载最新数据。" : "Click Update Excel on the ribbon to reload the latest data."));
        fq.Children.Add(FaqItem(
            vi ? "不小心操作错了怎么办？" : "Made a mistake?",
            vi ? "按 Ctrl+Z 撤销，按 Ctrl+Y 重做。" : "Press Ctrl+Z to undo, Ctrl+Y to redo."));
        d["faq"] = fq;

        // ---------- ABOUT ----------
        var ab = new StackPanel();
        ab.Children.Add(H1(vi ? "ℹ️ 关于 ANLAbel" : "ℹ️ About ANLAbel"));
        ab.Children.Add(P("ANLAbel - " + (vi ? "工业标签设计器" : "Label Designer")));
        ab.Children.Add(P((vi ? "作者: " : "Created by ") + "Duc An"));
        ab.Children.Add(P("Email: ducancdt@gmail.com"));
        ab.Children.Add(P((vi ? "版本: " : "Version: ") + "v0.266"));
        var updateBtn = new Button
        {
            Content = vi ? "🔄 检查软件更新 (GitHub)" : "🔄 Check for Updates (GitHub)",
            Padding = new Thickness(12, 6, 12, 6),
            Margin = new Thickness(0, 8, 0, 14),
            HorizontalAlignment = HorizontalAlignment.Left,
            Background = Hex("#1464D2"),
            Foreground = Brushes.White,
            FontWeight = FontWeights.SemiBold,
            Cursor = System.Windows.Input.Cursors.Hand
        };
        updateBtn.Click += (_, _) => new UpdateWindow { Owner = this }.ShowDialog();
        ab.Children.Add(updateBtn);
        ab.Children.Add(H2(vi ? "版权信息" : "Copyright"));
        ab.Children.Add(P("Copyright © 2024–2026 Duc An."));
        ab.Children.Add(P(vi
            ? "ANLAbel 是自由软件，依据 GNU 通用公共许可证第 3 版 (GPL-3.0-only) 授权发布。您可以依照 GPL 条款使用、研究、修改与再分发。源代码：https://github.com/ducancdt/anlabel"
            : "ANLAbel is free software licensed under the GNU General Public License version 3.0 (GPL-3.0-only). You may use, study, modify, and redistribute it under the GPL terms. Source code: https://github.com/ducancdt/anlabel"));
        ab.Children.Add(P(vi
            ? "本软件按“现状”提供，不附带任何明示或暗示的担保。分发修改版本时必须保留 GPL 许可证并提供相应源代码。"
            : "This software is provided WITHOUT ANY WARRANTY. Distributed modified versions must preserve the GPL and provide the corresponding source code."));
        ab.Children.Add(H2(vi ? "第三方开源许可" : "Third-Party Licenses"));
        ab.Children.Add(P(vi ? "ANLAbel 使用了以下开源组件，按要求附带其许可声明：" : "ANLAbel includes open-source components. Their license notices are reproduced below as required."));
        ab.Children.Add(LicenseBox("ZXing.Net — Apache License 2.0",
            "Copyright 2012 ZXing.Net authors\n\n" +
            "Licensed under the Apache License, Version 2.0 (the \"License\"); you may not use\n" +
            "this file except in compliance with the License. You may obtain a copy of the\n" +
            "License at: http://www.apache.org/licenses/LICENSE-2.0\n\n" +
            "Unless required by applicable law or agreed to in writing, software distributed\n" +
            "under the License is distributed on an \"AS IS\" BASIS, WITHOUT WARRANTIES OR\n" +
            "CONDITIONS OF ANY KIND, either express or implied.\n\n" +
            (vi ? "ZXing.Net 是源自 Java 的 ZXing 条形码库的 .NET 移植版本。" : "ZXing.Net is a port of the ZXing barcode library originally written in Java.")));
        ab.Children.Add(LicenseBox("ClosedXML — MIT License",
            "Copyright (c) 2016-present ClosedXML contributors\n\n" +
            "Permission is hereby granted, free of charge, to any person obtaining a copy\n" +
            "of this software and associated documentation files (the \"Software\"), to deal\n" +
            "in the Software without restriction, including without limitation the rights\n" +
            "to use, copy, modify, merge, publish, distribute, sublicense, and/or sell\n" +
            "copies of the Software, and to permit persons to whom the Software is\n" +
            "furnished to do so, subject to the following conditions:\n\n" +
            "The above copyright notice and this permission notice shall be included in all\n" +
            "copies or substantial portions of the Software.\n\n" +
            "THE SOFTWARE IS PROVIDED \"AS IS\", WITHOUT WARRANTY OF ANY KIND."));
        ab.Children.Add(LicenseBox(".NET Runtime & WPF — MIT License",
            "Copyright (c) .NET Foundation and Contributors\n\n" +
            "Permission is hereby granted, free of charge, to any person obtaining a copy\n" +
            "of this software and associated documentation files (the \"Software\"), to deal\n" +
            "in the Software without restriction, including without limitation the rights\n" +
            "to use, copy, modify, merge, publish, distribute, sublicense, and/or sell\n" +
            "copies of the Software, and to permit persons to whom the Software is\n" +
            "furnished to do so, subject to the following conditions:\n\n" +
            "The above copyright notice and this permission notice shall be included in all\n" +
            "copies or substantial portions of the Software.\n\n" +
            "THE SOFTWARE IS PROVIDED \"AS IS\", WITHOUT WARRANTY OF ANY KIND."));
        ab.Children.Add(H2(vi ? "字体说明" : "Fonts"));
        ab.Children.Add(P(vi ? "ANLAbel 使用 Microsoft Windows 提供的系统字体（Arial、Calibri、Segoe UI、Tahoma、Verdana、Consolas、Courier New、Bahnschrift、Lucida Console）。这些字体未随 ANLAbel 打包分发，使用本软件需具备合法的 Windows 授权。" : "ANLAbel uses system fonts provided by Microsoft Windows (Arial, Calibri, Segoe UI, Tahoma, Verdana, Consolas, Courier New, Bahnschrift, Lucida Console). These fonts are not bundled with ANLAbel. A valid Windows license is required to use this software."));
        d["about"] = ab;

        return d;
    }
}
