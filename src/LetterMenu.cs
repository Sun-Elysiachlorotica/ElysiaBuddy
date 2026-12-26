using System;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Markup;
using System.Windows.Media;
using System.Windows.Shapes;
using System.Windows.Input;

partial class Buddy
{
    internal static readonly ResourceDictionary LetterSkin = LoadSkin();
    static ResourceDictionary LoadSkin()
    {
        using (var stream = typeof(Buddy).Assembly.GetManifestResourceStream("LetterMenu.xaml")) return (
            ResourceDictionary)XamlReader.Load(stream);
    }
    static Path Ink(string d, string outline, string fill = null)
    {
        return new Path { Data = Geometry.Parse(d),
                          Stroke = Talk.Paint(outline),
                          Fill = fill == null ? null : Talk.Paint(fill),
                          StrokeThickness = 1.45,
                          StrokeLineJoin = PenLineJoin.Round,
                          StrokeStartLineCap = PenLineCap.Round,
                          StrokeEndLineCap = PenLineCap.Round };
    }
    static Canvas Mark(string label)
    {
        var c = new Canvas { Width = 20, Height = 20, IsHitTestVisible = false };
        const string pink = "#C24B79", plum = "#A16182", rose = "#FFB4CD";
        switch (label)
        {
        case "信箱":
            c.Children.Add(
                Ink("M3,4 H17 Q19,4 19,6 V15 Q19,17 17,17 H3 Q1,17 1,15 V6 Q1,4 3,4Z", pink, "#FFD7E6"));
            c.Children.Add(Ink("M2,5 L9,11 Q10,12 11,11 L18,5", pink, "#FFF9FB"));
            c.Children.Add(
                Ink("M10,14 C9,13 6,11 7,9.5 Q8,8 10,10 Q12,8 13,9.5 C14,11 11,13 10,14Z", pink, "#EF6C98"));
            break;
        case "连续看屏":
            c.Children.Add(Ink("M2,5 V15 H5 M18,5 V15 H15 M5,3 H15 V17 H5Z", "#995FA2", "#FAEBFB"));
            c.Children.Add(Ink("M9,7 L13,10 L9,13 Z", "#995FA2", "#B177B9"));
            break;
        case "主动看屏":
        case "看屏":
            c.Children.Add(Ink("M7,2 H4 Q2,2 2,4 V7 M13,2 H16 Q18,2 18,4 V7 M2,13 V16 Q2,18 4,18 H7 M13,18 " +
                               "H16 Q18,18 18,16 V13",
                               "#995FA2"));
            c.Children.Add(Ink("M4,10 Q10,2 16,10 Q10,18 4,10Z", "#995FA2", "#FAEBFB"));
            c.Children.Add(Ink("M8.5,10 A1.5,1.5 0 1 1 11.5,10 A1.5,1.5 0 1 1 8.5,10Z", "#995FA2", "#B177B9"));
            break;
        case "欢呼":
            c.Children.Add(Ink("M2,18 L5,7 Q10,8 13,15 Z", "#C67252", "#FFD589"));
            c.Children.Add(
                Ink("M5,8 Q5,13 12,15 M8,6 Q13,5 11,1 M13,10 Q14,7 18,8 M15,4 L17,2 M16,13 L18,14 M3,4 L2,2",
                    pink));
            break;
        case "飞吻":
            c.Children.Add(
                Ink("M9,18 C6,16 1,12 1,8 Q1,2 6,4 Q8,4 9,7 Q12,2 15,6 C19,10 13,15 9,18Z", pink, rose));
            c.Children.Add(Ink("M16,1 V5 M14,3 H18 M4,8 L5,7", "#E3638C"));
            break;
        case "更多":
            for (int x = 4; x <= 16; x += 6)
            {
                var dot = new Ellipse { Fill = Talk.Paint(plum), Width = 3.6, Height = 3.6 };
                Canvas.SetLeft(dot, x - 1.8);
                Canvas.SetTop(dot, 8.2);
                c.Children.Add(dot);
            }
            break;
        case "退出":
            c.Children.Add(Ink("M10,2 V9 M6,4 A7.5,7.5 0 1 0 14,4", "#99687C"));
            break;
        case "自定义 API":
            c.Children.Add(Ink("M7,5 L2,10 L7,15 M13,5 L18,10 L13,15 M12,2 L8,18", plum));
            break;
        case "选择模型":
            c.Children.Add(
                Ink("M2,6 L10,2 L18,6 L10,10 Z M2,10 L10,14 L18,10 M2,14 L10,18 L18,14", plum, "#FFE3EE"));
            break;
        case "GPT · Codex":
            c.Children.Add(
                Ink("M9,2 Q10,9 17,10 Q10,11 9,18 Q8,11 1,10 Q8,9 9,2 Z M16,1 V5 M14,3 H18", plum, "#FFE3EE"));
            break;
        case "WorkBuddy":
            c.Children.Add(
                Ink("M2,6 H18 V17 H2 Z M7,6 V3 H13 V6 M2,10 Q10,14 18,10 M10,11 V14", plum, "#FFE3EE"));
            break;
        case "对话服务":
            c.Children.Add(Ink("M3,3 H17 Q19,3 19,6 V13 Q19,15 17,15 H9 L5,18 V15 H3 Q1,15 1,12 V6 Q1,3 3,3 " +
                               "Z M6,8 H14 M6,11 H10",
                               plum, "#FFE3EE"));
            break;
        case "登录 WorkBuddy":
            c.Children.Add(Ink("M10,3 H17 V17 H10 M2,10 H13 M9,6 L13,10 L9,14", plum));
            break;
        case "看屏设置":
            c.Children.Add(Ink("M2,5 H18 M2,10 H18 M2,15 H18 M6,3 V7 M14,8 V12 M8,13 V17", plum));
            break;
        case "专属声线":
        case "显卡加速":
        case "系统朗读":
        case "声音":
        case "自动朗读回复":
        case "自动朗读点评":
        case "静音":
            c.Children.Add(Ink("M2,7 H6 L11,3 V17 L6,13 H2Z", plum, "#FFE3EE"));
            c.Children.Add(Ink(
                label == "静音" ? "M14,8 L18,12 M18,8 L14,12" : "M14,7 Q17,10 14,13 M16,4 Q22,10 16,16", plum));
            break;
        case "贴边收起":
            c.Children.Add(Ink("M17,2 V18 M2,10 H13 M8,5 L13,10 L8,15", plum));
            break;
        case "鼠标跟随":
            c.Children.Add(Ink("M3,2 L17,10 L11,11 L9,17 Z", plum, "#FFE3EE"));
            break;
        case "回到右下角":
            c.Children.Add(Ink("M3,4 L17,17 M8,17 H17 V8", plum));
            break;
        case "隐藏":
            c.Children.Add(Ink("M2,10 Q10,-1 18,10 Q10,21 2,10Z M3,17 L17,3", plum));
            break;
        case "暂停 / 继续":
            c.Children.Add(Ink("M6,4 V16 M14,4 V16", plum));
            break;
        case "停止朗读":
            c.Children.Add(
                Ink("M5,4 H15 Q16,4 16,5 V15 Q16,16 15,16 H5 Q4,16 4,15 V5 Q4,4 5,4Z", plum, "#FFE3EE"));
            break;
        case "朗读音源目录":
        case "打开原声文件夹":
            c.Children.Add(Ink("M2,5 H8 L10,7 H18 V16 H2Z M2,9 H18", plum, "#FFE3EE"));
            break;
        default:
            if (label.EndsWith(" 秒") || label.EndsWith(" 分钟"))
                c.Children.Add(
                    Ink("M10,2 A8,8 0 1 1 10,18 A8,8 0 1 1 10,2 Z M10,5 V10 L14,12", plum, "#FFF1F6"));
            else
                c.Children.Add(Ink("M8,14 V5 L17,3 V12 M8,14 A3,2.4 0 1 1 2,14 A3,2.4 0 1 1 8,14 M17,12 " +
                                   "A3,2.4 0 1 1 11,12 A3,2.4 0 1 1 17,12",
                                   plum, "#FFE3EE"));
            break;
        }
        return c;
    }
    static MenuItem Choice(ItemsControl parent, string label, Action act = null, bool section = false)
    {
        var it = new MenuItem { Header = label,
                                Icon = Mark(label),
                                Template = (ControlTemplate)LetterSkin["Choice"],
                                FontFamily = new FontFamily("Microsoft YaHei UI"),
                                FontSize = 14,
                                Foreground = Talk.Paint(label == "退出" ? "#895369" : "#69364F"),
                                Cursor = Cursors.Hand,
                                Tag = section ? "section" : null };
        if (act != null)
            it.Click += (s, e) =>
            {
                if (e.OriginalSource == it)
                    act();
            };
        Hints.Action(it, label);
        parent.Items.Add(it);
        return it;
    }
    static MenuItem Toggle(MenuItem parent, string label, Func<bool> get, Action<bool> set)
    {
        var it = Choice(parent, label);
        it.IsCheckable = true;
        it.IsChecked = get();
        parent.SubmenuOpened += delegate
        {
            it.IsChecked = get();
        };
        it.Click += delegate
        {
        set(it.IsChecked); it.IsChecked =get();}
        ;
        return it;
    }
    ContextMenu Menu()
    {
        var m = new ContextMenu { Template = (ControlTemplate)LetterSkin["Letter"], HasDropShadow = false,
                                  Background = Brushes.Transparent, UseLayoutRounding = true,
                                  SnapsToDevicePixels = true };
        Choice(m, "信箱", Chat);
        Choice(m, "看屏",
               () =>
               {
                   Chat();
                   talk.CaptureScreen();
               });
        Choice(m, "欢呼",
               () =>
               {
                   if (!IsVisible)
                       Home();
                   Cheer();
               });
        Choice(m, "飞吻",
               () =>
               {
                   if (!IsVisible)
                       Home();
                   Kiss();
               });
        var more = Choice(m, "更多", null, true);
        Choice(m, "退出", Close);

        var sound = Choice(more, "声音");
        Toggle(more, "贴边收起", () => snapEnabled,
               v =>
               {
                   snapEnabled = v;
                   if (!v)
                       Unfold(true);
               });
        Toggle(more, "鼠标跟随", () => follow, v => follow = v);
        var watch = Choice(more, "主动看屏", () => ToggleWatch(false));
        var sequence = Choice(more, "连续看屏", () => ToggleWatch(true));
        watch.IsCheckable = sequence.IsCheckable = true;
        more.SubmenuOpened += delegate
        {
            watch.IsChecked = watchCard != null && trail == null;
            sequence.IsChecked = trail != null;
            watch.IsEnabled = !pickingWatch && trail == null;
            sequence.IsEnabled = !pickingWatch && (watchCard == null || trail != null);
        };
        AddWatchOptions(more);
        AddServiceMenu(more);
        Choice(more, "回到右下角", Home, true);
        Choice(more, "隐藏",
               () =>
               {
                   if (talk != null)
                       talk.Hide();
                   Hide();
               });

        Toggle(sound, "静音", () => Clips.Muted,
               v =>
               {
                   Clips.Muted = v;
                   Clips.Stop();
               });
        Toggle(sound, "自动朗读回复", () => Clips.AutoRead,
               v =>
               {
                   Clips.AutoRead = v;
                   if (!v)
                       Clips.StopChatReading(CommentAudioStatus);
               });
        var profile = Toggle(sound, "专属声线", () => Clips.Tuned, Clips.SetTuned);
        var gpu = Toggle(sound, "显卡加速", () => Clips.Accelerated, Clips.SetAcceleration);
        var system = Toggle(sound, "系统朗读", () => Clips.SystemVoice, v => { Clips.Stop(); Clips.SystemVoice = v; });
        sound.SubmenuOpened += delegate
        {
            profile.IsEnabled = Clips.CanTune && Clips.HasReference();
            gpu.IsEnabled = Clips.HasReference();
            system.IsEnabled = !Clips.HasReference();
        };
        Choice(sound, "朗读音源目录", Clips.OpenReference);
        Choice(sound, "暂停 / 继续", Clips.Pause, true);
        Choice(sound, "停止朗读", Clips.Stop);
        var voice = Choice(sound, "原声台词", null, true);

        foreach (var name in new[] { "问候", "欢呼", "飞吻", "摸头", "回复" })
        {
            string tag = name;
            Choice(voice, "播放" + tag, () => Clips.Play(tag));
        }
        Choice(voice, "打开原声文件夹", Clips.Folder, true);
        return m;
    }
}
