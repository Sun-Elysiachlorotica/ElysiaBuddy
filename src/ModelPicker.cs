using System;
using System.Collections.Generic;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;

partial class Buddy
{
    bool choosingModel;
    void OpenModels()
    {
        if (choosingModel)
            return;
        if (pickingWatch || (talk != null && talk.WatchInUse))
        {
            MessageBox.Show("请等回复、选区或听写结束，再选择模型。", "小笺的信箱");
            return;
        }
        choosingModel = true;
        try
        {
            bool wb = ChatService.Tencent;
            var picker = new ModelPicker(wb, AreaAtPet());
            if (IsVisible)
                picker.Owner = this;
            if (picker.ShowDialog() != true || picker.Selected == ChatService.Current(wb))
                return;
            if (wb != ChatService.Tencent || pickingWatch || (talk != null && talk.WatchInUse))
            {
                MessageBox.Show("当前服务或对话状态已改变，请重新选择。", "小笺的信箱");
                return;
            }
            try
            {
                ChatService.ChooseModel(wb, picker.Selected);
            }
            catch
            {
                MessageBox.Show("无法保存模型，已保留原设置。", "小笺的信箱");
                return;
            }
            StopWatch();
            Clips.Stop();
            if (talk != null)
                talk.ModelChanged();
        }
        finally
        {
            choosingModel = false;
        }
    }
}

sealed class ModelPicker : Window
{
    readonly bool wb;
    readonly GptClient client;
    readonly ListBox list = new ListBox();
    readonly TextBlock note = Text("", 12, "#86566D");
    readonly Button apply = Button("确认选择", true);
    internal string Selected
    {
        get {
            return list.SelectedItem == null ? null : (string)((ListBoxItem)list.SelectedItem).Tag;
        }
    }
    static TextBlock Text(string text, int size, string color)
    {
        return new TextBlock { Text = text, FontSize = size, Foreground = Talk.Paint(color),
                               TextTrimming = TextTrimming.CharacterEllipsis };
    }
    static Button Button(string text, bool primary)
    {
        return new Button { Content = text,
                            Cursor = Cursors.Hand,
                            FontSize = 13,
                            FontWeight = FontWeights.Medium,
                            Background = Talk.Paint(primary ? "#BA386B" : "#FBE5EE"),
                            Foreground = Talk.Paint(primary ? "#FFFFFF" : "#843D5B"),
                            Template = (ControlTemplate)Buddy.LetterSkin["ModelButton"] };
    }
    static string Caption(string id)
    {
        return id == "" ? "跟随 WorkBuddy 默认" : id;
    }
    internal ModelPicker(bool tencent, Rect area)
    {
        wb = tencent;
        client = new GptClient(wb);
        Title = "小笺 · 选择模型";
        FontFamily = new FontFamily("Microsoft YaHei UI");
        Width = Math.Min(388, area.Width - 12);
        Height = Math.Min(526, area.Height - 12);
        WindowStartupLocation = WindowStartupLocation.Manual;
        Left = area.Left + (area.Width - Width) / 2;
        Top = area.Top + (area.Height - Height) / 2;
        WindowStyle = WindowStyle.None;
        ResizeMode = ResizeMode.NoResize;
        AllowsTransparency = true;
        Background = Brushes.Transparent;
        Topmost = true;
        ShowInTaskbar = false;
        var body = new DockPanel { Margin = new Thickness(14, 12, 14, 13) };
        Content = new Border { Style = (Style)Buddy.LetterSkin["Paper"], Child = body };
        var top = new StackPanel();
        DockPanel.SetDock(top, Dock.Top);
        body.Children.Add(top);
        top.MouseLeftButtonDown += (s, e) =>
        {
            if (e.LeftButton == MouseButtonState.Pressed)
                DragMove();
        };
        var title = new DockPanel();
        var tag = Text(wb ? "WorkBuddy" : "GPT · Codex", 12, "#A13A62");
        var badge = new Border { Background = Talk.Paint("#FBE2ED"), Padding = new Thickness(10, 4, 10, 4),
                                 CornerRadius = new CornerRadius(12),
                                 VerticalAlignment = VerticalAlignment.Center, Child = tag };
        DockPanel.SetDock(badge, Dock.Right);
        title.Children.Add(badge);
        var name = Text("选择模型", 21, "#702643");
        name.FontWeight = FontWeights.Bold;
        title.Children.Add(name);
        top.Children.Add(title);
        var current = Text("当前使用   " + Caption(ChatService.Current(wb)), 13, "#88546A");
        current.Margin = new Thickness(0, 7, 0, 12);
        top.Children.Add(current);
        Hints.Set(top, "按住标题拖动窗口。模型只应用于这里显示的对话服务。");
        var buttons = new DockPanel { Margin = new Thickness(0, 12, 0, 0) };
        DockPanel.SetDock(buttons, Dock.Bottom);
        body.Children.Add(buttons);
        apply.IsEnabled = false;
        apply.IsDefault = true;
        apply.Click += (s, e) => Accept();
        Hints.Set(apply, "用于聊天、附件和看屏。切换会停止主动看屏，保留信箱记录与草稿。");
        DockPanel.SetDock(apply, Dock.Right);
        buttons.Children.Add(apply);
        var cancel = Button("取消", false);
        cancel.HorizontalAlignment = HorizontalAlignment.Left;
        cancel.Click += (s, e) => Close();
        buttons.Children.Add(cancel);
        Hints.Set(cancel, "关闭窗口，保留当前选择。也可以按 Esc。");
        note.TextWrapping = TextWrapping.Wrap;
        note.LineHeight = 19;
        note.Margin = new Thickness(1, 10, 1, 0);
        note.Text = "正在读取模型列表…";
        DockPanel.SetDock(note, Dock.Bottom);
        body.Children.Add(note);
        list.Background = Brushes.Transparent;
        list.BorderThickness = new Thickness(0);
        ScrollViewer.SetHorizontalScrollBarVisibility(list, ScrollBarVisibility.Disabled);
        ScrollViewer.SetCanContentScroll(list, false);
        body.Children.Add(new Border { BorderThickness = new Thickness(1), BorderBrush = Talk.Paint("#F1CCDB"),
                                       CornerRadius = new CornerRadius(11), Padding = new Thickness(5),
                                       Child = list, Background = Brushes.White });
        list.SelectionChanged += (s, e) => apply.IsEnabled = Selected != null;
        PreviewKeyDown += (s, e) =>
        {
            if (e.Key == Key.Escape)
            {
                e.Handled = true;
                Close();
            }
        };
        Closed += delegate
        {
            client.Cancel();
        };
        Loaded += async delegate
        {
            List<string> ids;
            try
            {
                ids = await System.Threading.Tasks.Task.Run(() => client.Models());
            }
            catch
            {
                ids = new List<string>();
            }
            if (IsVisible)
                Populate(ids);
        };
    }
    void Accept()
    {
        if (Selected != null)
            DialogResult = true;
    }
    void AddRow(string id, string hint)
    {
        var line = new DockPanel();
        if (hint != "")
        {
            var mark = Text(hint, 11, "#A14B71");
            mark.VerticalAlignment = VerticalAlignment.Center;
            mark.Margin = new Thickness(4, 0, 2, 0);
            DockPanel.SetDock(mark, Dock.Right);
            line.Children.Add(mark);
        }
        line.Children.Add(Text(Caption(id), 14, "#64374F"));
        var row = new ListBoxItem { Content = line, Tag = id, Cursor = Cursors.Hand,
                                    Template = (ControlTemplate)Buddy.LetterSkin["ModelRow"] };
        System.Windows.Automation.AutomationProperties.SetName(row, Caption(id));
        Hints.Set(row, Caption(id) + "。单击选择，双击确认。");
        row.MouseDoubleClick += (s, e) =>
        {
            if (e.ChangedButton == MouseButton.Left)
            {
                list.SelectedItem = row;
                Accept();
            }
        };
        list.Items.Add(row);
        if (id == ChatService.Current(wb))
            list.SelectedItem = row;
    }
    void Populate(List<string> ids)
    {
        var original = ChatService.DefaultModel(wb);
        if (wb || ids.Count == 0 || ids.Contains(original))
            AddRow(original, wb ? "" : "初始设置");
        foreach (var id in ids)
            if (id != original)
                AddRow(id, id.EndsWith("-paid") ? "付费" : "");
        note.Text = ids.Count == 0 ? "未能读取列表。请检查登录和网络后重新打开，或恢复初始设置。"
                                   : "聊天和看屏共用所选模型，切换会停止主动看屏。" +
                                         (wb ? "图片支持、权限与费用以腾讯服务为准。"
                                             : "可用权限与额度以 Codex 账户为准。");
        if (list.SelectedItem != null)
            list.ScrollIntoView(list.SelectedItem);
    }
}
