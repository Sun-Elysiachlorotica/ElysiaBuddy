using System;
using System.IO;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.Windows.Input;
using System.Windows.Media.Animation;
using Shape = System.Windows.Shapes.Path;

sealed partial class Talk
{
    static Shape Line(string path, string fill, string edge, double width)
    {
        return new Shape { Data = Geometry.Parse(path),
                           Fill = fill == null ? null : Paint(fill),
                           Stroke = edge == null ? null : Paint(edge),
                           StrokeThickness = width,
                           StrokeLineJoin = PenLineJoin.Round,
                           StrokeStartLineCap = PenLineCap.Round,
                           StrokeEndLineCap = PenLineCap.Round };
    }
    static void Put(Canvas c, UIElement v, double x, double y)
    {
        Canvas.SetLeft(v, x);
        Canvas.SetTop(v, y);
        c.Children.Add(v);
    }
    static Canvas Envelope()
    {
        var c = new Canvas { Width = 64, Height = 64 };
        const string outline = "M10,11 H54 Q60,11 60,17 V49 Q60,54 54,54 H10 Q4,54 4,49 V17 Q4,11 10,11 Z";
        Put(c, Line(outline, "#FFBDD3", "#FFF9FB", 8), 0, 0);
        Put(c, Line(outline, "#FFCCDF", "#A83665", 3), 0, 0);
        Put(c, Line("M6,51 L26,32 Q32,26 38,32 L58,51 Q57,53 54,53 H10 Q7,53 6,51", "#FFECED", "#C74D7A", 2), 0,
            0);
        Put(c, Line("M5,16 Q6,12 10,12 H54 Q58,12 59,16 L36,35 Q32,38 28,35 Z", "#FFFBF3", "#AF3967", 2.7), 0,
            0);
        Put(c,
            Line("M32,44 C28,41 18,34 20,28 C21,22 29,21 32,27 C36,21 43,22 44,28 C46,34 36,42 32,44 Z",
                 "#F34D80", "#BA275E", 1.9),
            0, 0);
        Put(c, Line("M24,29 Q25,26 28,27", null, "#FFFFFF", 2), 0, 0);
        return c;
    }
    public static void MakeIcon()
    {
        int[] sizes = { 16, 24, 32, 48, 64, 128, 256 };
        var data = new byte[sizes.Length][];
        for (int i = 0; i < sizes.Length; i++)
        {
            int n = sizes[i];
            var v = new Viewbox { Child = Envelope(), Width = n, Height = n };
            v.Measure(new Size(n, n));
            v.Arrange(new Rect(0, 0, n, n));
            v.UpdateLayout();
            var bmp = new RenderTargetBitmap(n, n, 96, 96, PixelFormats.Pbgra32);
            bmp.Render(v);
            var enc = new PngBitmapEncoder();
            enc.Frames.Add(BitmapFrame.Create(bmp));
            using (var m = new MemoryStream())
            {
                enc.Save(m);
                data[i] = m.ToArray();
            }
        }
        using (var w = new BinaryWriter(File.Create("Letter.ico")))
        {
            w.Write((short)0);
            w.Write((short)1);
            w.Write((short)sizes.Length);
            int start = 6 + 16 * sizes.Length;
            for (int i = 0; i < sizes.Length; i++)
            {
                w.Write((byte)sizes[i]);
                w.Write((byte)sizes[i]);
                w.Write((short)0);
                w.Write((short)1);
                w.Write((short)32);
                w.Write(data[i].Length);
                w.Write(start);
                start += data[i].Length;
            }
            foreach (var b in data)
                w.Write(b);
        }
    }
    public static Border Mail()
    {
        var b = Box("Transparent", 0, 0);
        b.Width = b.Height = 43;
        b.Margin = new Thickness(6);
        b.Child = new Viewbox { Child = Envelope() };
        var angle = new RotateTransform(-10);
        b.RenderTransformOrigin = new Point(.5, .5);
        b.RenderTransform = angle;
        b.MouseEnter += delegate
        {
            angle.BeginAnimation(RotateTransform.AngleProperty,
                                 new DoubleAnimation(4, TimeSpan.FromSeconds(.15)));
        };
        b.MouseLeave += delegate
        {
            angle.BeginAnimation(RotateTransform.AngleProperty,
                                 new DoubleAnimation(-10, TimeSpan.FromSeconds(.18)));
        };
        return b;
    }
    static void Petal(Canvas c, double x, double y, double a, double scale)
    {
        var p = Line("M0,0 Q-8,-15 6,-21 L7,-17 L11,-20 Q16,-6 0,0 Z", "#F7A2BF", null, 0);
        p.Opacity = .53;
        var g = new TransformGroup();
        g.Children.Add(new ScaleTransform(scale, scale));
        g.Children.Add(new RotateTransform(a));
        p.RenderTransform = g;
        Put(c, p, x, y);
    }
    static Canvas Stamp()
    {
        var c = new Canvas { Width = 88, Height = 66, Opacity = .72 };
        var ink = "#BA5878";
        foreach (int n in new[] { 56, 48 })
        {
            var ring = new System.Windows.Shapes.Ellipse { Width = n, Height = n, Stroke = Paint(ink),
                                                           StrokeThickness = 1.15 };
            if (n == 48)
                ring.StrokeDashArray = new DoubleCollection { 2, 2 };
            Put(c, ring, 58 - n / 2, 33 - n / 2);
        }
        for (int i = 0; i < 3; i++)
            Put(c, Line("M0,3 Q8,-3 17,3 T36,3", null, ink, 1.4), 1, 21 + i * 6);
        var heart = Label("♥", 16, ink);
        Put(c, heart, 51, 12);
        var date = Label(DateTime.Now.ToString("MM.dd"), 11, ink);
        date.FontWeight = FontWeights.Bold;
        Put(c, date, 43, 31);
        Put(c, Line("M0,0 H23", null, ink, 1.1), 46, 48);
        c.RenderTransformOrigin = new Point(.5, .5);
        c.RenderTransform = new RotateTransform(-13);
        return c;
    }
    static Border ActionChip(string text, int mode, Action a)
    {
        var b = Pill(text, "#853D5C", "#FFFEFC", a);
        b.BorderBrush = Paint("#EFCADB");
        b.BorderThickness = new Thickness(1);
        b.Padding = new Thickness(7, 5, 8, 5);
        var l = b.Child;
        b.Child = null;
        var row = new StackPanel { Orientation = Orientation.Horizontal };
        var icon =
            mode == 0   ? Line("M2,15 L5,6 12,13 Z M7,6 Q11,5 10,1 M12,9 Q16,9 16,5 M14,3 L16,1 M4,3 L2,1",
                               "#FFD37A", "#D76174", 1.6)
            : mode == 1 ? Line("M8,15 C5,12 0,9 0,5 C0,0 6,0 8,4 C10,0 16,0 16,5 C16,9 11,12 8,15", "#F580A2",
                               "#D75484", 1.3)
            : mode == 3
                ? Line("M1,2 H15 V12 H1 Z M8,12 V15 M5,15 H11 M5,7 H11 M8,4 V10", "#FCEAF4", "#B74676", 1.4)
                : Line("M8,1 Q9,8 15,8 Q9,9 8,15 Q7,9 1,8 Q7,7 8,1 Z", "#F7D070", "#C38137", 1.3);
        icon.VerticalAlignment = VerticalAlignment.Center;
        icon.Margin = new Thickness(0, 0, 5, 0);
        row.Children.Add(icon);
        row.Children.Add(l);
        b.Child = row;
        return b;
    }
    void LetterHeader(DockPanel panel)
    {
        var head = new Grid { Height = 109, Background = Brushes.Transparent };
        DockPanel.SetDock(head, Dock.Top);
        panel.Children.Add(head);
        Hints.Set(head, "按住信箱顶部拖动窗口。下方显示当前对话或语音状态。");
        head.MouseLeftButtonDown += (s, e) =>
        {
            if (e.LeftButton == MouseButtonState.Pressed)
                DragMove();
        };
        var c = new Canvas { IsHitTestVisible = false };
        head.Children.Add(c);
        Petal(c, 25, 39, 19, .55);
        Petal(c, 104, 23, 58, .56);
        Petal(c, 231, 73, 31, .48);
        Petal(c, 327, 90, 56, .68);
        var halo = Box("#FFCDDD", 43, 0);
        halo.Width = halo.Height = 74;
        halo.BorderBrush = Paint("#FFFFFF");
        halo.BorderThickness = new Thickness(3);
        Put(c, halo, 19, 15);
        var avatar = new Image { Source = Mascot.Load(0), Width = 88, Height = 88 };
        RenderOptions.SetBitmapScalingMode(avatar, BitmapScalingMode.HighQuality);
        Put(c, avatar, 12, 8);
        var name = Label("小笺的信箱", 22, "#702643");
        name.FontWeight = FontWeights.Bold;
        Put(c, name, 109, 26);
        status.MaxWidth = 131;
        status.TextTrimming = TextTrimming.CharacterEllipsis;
        status.TextWrapping = TextWrapping.NoWrap;
        Put(c, status, 110, 61);
        Put(c, Stamp(), 242, 18);
        var hide = Pill("×", "#9F5474", "#CCFFFFFF", Hide);
        hide.Padding = new Thickness(8, 2, 8, 4);
        ((TextBlock)hide.Child).FontSize = 18;
        hide.HorizontalAlignment = HorizontalAlignment.Right;
        hide.VerticalAlignment = VerticalAlignment.Top;
        hide.Margin = new Thickness(0, 12, 13, 0);
        head.Children.Add(hide);
        for (int i = 0; i < 26; i++)
        {
            var slash = Line("M0,5 L4,0 H12 L8,5 Z", i % 2 == 0 ? "#F197AE" : "#CEB6D9", null, 0);
            Put(c, slash, 7 + i * 14, 99);
        }
    }
}
