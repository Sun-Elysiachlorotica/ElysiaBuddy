using System;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Media.Animation;
using Forms = System.Windows.Forms;

sealed partial class Talk
{
    // A narrow, clipped piece of the letter, rotated so the seal faces into the desktop.
    public static FrameworkElement LetterEdge(double angle)
    {
        var paper =
            new Canvas { Width = 20, Height = 46, Background = Brushes.Transparent, ClipToBounds = true };
        const string outline = "M-5,2 H12 Q18,2 18,8 V38 Q18,44 12,44 H-5 Z";
        Put(paper, Line(outline, "#FFD1E1", "#FFF8FB", 3.5), 0, 0);
        Put(paper, Line(outline, "#FFD1E1", "#AA4069", 1.4), 0, 0);
        Put(paper, Line("M-2,19 L16,4 M-2,27 L16,42", null, "#D87999", 1.3), 0, 0);
        Put(paper, Line("M-2,7 L10,20 Q13,23 10,26 L-2,39", "#FFF9F5", "#C4547B", 1.5), 0, 0);
        var seal = Line("M8,28 C5,25 2,23 2,21 C2,17 6,17 8,20 C10,17 14,17 14,21 Q14,24 8,28 Z", "#EF5386",
                        "#AE315F", 1.1);
        seal.RenderTransform = new RotateTransform(-angle, 8, 23);
        Put(paper, seal, 0, 0);
        paper.LayoutTransform = new RotateTransform(angle);
        paper.Cursor = System.Windows.Input.Cursors.Hand;
        Hints.Set(paper, "单击展开爱莉，或按住小信封直接拖出来。右键打开菜单。");
        return paper;
    }
}

partial class Buddy
{
    enum Side
    {
        None,
        Left,
        Right,
        Top,
        Bottom
    }
    Side edge;
    bool snapEnabled = true;
    const double SnapDistance = 22;
    double fullSize;
    Grid body;
    readonly Border tab = new Border { Visibility = Visibility.Collapsed };
    readonly TranslateTransform slide = new TranslateTransform();
    int motionId;

    void SetupDock(Grid normal)
    {
        body = normal;
        body.RenderTransform = slide;
        var root = new Grid { ClipToBounds = true };
        root.Children.Add(body);
        root.Children.Add(tab);
        Content = root;
    }
    // WPF positions use device-independent units. Screen and Cursor use virtual desktop pixels.
    Matrix FromPixels()
    {
        var src = PresentationSource.FromVisual(this);
        return src == null ? Matrix.Identity : src.CompositionTarget.TransformFromDevice;
    }
    Point PointerDips()
    {
        var p = Forms.Cursor.Position;
        return FromPixels().Transform(new Point(p.X, p.Y));
    }
    Rect WorkOn(Forms.Screen screen)
    {
        var a = screen.WorkingArea;
        var matrix = FromPixels();
        return new Rect(matrix.Transform(new Point(a.Left, a.Top)),
                        matrix.Transform(new Point(a.Right, a.Bottom)));
    }
    Rect AreaAtPet()
    {
        var matrix = FromPixels();
        matrix.Invert();
        var center = matrix.Transform(new Point(Left + Width / 2, Top + Height / 2));
        return WorkOn(Forms.Screen.FromPoint(
            new System.Drawing.Point((int)Math.Round(center.X), (int)Math.Round(center.Y))));
    }
    static double Limit(double v, double lo, double hi)
    {
        return Math.Max(lo, Math.Min(v, hi));
    }
    static Side Nearest(Rect a, Rect pet)
    {
        var gaps = new[] { pet.Left - a.Left, a.Right - pet.Right, pet.Top - a.Top, a.Bottom - pet.Bottom };
        int best = 0;
        for (int i = 1; i < 4; i++)
            if (gaps[i] < gaps[best])
                best = i;
        return gaps[best] <= SnapDistance ? (Side)(best + 1) : Side.None;
    }
    static Vector Direction(Side side)
    {
        return new Vector(side == Side.Left    ? -1
                          : side == Side.Right ? 1
                                               : 0,
                          side == Side.Top      ? -1
                          : side == Side.Bottom ? 1
                                                : 0);
    }
    static Point Place(Rect a, Point center, double w, double h, Side side, double inset)
    {
        var n = Direction(side);
        double x = n.X < 0 ? a.Left + inset : n.X > 0 ? a.Right - inset - w : center.X - w / 2;
        double y = n.Y < 0 ? a.Top + inset : n.Y > 0 ? a.Bottom - inset - h : center.Y - h / 2;
        return new Point(Limit(x, a.Left, a.Right - w), Limit(y, a.Top, a.Bottom - h));
    }
    void WorkChanged(object sender, System.ComponentModel.PropertyChangedEventArgs e)
    {
        if (e.PropertyName != "WorkArea" && e.PropertyName != "VirtualScreenWidth" &&
            e.PropertyName != "VirtualScreenHeight")
            return;
        if (edge != Side.None)
            Unfold(false);
        var p = Place(AreaAtPet(), new Point(Left + Width / 2, Top + Height / 2), Width, Height, Side.None, 0);
        Left = p.X;
        Top = p.Y;
    }
    void FinishDrag()
    {
        var a = WorkOn(Forms.Screen.FromPoint(Forms.Cursor.Position));
        var side = Nearest(a, new Rect(Left, Top, Width, Height));
        if (snapEnabled && side != Side.None)
            Fold(side, a);
        else if (side != Side.None)
        {
            var p = Place(a, new Point(Left + Width / 2, Top + Height / 2), Width, Height, Side.None, 0);
            Left = p.X;
            Top = p.Y;
        }
    }
    void ClearMotion()
    {
        motionId++;
        slide.BeginAnimation(TranslateTransform.XProperty, null);
        slide.BeginAnimation(TranslateTransform.YProperty, null);
        tab.BeginAnimation(OpacityProperty, null);
    }
    void Glide(Vector from, Vector to, Action complete)
    {
        int id = motionId;
        var duration = TimeSpan.FromMilliseconds(235);
        var ease = new CubicEase { EasingMode = EasingMode.EaseOut };
        var x = new DoubleAnimation(from.X, to.X, duration) { EasingFunction = ease };
        var y = new DoubleAnimation(from.Y, to.Y, duration) { EasingFunction = ease };
        x.Completed += delegate
        {
            if (id == motionId)
            {
                ClearMotion();
                complete();
            }
        };
        slide.BeginAnimation(TranslateTransform.XProperty, x);
        slide.BeginAnimation(TranslateTransform.YProperty, y);
    }
    void Fold(Side side, Rect a)
    {
        if (edge != Side.None || side == Side.None)
            return;
        ClearMotion();
        edge = side;
        fullSize = Width;
        timer.Stop();
        var n = Direction(side);
        var anchor = Place(a, new Point(Left + Width / 2, Top + Height / 2), Width, Height, side, 0);
        var from = new Vector(Left - anchor.X, Top - anchor.Y);
        Left = anchor.X;
        Top = anchor.Y;
        body.IsHitTestVisible = false;
        tab.Child = Talk.LetterEdge(side == Side.Left    ? 0
                                    : side == Side.Right ? 180
                                    : side == Side.Top   ? 90
                                                         : 270);
        tab.Width = n.X == 0 ? 46 : 20;
        tab.Height = n.X == 0 ? 20 : 46;
        tab.HorizontalAlignment = n.X < 0   ? HorizontalAlignment.Left
                                  : n.X > 0 ? HorizontalAlignment.Right
                                            : HorizontalAlignment.Center;
        tab.VerticalAlignment = n.Y < 0   ? VerticalAlignment.Top
                                : n.Y > 0 ? VerticalAlignment.Bottom
                                          : VerticalAlignment.Center;
        tab.Visibility = Visibility.Visible;
        tab.BeginAnimation(OpacityProperty, new DoubleAnimation(0, 1, TimeSpan.FromMilliseconds(180)));
        var small = Place(a, new Point(Left + Width / 2, Top + Height / 2), tab.Width, tab.Height, side, 0);
        Glide(from, n * fullSize, delegate {
            body.Visibility = Visibility.Collapsed;
            Width = tab.Width;
            Height = tab.Height;
            Left = small.X;
            Top = small.Y;
        });
    }
    void Unfold(bool animate)
    {
        if (edge == Side.None)
            return;
        var side = edge;
        var a = AreaAtPet();
        var home = Place(a, new Point(Left + Width / 2, Top + Height / 2), fullSize, fullSize, side, 32);
        ClearMotion();
        edge = Side.None;
        tab.Visibility = Visibility.Collapsed;
        tab.Child = null;
        Width = Height = fullSize;
        Left = home.X;
        Top = home.Y;
        body.Visibility = Visibility.Visible;
        body.IsHitTestVisible = true;
        if (!testing && IsVisible)
            timer.Start();
        if (animate)
            Glide(Direction(side) * fullSize, new Vector(), delegate {});
    }
}
