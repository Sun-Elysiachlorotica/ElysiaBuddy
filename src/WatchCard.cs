using System;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;

// The status control stays visible even when the pet is folded into a letter.
sealed class WatchCard : Window
{
    readonly TextBlock state = new TextBlock { FontSize = 12, VerticalAlignment = VerticalAlignment.Center,
                                               Foreground = Talk.Paint("#853555") };
    readonly TextBlock message = new TextBlock {
        Foreground = Talk.Paint("#5B3049"), FontSize = 14,  LineHeight = 22,
        TextWrapping = TextWrapping.Wrap,   MaxWidth = 228, Margin = new Thickness(4, 4, 4, 5)
    };
    readonly StackPanel stack = new StackPanel();
    internal WatchCard(Window owner, Action stop, bool continuous = false)
    {
        Title = "爱莉 · 主动看屏";
        Owner = owner;
        ShowActivated = false;
        ShowInTaskbar = false;
        WindowStyle = WindowStyle.None;
        ResizeMode = ResizeMode.NoResize;
        AllowsTransparency = true;
        Topmost = true;
        Background = Brushes.Transparent;
        FontFamily = new FontFamily("Microsoft YaHei UI");
        SizeToContent = SizeToContent.WidthAndHeight;
        WindowStartupLocation = WindowStartupLocation.Manual;
        Focusable = false;
        var paper = new Border { Background = Talk.Paint("#FFF8FB"),  CornerRadius = new CornerRadius(14),
                                 Padding = new Thickness(7, 4, 6, 4), BorderBrush = Talk.Paint("#E59BB6"),
                                 BorderThickness = new Thickness(1),  Child = stack };
        var row = new DockPanel();
        var off = new Border { Background = Talk.Paint("#FBD8E6"),
                               CornerRadius = new CornerRadius(9),
                               Padding = new Thickness(7, 3, 7, 3),
                               Cursor = Cursors.Hand,
                               Margin = new Thickness(8, 0, 0, 0),
                               Child = new TextBlock { Text = "停止", Foreground = Talk.Paint("#A12655"),
                                                       FontSize = 12 } };
        Hints.Set(off, "停止自动截图和点评，并取消当前点评的朗读。");
        off.MouseLeftButtonDown += (s, e) =>
        {
            e.Handled = true;
            stop();
        };
        DockPanel.SetDock(off, Dock.Right);
        row.Children.Add(off);
        var dot = new System.Windows.Shapes.Ellipse { Width = 7, Height = 7, Fill = Talk.Paint("#D54F85"),
                                                      Margin = new Thickness(4, 0, 6, 0) };
        row.Children.Add(dot);
        row.Children.Add(state);
        Hints.Set(state, continuous ? "仅观察固定选区。每轮最多发 3 张给 " + ChatService.Recipient +
                                          "。在信箱问「我刚才在干什么？」可听最近的判断。"
                                    : "固定选区内的新画面会自动交给 " + ChatService.Name +
                                          " 点评。切换窗口前请注意隐私。");
        stack.Children.Add(row);
        stack.Children.Add(message);
        Content = paper;
        Update("看屏中", null);
    }
    internal bool Update(string label, string text)
    {
        if (state.Text == label && message.Text == (text ?? ""))
            return false;
        state.Text = label;
        message.Text = text ?? "";
        message.Visibility = string.IsNullOrEmpty(text) ? Visibility.Collapsed : Visibility.Visible;
        return true;
    }
    internal void Position(Rect area, Rect pet)
    {
        var panel = (FrameworkElement)Content;
        panel.Measure(new Size(double.PositiveInfinity, double.PositiveInfinity));
        double w = panel.DesiredSize.Width, h = panel.DesiredSize.Height;
        double x = pet.Left + (pet.Width - w) / 2;
        double y = pet.Top - h - 6;
        if (y < area.Top + 3)
            y = pet.Bottom + 6;
        if (y + h > area.Bottom)
        {
            y = pet.Top + (pet.Height - h) / 2;
            x = pet.Left - w - 6;
            if (x < area.Left)
                x = pet.Right + 6;
        }
        Left = Math.Max(area.Left + 3, Math.Min(x, area.Right - w - 3));
        Top = Math.Max(area.Top + 3, Math.Min(y, area.Bottom - h - 3));
    }
}
