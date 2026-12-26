using System;
using System.IO;
using System.Windows;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.Windows.Controls;
using System.Windows.Input;
using System.Threading.Tasks;
using System.Runtime.InteropServices;
using D = System.Drawing;
using F = System.Windows.Forms;

sealed partial class Talk
{
    // One frozen frame. Never use clipboard or write the desktop to disk.
    [DllImport("gdi32.dll")]
    static extern bool DeleteObject(IntPtr handle);
    static BitmapSource FrameAt(D.Rectangle area)
    {
        using (var bitmap =
                   new D.Bitmap(area.Width, area.Height, System.Drawing.Imaging.PixelFormat.Format32bppRgb))
        {
            using (var graphics = D.Graphics.FromImage(bitmap)) graphics.CopyFromScreen(
                area.Location, D.Point.Empty, area.Size, D.CopyPixelOperation.SourceCopy);
            var handle = bitmap.GetHbitmap();
            try
            {
                var frame = System.Windows.Interop.Imaging.CreateBitmapSourceFromHBitmap(
                    handle, IntPtr.Zero, Int32Rect.Empty, BitmapSizeOptions.FromEmptyOptions());
                frame.Freeze();
                return frame;
            }
            finally
            {
                DeleteObject(handle);
            }
        }
    }
    static PetMedia Crop(BitmapSource frame, Int32Rect rect)
    {
        if (rect.Width < 10 || rect.Height < 10)
            return null;
        BitmapSource area = new CroppedBitmap(frame, rect);
        double scale = Math.Min(1, 2048.0 / Math.Max(area.PixelWidth, area.PixelHeight));
        if (scale < 1)
            area = new TransformedBitmap(area, new ScaleTransform(scale, scale));
        var jpg = new JpegBitmapEncoder { QualityLevel = 93 };
        jpg.Frames.Add(BitmapFrame.Create(area));
        var set = new PetMedia { Screen = true };
        using (var stream = new MemoryStream())
        {
            jpg.Save(stream);
            set.Frames.Add(stream.ToArray());
        }
        return set;
    }
    static Int32Rect Selection(Point a, Point b, double ratioX, double ratioY, int w, int h)
    {
        int x = Math.Max(0, Math.Min(w, (int)Math.Floor(Math.Min(a.X, b.X) * ratioX)));
        int y = Math.Max(0, Math.Min(h, (int)Math.Floor(Math.Min(a.Y, b.Y) * ratioY)));
        int right = Math.Min(w, (int)Math.Ceiling(Math.Max(a.X, b.X) * ratioX));
        int bottom = Math.Min(h, (int)Math.Ceiling(Math.Max(a.Y, b.Y) * ratioY));
        return new Int32Rect(x, y, Math.Max(0, right - x), Math.Max(0, bottom - y));
    }
    static Int32Rect Pick(BitmapSource frame, D.Rectangle desktop, Matrix dpi, string interval = null,
                          bool continuous = false)
    {
        double w = desktop.Width / dpi.M11, h = desktop.Height / dpi.M22;
        var glass = new Window { Topmost = true,
                                 ShowInTaskbar = false,
                                 WindowStyle = WindowStyle.None,
                                 ResizeMode = ResizeMode.NoResize,
                                 WindowStartupLocation = WindowStartupLocation.Manual,
                                 Left = desktop.Left / dpi.M11,
                                 Top = desktop.Top / dpi.M22,
                                 Width = w,
                                 Height = h,
                                 Cursor = Cursors.Cross,
                                 Title = "小笺 · 选择画面",
                                 Background = Brushes.Black };
        var layer =
            new Canvas { ClipToBounds = true, Background = new ImageBrush(frame) { Stretch = Stretch.Fill } };
        glass.Content = layer;
        var mask = new System.Windows.Shapes.Path { Fill = Paint("#740F0A1A"),
                                                    Data = new RectangleGeometry(new Rect(0, 0, w, h)) };
        layer.Children.Add(mask);
        var edge = new Border { BorderBrush = Paint("#FFFF95BA"), BorderThickness = new Thickness(2) };
        layer.Children.Add(edge);
        var hint = Box("#FFF5F9", 16, 12);
        hint.Child =
            Label(interval != null
                      ? "主动看屏   ·   框选后自动发给 " + ChatService.Recipient + "，最多每 " + interval +
                            (" 一次   ·   空格选整屏，Esc " +
                             "取消\n固定区域内的其他窗口也可能入镜，请避开私人内容。此功能使用 ") +
                            ChatService.Quota + " 额度。"
                      : "拖动框选    ·    空格选当前屏幕    ·    Esc 或右键取消",
                  14, "#8F345C");
        var mon = F.Screen.FromPoint(F.Cursor.Position).Bounds;
        if (continuous)
            hint.Child = Label("连续看屏   ·   约每 3 秒在本机取样，最多每 " + interval + " 发一组给 " +
                                   ChatService.Recipient + "\n每组最多 3 张选区画面，使用 " +
                                   ChatService.Quota + " 额度。请避开私人信息。空格选整屏，Esc 取消。",
                               14, "#8F345C");
        hint.Measure(new Size(w, h));
        Put(layer, hint,
            Math.Max(0, (mon.Left - desktop.Left + mon.Width * .5) / dpi.M11 - hint.DesiredSize.Width * .5),
            (mon.Top - desktop.Top) / dpi.M22 + 24);
        var selected = Int32Rect.Empty;
        Point start = new Point();
        bool dragging = false, done = false;
        Action<Int32Rect> finish = r =>
        {
            if (done || r.Width < 10 || r.Height < 10)
                return;
            done = true;
            selected = r;
            glass.Close();
        };
        glass.MouseLeftButtonDown += (s, e) =>
        {
            start = e.GetPosition(layer);
            dragging = true;
            glass.CaptureMouse();
            hint.Visibility = Visibility.Hidden;
        };
        glass.MouseMove += (s, e) =>
        {
            if (!dragging)
                return;
            var box = new Rect(start, e.GetPosition(layer));
            mask.Data =
                new CombinedGeometry(GeometryCombineMode.Exclude, new RectangleGeometry(new Rect(0, 0, w, h)),
                                     new RectangleGeometry(box));
            Canvas.SetLeft(edge, box.Left);
            Canvas.SetTop(edge, box.Top);
            edge.Width = box.Width;
            edge.Height = box.Height;
        };
        glass.MouseLeftButtonUp += (s, e) =>
        {
            if (!dragging)
                return;
            dragging = false;
            glass.ReleaseMouseCapture();
            finish(Selection(start, e.GetPosition(layer), desktop.Width / layer.ActualWidth,
                             desktop.Height / layer.ActualHeight, desktop.Width, desktop.Height));
            if (!done)
                hint.Visibility = Visibility.Visible;
        };
        glass.MouseRightButtonDown += delegate
        {
            glass.Close();
        };
        glass.PreviewKeyDown += (s, e) =>
        {
            if (e.Key == Key.Escape)
            {
                e.Handled = true;
                glass.Close();
            }
            if (e.Key == Key.Space)
            {
                e.Handled = true;
                var screen = D.Rectangle.Intersect(desktop, F.Screen.FromPoint(F.Cursor.Position).Bounds);
                finish(new Int32Rect(screen.Left - desktop.Left, screen.Top - desktop.Top, screen.Width,
                                     screen.Height));
            }
        };
        glass.Deactivated += delegate
        {
            if (!done && glass.IsVisible)
                glass.Dispatcher.BeginInvoke(new Action(() =>
                                                        {
                                                            if (!done && glass.IsVisible)
                                                                glass.Close();
                                                        }));
        };
        glass.ShowDialog();
        return selected;
    }
    internal bool WatchInUse
    {
        get {
            return busy || decoding || listener != null || closing;
        }
    }
    internal bool WatchBlocked
    {
        get {
            return IsVisible || WatchInUse;
        }
    }
    internal static D.Rectangle PickForWatch(Matrix dpi, string interval, bool continuous)
    {
        var desktop = F.SystemInformation.VirtualScreen;
        var region = Pick(FrameAt(desktop), desktop, dpi, interval, continuous);
        if (region.IsEmpty)
            return D.Rectangle.Empty;
        return new D.Rectangle(desktop.Left + region.X, desktop.Top + region.Y, region.Width, region.Height);
    }
    public async void CaptureScreen()
    {
        if (busy || decoding || closing)
            return;
        StopInput(false);
        StopOutput();
        var owner = Owner;
        double old = Opacity, pet = owner == null ? 1 : owner.Opacity;
        decoding = true;
        try
        {
            var dpi = PresentationSource.FromVisual(this).CompositionTarget.TransformToDevice;
            IsHitTestVisible = false;
            IsEnabled = false;
            Opacity = 0;
            if (owner != null)
                owner.Opacity = 0;
            await Task.Delay(230);
            if (closing || !IsVisible)
                return;
            var desktop = F.SystemInformation.VirtualScreen;
            var frozen = FrameAt(desktop);
            var region = Pick(frozen, desktop, dpi);
            if (region.IsEmpty || closing)
                return;
            var selected = Crop(frozen, region);
            if (selected != null && IsVisible)
            {
                attachment = selected;
                PreviewAttachment();
            }
        }
        catch (Exception)
        {
            if (!closing)
                status.Text = "截图失败，请重试";
        }
        finally
        {
            decoding = false;
            if (!closing)
            {
                if (owner != null)
                    owner.Opacity = pet;
                IsHitTestVisible = true;
                IsEnabled = true;
                Opacity = old;
                if (IsVisible)
                {
                    Activate();
                    FocusInput();
                }
            }
        }
    }
    // Exercise the UI and encoding with a generated fixture only. No desktop data. Network check requires an
    // explicit online argument.
}
