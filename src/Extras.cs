using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Media.Imaging;

sealed partial class Talk
{
    PetMedia attachment;
    bool decoding;
    readonly StackPanel preview = new StackPanel();
    readonly Dictionary<int, PetMedia> sent = new Dictionary<int, PetMedia>();
    PetMemory memory;
    static BitmapImage Photo(byte[] bytes)
    {
        var pic = new BitmapImage();
        using (var stream = new MemoryStream(bytes))
        {
            pic.BeginInit();
            pic.CacheOption = BitmapCacheOption.OnLoad;
            pic.StreamSource = stream;
            pic.EndInit();
        }
        pic.Freeze();
        return pic;
    }
    void Zoom(PetMedia set, int index)
    {
        var dialog = new Window { Title = set.Caption,
                                  Owner = this,
                                  WindowStartupLocation = WindowStartupLocation.CenterOwner,
                                  Width = Math.Min(810, SystemParameters.WorkArea.Width * .87),
                                  Height = Math.Min(580, SystemParameters.WorkArea.Height * .85),
                                  Background = Paint("#FFFAFC"),
                                  Topmost = true,
                                  ShowInTaskbar = false };
        var screen = new DockPanel { Margin = new Thickness(10) };
        var img = new Image { Stretch = Stretch.Uniform };
        var caption = Label("", 14, "#813F60");
        Action<int> show = step =>
        {
            index = (index + step + set.Frames.Count) % set.Frames.Count;
            img.Source = Photo(set.Frames[index]);
            caption.Text =
                (index + 1) + " / " + set.Frames.Count +
                (set.Video ? "    " + TimeSpan.FromSeconds(set.Seconds[index]).ToString(@"hh\:mm\:ss\.f") : "");
        };
        var bar = new StackPanel { Orientation = Orientation.Horizontal,
                                   HorizontalAlignment = HorizontalAlignment.Center,
                                   Margin = new Thickness(0, 10, 0, 0) };
        caption.Margin = new Thickness(16, 0, 16, 0);
        bar.Children.Add(Pill("上一张", "#913B60", "#FFE4EE", () => show(-1)));
        bar.Children.Add(caption);
        bar.Children.Add(Pill("下一张", "#913B60", "#FFE4EE", () => show(1)));
        DockPanel.SetDock(bar, Dock.Bottom);
        screen.Children.Add(bar);
        screen.Children.Add(img);
        dialog.Content = screen;
        Hints.Set(img, "按 Esc 关闭预览，多张画面可用左右键切换。");
        dialog.KeyDown += (s, e) =>
        {
            if (e.Key == Key.Escape)
                dialog.Close();
            if (e.Key == Key.Left)
                show(-1);
            if (e.Key == Key.Right)
                show(1);
        };
        show(0);
        dialog.ShowDialog();
    }
    StackPanel Strip(PetMedia set, bool pending)
    {
        var row = new StackPanel { Orientation = Orientation.Horizontal, Margin = new Thickness(0, 3, 0, 6),
                                   HorizontalAlignment =
                                       pending ? HorizontalAlignment.Left : HorizontalAlignment.Right };
        for (int j = 0; j < set.Frames.Count; j++)
        {
            int index = j;
            var pic = new Image { Source = Photo(set.Frames[j]), Stretch = Stretch.UniformToFill };
            RenderOptions.SetBitmapScalingMode(pic, BitmapScalingMode.HighQuality);
            var card = Box("#FFE1EA", 7, 0);
            card.Child = pic;
            card.Width = set.Video ? 46 : 62;
            card.Height = 46;
            card.Clip = new RectangleGeometry(new Rect(0, 0, card.Width, card.Height), 7, 7);
            card.Cursor = Cursors.Hand;
            card.Margin = new Thickness(0, 0, 4, 0);
            Hints.Set(card, set.Video
                                ? set.Seconds[j].ToString("0.0") + " 秒的画面。单击放大，可用左右键切换。"
                                : "单击放大预览，按 Esc 关闭大图。");
            card.MouseLeftButtonDown += (s, e) =>
            {
                e.Handled = true;
                Zoom(set, index);
            };
            row.Children.Add(card);
        }
        return row;
    }
    void PreviewAttachment()
    {
        preview.Children.Clear();
        if (attachment == null)
            return;
        var head = new DockPanel();
        var remove = Pill("移除", "#953B5E", "Transparent",
                          () =>
                          {
                              if (!busy)
                              {
                                  attachment = null;
                                  PreviewAttachment();
                              }
                          });
        remove.Padding = new Thickness(8, 3, 8, 3);
        DockPanel.SetDock(remove, Dock.Right);
        head.Children.Add(remove);
        head.Children.Add(Label(attachment.Screen ? "截图预览  ·  寄出后由 " + ChatService.Name + " 识别"
                                                  : attachment.Caption + "   ·   仅寄出下方画面",
                                12, "#933E62"));
        preview.Children.Add(head);
        preview.Children.Add(Strip(attachment, true));
        scroll.ScrollToEnd();
    }
    void ChooseFiles()
    {
        if (busy || decoding)
            return;
        var dlg = new Microsoft.Win32.OpenFileDialog {
            Title = "选择图片或视频", Multiselect = true,
            Filter = "图片和视频|*.jpg;*.jpeg;*.png;*.webp;*.bmp;*.gif;*.mp4;*.m4v;*.mov;*.avi;*.webm;*.mkv|" +
                     "图片|*.png;*.jpg;*.jpeg;*.bmp;*.webp;*.gif|视频|*.mp4;*.m4v;*.mov;*.avi;*.webm;*.mkv"
        };
        if (dlg.ShowDialog(this) == true)
            Attach(dlg.FileNames);
    }
    async void Attach(string[] paths)
    {
        if (busy || decoding || paths == null)
            return;
        decoding = true;
        status.Text = "正在本机预览…";
        try
        {
            var files = await Task.Run(() => PetMedia.Read(paths));
            if (closing)
                return;
            attachment = files;
            PreviewAttachment();
            FocusInput();
        }
        catch (Exception e)
        {
            MessageBox.Show(
                this, e.GetType() == typeof(Exception) ? e.Message : "无法加载附件，请检查文件或视频解码器。",
                "添加附件");
        }
        finally
        {
            decoding = false;
            status.Text = ChatService.Title;
        }
    }
    void AddMediaUI(StackPanel bottom, DockPanel composer)
    {
        bottom.Children.Insert(0, preview);
        var add = Pill("＋", "#AC3560", "#FCE4ED", ChooseFiles);
        add.VerticalAlignment = VerticalAlignment.Center;
        add.Padding = new Thickness(8, 3, 8, 5);
        ((TextBlock)add.Child).FontSize = 19;
        DockPanel.SetDock(add, Dock.Left);
        composer.Children.Add(add);
        AllowDrop = true;
        PreviewDragOver += (s, e) =>
        {
            if (e.Data.GetDataPresent(DataFormats.FileDrop))
            {
                e.Effects = busy || decoding ? DragDropEffects.None : DragDropEffects.Copy;
                e.Handled = true;
            }
        };
        PreviewDrop += (s, e) =>
        {
            if (e.Data.GetDataPresent(DataFormats.FileDrop))
            {
                e.Handled = true;
                Attach(e.Data.GetData(DataFormats.FileDrop) as string[]);
            }
        };
    }
    bool PersonalMessage(string text)
    {
        string answer, forget;
        try
        {
            if (!memory.Command(text, out answer, out forget))
                return false;
            if (forget != null)
            {
                contextFrom = messages.Count;
                SaveHistory();
            }
            Bubble(text, true);
            Bubble(answer, false);
            input.Clear();
            FocusInput();
        }
        catch
        {
            Bubble("没能更新本机记录，请稍后再试。", false);
        }
        return true;
    }
}
