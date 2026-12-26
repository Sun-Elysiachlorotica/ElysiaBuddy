using System;
using System.IO;
using System.Threading;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;

partial class Buddy
{
    internal void OpenApi()
    {
        if (choosingModel || pickingWatch || (talk != null && talk.WatchInUse))
        {
            MessageBox.Show("当前请求、选区或听写结束后再设置 API。", "对话服务");
            return;
        }
        StopWatch();
        Clips.Stop();
        choosingModel = true;
        try
        {
            var panel = new ApiWindow(AreaAtPet());
            if (IsVisible)
                panel.Owner = this;
            if (panel.ShowDialog() == true && talk != null)
                talk.ServiceChanged();
        }
        finally
        {
            choosingModel = false;
        }
    }
}

sealed class ApiWindow : Window
{
    readonly TextBox url = new TextBox(), model = new TextBox();
    readonly PasswordBox key = new PasswordBox();
    readonly TextBlock note = Label("", 12);
    readonly ApiProfile prior = ApiProfile.Load(ChatService.ProfileFile);
    readonly CancellationTokenSource stop = new CancellationTokenSource();
    static TextBlock Label(string s, int size)
    {
        return new TextBlock { Text = s, FontSize = size, TextWrapping = TextWrapping.Wrap,
                               Foreground = Talk.Paint("#71384F"), LineHeight = size + 7 };
    }
    static Button ActionButton(string label, bool primary, Action action)
    {
        var b = new Button { Content = label,
                             Cursor = Cursors.Hand,
                             FontSize = 13,
                             Margin = new Thickness(4, 0, 0, 0),
                             Background = Talk.Paint(primary ? "#B73768" : "#FBE5EE"),
                             Foreground = Talk.Paint(primary ? "#FFFFFF" : "#843D5B"),
                             Template = (ControlTemplate)Buddy.LetterSkin["ModelButton"] };
        if (action != null)
            b.Click += delegate
            {
                action();
            };
        return b;
    }
    static void Field(StackPanel body, string label, Control input, string hint)
    {
        var caption = Label(label, 13);
        caption.Margin = new Thickness(0, 12, 0, 4);
        caption.FontWeight = FontWeights.SemiBold;
        body.Children.Add(caption);
        input.Padding = new Thickness(5, 6, 5, 6);
        input.FontSize = 14;
        input.Background = Brushes.Transparent;
        input.BorderThickness = new Thickness(0);
        input.Foreground = Talk.Paint("#562D43");
        System.Windows.Automation.AutomationProperties.SetName(input, label);
        body.Children.Add(new Border { CornerRadius = new CornerRadius(8), BorderThickness = new Thickness(1),
                                       BorderBrush = Talk.Paint("#EDC4D4"), Background = Brushes.White,
                                       Child = input, Padding = new Thickness(4, 1, 4, 1) });
        Hints.Set(input, hint);
    }
    ApiProfile Read()
    {
        return ApiProfile.Create(url.Text, model.Text, key.Password, prior);
    }
    internal ApiWindow(Rect area)
    {
        Title = "自定义 API";
        Width = Math.Min(456, area.Width - 12);
        Height = Math.Min(475, area.Height - 12);
        WindowStartupLocation = WindowStartupLocation.Manual;
        Left = area.Left + (area.Width - Width) / 2;
        Top = area.Top + (area.Height - Height) / 2;
        WindowStyle = WindowStyle.None;
        ResizeMode = ResizeMode.NoResize;
        AllowsTransparency = true;
        Background = Brushes.Transparent;
        Topmost = true;
        ShowInTaskbar = false;
        FontFamily = new FontFamily("Microsoft YaHei UI");
        var body = new StackPanel { Margin = new Thickness(15, 10, 15, 12) };
        Content = new Border { Style = (Style)Buddy.LetterSkin["Paper"], Child = new ScrollViewer {
                                  VerticalScrollBarVisibility = ScrollBarVisibility.Auto, Content = body
                              } };
        var heading = new DockPanel();
        var close = ActionButton("取消", false, Close);
        DockPanel.SetDock(close, Dock.Right);
        heading.Children.Add(close);
        var title = Label("自定义 API", 21);
        title.FontWeight = FontWeights.Bold;
        title.MouseLeftButtonDown += delegate
        {
            DragMove();
        };
        heading.Children.Add(title);
        body.Children.Add(heading);
        body.Children.Add(Label("兼容 OpenAI Chat Completions", 12));
        var presets =
            new StackPanel { Orientation = Orientation.Horizontal, Margin = new Thickness(-4, 9, 0, 0) };
        presets.Children.Add(ActionButton("OpenAI", false, () => Preset("https://api.openai.com/v1")));
        presets.Children.Add(ActionButton("DeepSeek", false, () => Preset("https://api.deepseek.com")));
        presets.Children.Add(ActionButton("Ollama", false, () => Preset("http://localhost:11434/v1")));
        body.Children.Add(presets);
        Field(body, "服务地址  /  Base URL", url,
              "可填服务根路径或完整的 /chat/completions 地址，保留服务商指定的版本号。");
        Field(body, "模型名称  /  Model ID", model, "输入服务商提供的模型 ID。图片和看屏需要视觉模型。");
        Field(body,
              prior != null && prior.Key != "" ? "API Key  ·  同一地址留空沿用旧密钥"
                                               : "API Key  ·  本机免密服务可留空",
              key, "只输入密钥本身。更换地址不会带上旧密钥。");
        url.Text = prior == null ? "https://api.openai.com/v1" : prior.Endpoint;
        model.Text = prior == null ? "" : prior.Model;
        url.MaxLength = 1200;
        model.MaxLength = 96;
        key.MaxLength = 4096;
        note.Margin = new Thickness(0, 12, 0, 12);
        note.MinHeight = 55;
        const string guidance =
            "请核对地址。聊天和图片将发给该服务。密钥在本机加密保存。测试只发问候，可能计费。";
        note.Text = guidance;
        body.Children.Add(note);
        url.TextChanged += delegate
        {
            key.Clear();
            note.Text = guidance;
        };
        model.TextChanged += delegate
        {
            note.Text = guidance;
        };
        key.PasswordChanged += delegate
        {
            note.Text = guidance;
        };
        var buttons = new DockPanel();
        var save = ActionButton("保存并使用", true, Save);
        var probe = ActionButton("测试连接", false, null);
        DockPanel.SetDock(save, Dock.Right);
        buttons.Children.Add(save);
        DockPanel.SetDock(probe, Dock.Right);
        buttons.Children.Add(probe);
        var remove = ActionButton("移除", false, Remove);
        remove.HorizontalAlignment = HorizontalAlignment.Left;
        remove.Visibility = File.Exists(ChatService.ProfileFile) ? Visibility.Visible : Visibility.Collapsed;
        buttons.Children.Add(remove);
        body.Children.Add(buttons);
        probe.Click += async delegate
        {
            try
            {
                var profile = Read();
                presets.IsEnabled = url.IsEnabled = model.IsEnabled = key.IsEnabled = buttons.IsEnabled = false;
                note.Text = "正在测试 " + profile.Host() + " …";
                await CompatibleApi.Send(profile, "你好，请只回复 OK。", "Reply briefly.", null, stop.Token);
                note.Text = "文字连接成功。选择「保存并使用」即可启用。看屏还需要模型支持图片。";
            }
            catch (Exception ex)
            {
                note.Text = SafeError(ex);
            }
            finally
            {
                presets.IsEnabled = url.IsEnabled = model.IsEnabled = key.IsEnabled = buttons.IsEnabled = true;
            }
        };
        PreviewKeyDown += (s, e) =>
        {
            if (e.Key == Key.Escape)
                Close();
        };
        Closed += delegate
        {
            stop.Cancel();
            key.Clear();
        };
    }
    void Preset(string address)
    {
        key.Clear();
        url.Text = address;
        model.Clear();
        model.Focus();
    }
    string SafeError(Exception ex)
    {
        return ex.GetType() == typeof(Exception) || ex is TimeoutException
                   ? ex.Message
                   : "操作失败，请检查网络、配置或本机文件权限。";
    }
    void Save()
    {
        try
        {
            var profile = Read();
            profile.Save(ChatService.ProfileFile);
            ChatService.SetProvider("api", profile);
            DialogResult = true;
        }
        catch (Exception ex)
        {
            note.Text = SafeError(ex);
        }
    }
    void Remove()
    {
        if (MessageBox.Show(this, "移除本机 API 配置和密钥？不会删除历史记录。", "自定义 API",
                            MessageBoxButton.YesNo) != MessageBoxResult.Yes)
            return;
        try
        {
            if (ChatService.Api != null)
                ChatService.SetProvider("offline", null);
            File.Delete(ChatService.ProfileFile);
            DialogResult = true;
        }
        catch
        {
            note.Text = "移除未完成，请检查本机文件权限。";
        }
    }
}
