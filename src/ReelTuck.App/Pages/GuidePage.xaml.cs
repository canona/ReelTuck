using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Threading;
using ReelTuck.App.Services;
using ReelTuck.Core;
using Ui = Wpf.Ui.Controls;

namespace ReelTuck.App.Pages;

public partial class GuidePage : UserControl
{
    private readonly AppHost _host;
    private readonly List<(FaqItem Item, Ui.CardExpander Expander)> _faqs = [];
    private bool _searchScrolled;

    public GuidePage(AppHost host)
    {
        _host = host;
        InitializeComponent();

        HeadQuickStart.Content = SectionHeader(1, "Bắt đầu nhanh trong 3 bước");
        HeadGetLink.Content = SectionHeader(2, "Cách lấy link đúng theo từng nền tảng");
        HeadQuality.Content = SectionHeader(3, "Chọn chất lượng video thế nào cho hợp?");
        HeadHealth.Content = SectionHeader(4, "Kiểm tra hệ thống (sức khỏe công cụ)");
        HeadFaq.Content = SectionHeader(5, "Câu hỏi & xử lý lỗi thường gặp");
        HeadShortcuts.Content = SectionHeader(6, "Phím tắt, mẹo nhỏ & lưu ý");

        BuildChips();
        BuildQuickSteps();
        BuildPlatformTabs();
        BuildQualityTable();
        BuildFaq();
        BuildShortcuts();
        WhyMp4Text.Text = GuideContent.WhyMp4;
        CopyrightText.Text = GuideContent.Copyright;
        HealthPanel.Attach(host);
    }

    // ================= Điều hướng tới mục (deep-link) =================

    public void GoTo(string? anchor)
    {
        FrameworkElement? target = anchor switch
        {
            "quickstart" => SecQuickStart,
            "getlink" => SecGetLink,
            "quality" => SecQuality,
            "health" or "ytdlp" => SecHealth,
            "faq" => SecFaq,
            "shortcuts" => SecShortcuts,
            _ => null,
        };

        if (anchor?.StartsWith("getlink-", StringComparison.Ordinal) == true)
        {
            PlatformTabs.SelectedItem = PlatformTabs.Items.OfType<TabItem>().FirstOrDefault(t => (string)t.Tag == anchor);
            target = SecGetLink;
        }
        else if (anchor?.StartsWith("faq-", StringComparison.Ordinal) == true)
        {
            if (SearchBox.Text.Length > 0) SearchBox.Clear();
            var faq = _faqs.FirstOrDefault(f => f.Item.Anchor == anchor).Expander;
            if (faq != null)
            {
                faq.IsExpanded = true;
                target = faq;
            }
            else target = SecFaq;
        }

        if (target == null)
        {
            Scroller.ScrollToTop();
            return;
        }

        Dispatcher.InvokeAsync(() =>
        {
            ScrollTo(target);
            Anim.Flash(target);
        }, DispatcherPriority.Loaded);
    }

    private void ScrollTo(FrameworkElement el)
    {
        try
        {
            Root.UpdateLayout();
            var y = el.TransformToAncestor(Root).Transform(new Point(0, 0)).Y;
            Scroller.ScrollToVerticalOffset(Math.Max(0, y + Root.Margin.Top - 12));
        }
        catch (InvalidOperationException) { }
    }

    private void OpenAnchor(string anchor)
    {
        switch (anchor)
        {
            case "settings": _host.Navigate(PageKey.Settings); break;
            case "history": _host.Navigate(PageKey.History); break;
            case "download": _host.Navigate(PageKey.Download); break;
            default: GoTo(anchor); break;
        }
    }

    private void BackToDownload_Click(object sender, RoutedEventArgs e) => _host.Navigate(PageKey.Download);

    // ================= Tìm kiếm FAQ =================

    private void Search_TextChanged(object sender, TextChangedEventArgs e)
    {
        var q = SearchBox.Text.Trim();
        var visible = new List<Ui.CardExpander>();
        foreach (var (item, exp) in _faqs)
        {
            var match = q.Length == 0 || VietnameseText.MatchesAll($"{item.Question} {item.Answer} {item.Keywords}", q);
            exp.Visibility = match ? Visibility.Visible : Visibility.Collapsed;
            if (match) visible.Add(exp);
        }
        FaqEmpty.Visibility = visible.Count == 0 ? Visibility.Visible : Visibility.Collapsed;

        if (q.Length == 0)
        {
            _searchScrolled = false;
            return;
        }
        if (visible.Count <= 2) visible.ForEach(x => x.IsExpanded = true);
        if (!_searchScrolled)
        {
            _searchScrolled = true;
            Dispatcher.InvokeAsync(() => ScrollTo(SecFaq), DispatcherPriority.Loaded);
        }
    }

    private void Search_PreviewKeyDown(object sender, KeyEventArgs e)
    {
        if (e.Key == Key.Escape && SearchBox.Text.Length > 0)
        {
            SearchBox.Clear();
            e.Handled = true;
        }
    }

    // ================= Dựng nội dung =================

    private Style S(string key) => (Style)FindResource(key);

    private UIElement SectionHeader(int number, string title)
    {
        var badge = new Border { Style = S("NumberBadge"), Child = new TextBlock { Text = number.ToString(), Style = S("NumberBadgeText") } };
        var panel = new StackPanel { Orientation = Orientation.Horizontal };
        panel.Children.Add(badge);
        panel.Children.Add(new TextBlock { Text = title, Style = S("SectionTitle"), Margin = new Thickness(12, 0, 0, 0), VerticalAlignment = VerticalAlignment.Center });
        return panel;
    }

    private void BuildChips()
    {
        (string Text, string Anchor)[] chips =
        [
            ("Bắt đầu nhanh", "quickstart"), ("Cách lấy link", "getlink"), ("Chọn chất lượng", "quality"),
            ("Kiểm tra hệ thống", "health"), ("Câu hỏi thường gặp", "faq"), ("Phím tắt & mẹo", "shortcuts"),
        ];
        foreach (var (text, anchor) in chips)
        {
            var b = new Ui.Button { Content = text, Padding = new Thickness(12, 5, 12, 5), Margin = new Thickness(0, 0, 8, 8), Appearance = Ui.ControlAppearance.Secondary };
            b.Click += (_, _) => GoTo(anchor);
            Chips.Children.Add(b);
        }
    }

    private void BuildQuickSteps()
    {
        for (var i = 0; i < GuideContent.QuickSteps.Length; i++)
        {
            var (title, desc, icon) = GuideContent.QuickSteps[i];
            var top = new Grid();
            var number = new TextBlock { Text = (i + 1).ToString(), FontSize = 36, FontWeight = FontWeights.Bold, FontFamily = (FontFamily)FindResource("DisplayFont") };
            number.SetResourceReference(TextBlock.ForegroundProperty, "AccentTextFillColorPrimaryBrush");
            var sym = new Ui.SymbolIcon { Symbol = Enum.Parse<Ui.SymbolRegular>(icon), FontSize = 28, HorizontalAlignment = HorizontalAlignment.Right, VerticalAlignment = VerticalAlignment.Center };
            sym.SetResourceReference(ForegroundProperty, "TextFillColorSecondaryBrush");
            top.Children.Add(number);
            top.Children.Add(sym);

            var content = new StackPanel();
            content.Children.Add(top);
            content.Children.Add(new TextBlock { Text = title, Style = S("BodyText"), FontWeight = FontWeights.SemiBold, Margin = new Thickness(0, 6, 0, 0) });
            content.Children.Add(new TextBlock { Text = desc, Style = S("SecondaryText"), Margin = new Thickness(0, 4, 0, 0) });

            StepCards.Children.Add(new Border
            {
                Style = S("SubtleBox"),
                Padding = new Thickness(18),
                Margin = new Thickness(i == 0 ? 0 : 6, 0, i == GuideContent.QuickSteps.Length - 1 ? 0 : 6, 0),
                Child = content,
            });
        }
    }

    private void BuildPlatformTabs()
    {
        foreach (var g in GuideContent.Platforms)
            PlatformTabs.Items.Add(new TabItem { Header = g.Name, Tag = g.Anchor, Content = BuildPlatform(g) });
        PlatformTabs.SelectedIndex = 0;
    }

    private UIElement BuildPlatform(PlatformGuide g)
    {
        var root = new StackPanel { Margin = new Thickness(0, 14, 0, 0) };

        var cols = new Grid();
        cols.ColumnDefinitions.Add(new ColumnDefinition());
        cols.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(12) });
        cols.ColumnDefinitions.Add(new ColumnDefinition());
        var desktop = StepsColumn("Trên máy tính", Ui.SymbolRegular.Desktop24, g.DesktopSteps);
        var phone = StepsColumn("Trên điện thoại", Ui.SymbolRegular.Phone24, g.PhoneSteps);
        Grid.SetColumn(phone, 2);
        cols.Children.Add(desktop);
        cols.Children.Add(phone);
        root.Children.Add(cols);

        root.Children.Add(new TextBlock { Text = "Link hợp lệ trông như thế này:", Style = S("GroupTitle"), Margin = new Thickness(2, 18, 0, 8) });
        var pills = new WrapPanel();
        foreach (var link in g.ValidLinks)
        {
            var t = new TextBlock { Text = link, FontFamily = (FontFamily)FindResource("MonoFont"), FontSize = 12.5 };
            t.SetResourceReference(TextBlock.ForegroundProperty, "TextFillColorPrimaryBrush");
            pills.Children.Add(new Border { Style = S("Pill"), Margin = new Thickness(0, 0, 8, 8), Padding = new Thickness(10, 4, 10, 4), Child = t });
        }
        root.Children.Add(pills);

        var notes = new StackPanel();
        var noteTitle = new StackPanel { Orientation = Orientation.Horizontal, Margin = new Thickness(0, 0, 0, 6) };
        var warn = new Ui.SymbolIcon { Symbol = Ui.SymbolRegular.Warning24, FontSize = 18 };
        warn.SetResourceReference(ForegroundProperty, "SystemFillColorCautionBrush");
        noteTitle.Children.Add(warn);
        noteTitle.Children.Add(new TextBlock { Text = "Lỗi hay gặp với " + g.Name, Style = S("BodyText"), FontWeight = FontWeights.SemiBold, Margin = new Thickness(8, 0, 0, 0) });
        notes.Children.Add(noteTitle);
        foreach (var n in g.Notes) notes.Children.Add(Bullet(n));
        var noteBox = new Border { CornerRadius = new CornerRadius(8), Padding = new Thickness(16, 12, 16, 12), Margin = new Thickness(0, 10, 0, 0), Child = notes };
        noteBox.SetResourceReference(Border.BackgroundProperty, "SystemFillColorCautionBackgroundBrush");
        root.Children.Add(noteBox);
        return root;
    }

    private Border StepsColumn(string title, Ui.SymbolRegular icon, string[] steps)
    {
        var panel = new StackPanel();
        var head = new StackPanel { Orientation = Orientation.Horizontal, Margin = new Thickness(0, 0, 0, 10) };
        var sym = new Ui.SymbolIcon { Symbol = icon, FontSize = 20 };
        sym.SetResourceReference(ForegroundProperty, "AccentTextFillColorPrimaryBrush");
        head.Children.Add(sym);
        head.Children.Add(new TextBlock { Text = title, Style = S("BodyText"), FontWeight = FontWeights.SemiBold, Margin = new Thickness(8, 0, 0, 0) });
        panel.Children.Add(head);

        for (var i = 0; i < steps.Length; i++)
        {
            var row = new Grid { Margin = new Thickness(0, 0, 0, 8) };
            row.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
            row.ColumnDefinitions.Add(new ColumnDefinition());
            var num = new Border { Width = 22, Height = 22, CornerRadius = new CornerRadius(11), VerticalAlignment = VerticalAlignment.Top, Margin = new Thickness(0, 0, 0, 0) };
            num.SetResourceReference(Border.BackgroundProperty, "ControlFillColorDefaultBrush");
            num.SetResourceReference(Border.BorderBrushProperty, "ControlStrokeColorDefaultBrush");
            num.BorderThickness = new Thickness(1);
            num.Child = new TextBlock { Text = (i + 1).ToString(), FontSize = 11.5, FontWeight = FontWeights.SemiBold, HorizontalAlignment = HorizontalAlignment.Center, VerticalAlignment = VerticalAlignment.Center };
            var text = new TextBlock { Text = steps[i], Style = S("SecondaryText"), Margin = new Thickness(10, 1, 0, 0) };
            Grid.SetColumn(text, 1);
            row.Children.Add(num);
            row.Children.Add(text);
            panel.Children.Add(row);
        }
        return new Border { Style = S("SubtleBox"), Child = panel };
    }

    private UIElement Bullet(string text)
    {
        var g = new Grid { Margin = new Thickness(0, 2, 0, 2) };
        g.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(16) });
        g.ColumnDefinitions.Add(new ColumnDefinition());
        g.Children.Add(new TextBlock { Text = "•", Style = S("SecondaryText") });
        var t = new TextBlock { Text = text, Style = S("SecondaryText") };
        Grid.SetColumn(t, 1);
        g.Children.Add(t);
        return g;
    }

    private void BuildQualityTable()
    {
        string[] headers = ["Mức chất lượng", "Phù hợp để", "Dung lượng", "Lưu ý"];
        double[] widths = [1.15, 1.6, 0.95, 1.8];
        foreach (var w in widths) QualityTable.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(w, GridUnitType.Star) });

        var rows = GuideContent.Qualities;
        for (var r = 0; r <= rows.Length; r++)
        {
            QualityTable.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });
            string[] cells = r == 0 ? headers : [rows[r - 1].Level, rows[r - 1].GoodFor, rows[r - 1].Size, rows[r - 1].Note];
            for (var c = 0; c < cells.Length; c++)
            {
                var tb = new TextBlock
                {
                    Text = cells[c],
                    Style = S(r == 0 || c == 0 ? "BodyText" : "SecondaryText"),
                    FontWeight = r == 0 || c == 0 || c == 2 ? FontWeights.SemiBold : FontWeights.Normal,
                };
                var cell = new Border { Padding = new Thickness(14, 10, 14, 10), BorderThickness = new Thickness(0, 0, 0, r == rows.Length ? 0 : 1), Child = tb };
                cell.SetResourceReference(Border.BorderBrushProperty, "DividerStrokeColorDefaultBrush");
                if (r == 0) cell.SetResourceReference(Border.BackgroundProperty, "SubtleFillColorSecondaryBrush");
                Grid.SetRow(cell, r);
                Grid.SetColumn(cell, c);
                QualityTable.Children.Add(cell);
            }
        }
    }

    private void BuildFaq()
    {
        foreach (var item in GuideContent.Faq)
        {
            var body = new StackPanel();
            body.Children.Add(new TextBlock { Text = item.Answer, Style = S("BodyText") });
            if (item.ActionText != null && item.ActionAnchor != null)
            {
                var btn = new Ui.Button { Content = item.ActionText, Margin = new Thickness(0, 12, 0, 0), Icon = new Ui.SymbolIcon { Symbol = Ui.SymbolRegular.ArrowRight24 } };
                var anchor = item.ActionAnchor;
                btn.Click += (_, _) => OpenAnchor(anchor);
                body.Children.Add(btn);
            }

            var exp = new Ui.CardExpander
            {
                Header = new TextBlock { Text = item.Question, TextWrapping = TextWrapping.Wrap, FontWeight = FontWeights.SemiBold, FontSize = 14 },
                Icon = new Ui.SymbolIcon { Symbol = Ui.SymbolRegular.QuestionCircle24 },
                Content = body,
                Margin = new Thickness(0, 0, 0, 6),
            };
            _faqs.Add((item, exp));
            FaqList.Children.Add(exp);
        }
    }

    private void BuildShortcuts()
    {
        ShortcutTable.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(150) });
        ShortcutTable.ColumnDefinitions.Add(new ColumnDefinition());
        for (var r = 0; r < GuideContent.Shortcuts.Length; r++)
        {
            var sc = GuideContent.Shortcuts[r];
            ShortcutTable.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });
            var keys = new StackPanel { Orientation = Orientation.Horizontal, Margin = new Thickness(0, 4, 0, 4) };
            for (var k = 0; k < sc.Keys.Length; k++)
            {
                if (k > 0) keys.Children.Add(new TextBlock { Text = "+", Style = S("SecondaryText"), Margin = new Thickness(0, 0, 4, 0), VerticalAlignment = VerticalAlignment.Center });
                keys.Children.Add(new Border { Style = S("Kbd"), Child = new TextBlock { Text = sc.Keys[k], FontSize = 12.5, FontWeight = FontWeights.SemiBold } });
            }
            var desc = new TextBlock { Text = sc.Description, Style = S("BodyText"), VerticalAlignment = VerticalAlignment.Center };
            Grid.SetRow(keys, r);
            Grid.SetRow(desc, r);
            Grid.SetColumn(desc, 1);
            ShortcutTable.Children.Add(keys);
            ShortcutTable.Children.Add(desc);
        }

        foreach (var tip in GuideContent.Tips) TipList.Children.Add(Bullet(tip));
    }
}
