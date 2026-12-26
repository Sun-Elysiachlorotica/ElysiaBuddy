using System;
using System.Collections.Generic;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.Windows.Media.Media3D;
using System.Windows.Threading;
using System.IO;

using System.Diagnostics;

partial class Buddy : Window
{
    const int N = 36;
    const double Size = 1254;
    readonly Viewport3D view = new Viewport3D();
    readonly MeshGeometry3D mesh = new MeshGeometry3D();
    readonly GeometryModel3D puppet = new GeometryModel3D();
    readonly Material[] expressions = new Material[3];
    Talk talk;
    double reactUntil;
    int reaction;
    void React(int which)
    {
        Unfold(false);
        reaction = which;
        happy = clock.Elapsed.TotalSeconds;
        reactUntil = happy + (which == 2 ? 3.4 : 2.4);
    }
    void Cheer()
    {
        React(2);
        if (!testing)
            Clips.Play("欢呼");
    }
    void Kiss()
    {
        React(1);
        if (!testing)
            Clips.Play("飞吻");
    }
    void Chat()
    {
        PauseForChat();
        if (!IsVisible)
            Home();
        Unfold(false);
        if (talk == null)
        {
            talk = new Talk(Kiss, Cheer, false);
            talk.Owner = this;
        }
        if (!talk.IsVisible)
        {
            var area = AreaAtPet();
            double x = Left > area.Left + talk.Width + 15 ? Left - talk.Width - 10 : Left + Width + 10;
            talk.Left = Math.Max(area.Left, Math.Min(x, area.Right - talk.Width));
            talk.Top = Math.Max(area.Top, Math.Min(Top + Height - talk.Height, area.Bottom - talk.Height));
            talk.Show();
            if (!testing)
            {
                Clips.Play("问候");
                if (Clips.AutoRead) Clips.Warm();
            }
        }
        talk.Activate();
        talk.FocusInput();
    }
    readonly DispatcherTimer timer = new DispatcherTimer { Interval = TimeSpan.FromMilliseconds(33) };
    readonly Stopwatch clock = Stopwatch.StartNew();
    readonly TrayIcon tray;
    Point start;
    bool dragging, follow = true, testing;
    double lookX, lookY, happy = -5, last, lag, speed;
    static double Clamp(double v)
    {
        return Math.Max(0, Math.Min(1, v));
    }
    static double Smooth(double v)
    {
        v = Clamp(v);
        return v * v * (3 - 2 * v);
    }
    static double Weight(double x, double y, double cx, double cy, double w, double h)
    {
        double a = (x - cx) / w, b = (y - cy) / h;
        return Math.Exp(-a * a - b * b);
    }
    // Local influences for the head, floating locks, ribbon and bouquet.
    struct Joint
    {
        public double x, y, head, hair, flowers, ribbon, depth;
        public Joint(double x, double y)
        {
            this.x = x;
            this.y = y;
            flowers = Weight(x, y, 926, 939, 242, 209);
            head = Smooth((1010 - y) / 260) * (1 - Smooth((x - 680) / 220) * Smooth((y - 690) / 180));
            hair = Weight(x, y, 279, 861, 180, 190) + Weight(x, y, 443, 1100, 145, 109) +
                   Weight(x, y, 1153, 643, 105, 180);
            ribbon = Weight(x, y, 153, 618, 147, 118);
            depth = 90 * Weight(x, y, 673, 555, 480, 451) + 105 * flowers;
        }
    }
    readonly Joint[] joints = new Joint[(N + 1) * (N + 1)];
    void Setup()
    {
        expressions[0] = new DiffuseMaterial(new ImageBrush(Mascot.Load(0)));
        expressions[0].Freeze();
        var kiss = new ImageBrush(Mascot.Load(1)) { Stretch = Stretch.Uniform,
                                                    Viewport = new Rect(.04, .04, .92, .92) };
        expressions[1] = new DiffuseMaterial(kiss);
        expressions[1].Freeze();
        var cheer = new ImageBrush(Mascot.Load(2)) { Stretch = Stretch.Uniform,
                                                     Viewport = new Rect(.012, .015, .976, .976) };
        expressions[2] = new DiffuseMaterial(cheer);
        expressions[2].Freeze();
        for (int row = 0; row <= N; row++)
            for (int col = 0; col <= N; col++)
            {
                double u = (double)col / N, v = (double)row / N;
                int i = row * (N + 1) + col;
                joints[i] = new Joint(u * Size, v * Size);
                mesh.TextureCoordinates.Add(new Point(u, v));
                if (row < N && col < N)
                {
                    int k = i + N + 1;
                    foreach (int n in new[] { i, k, i + 1, i + 1, k, k + 1 })
                        mesh.TriangleIndices.Add(n);
                }
            }
        mesh.TriangleIndices.Freeze();
        mesh.TextureCoordinates.Freeze();
        puppet.Geometry = mesh;
        puppet.Material = expressions[0];
        view.Camera = new OrthographicCamera(new Point3D(627, -610, 2000), new Vector3D(0, 0, -1),
                                             new Vector3D(0, 1, 0), 1320);
        view.Children.Add(new ModelVisual3D { Content = new AmbientLight(Colors.White) });
        view.Children.Add(new ModelVisual3D { Content = puppet });
        RenderOptions.SetBitmapScalingMode(view, BitmapScalingMode.HighQuality);
        Pose(0, 0);
    }
    void Pose(double t, int expression)
    {
        double wave = Math.Sin(t * 1.82), age = t - happy;
        double nod = age >= 0 && age < 1 ? Math.Sin(age * Math.PI) * Math.Sin(2 * Math.PI * age) : 0;
        double jump = age >= 0 && age < .53 ? Math.Sin(age * Math.PI / .53) : 0;
        double theta = .043 * lookX + .012 * Math.Sin(1.31 * t) + .061 * nod;
        if (expression == 2)
        {
            double beat = Math.Max(0, Math.Sin(7.3 * age));
            jump = 1.45 * beat;
            theta = .085 * Math.Sin(7.3 * age - .5);
        }
        double cs = Math.Cos(theta), sn = Math.Sin(theta);
        double trail = lag - lookX, flutter = Math.Sin(2.16 * t - .6);
        var pts = new Point3DCollection(joints.Length);
        double ribbonWave = 9 * Math.Sin(t * 2.4) + 20 * trail - 15 * jump;
        double flowerLift = 5 * Math.Sin(1.82 * t - .42) + 12 * jump;
        foreach (Joint j in joints)
        {
            double x = j.x, y = j.y;
            double a = x - 660, b = y - 789;
            double dx = j.head * ((cs - 1) * a - sn * b + lookX * 11);
            double dy = j.head * (sn * a + (cs - 1) * b + lookY * 11 + nod * 16);
            dx += j.hair * (9 * flutter + 26 * trail + 12 * nod);
            dy += j.ribbon * ribbonWave;
            dy -= wave * 8 * Smooth((1140 - y) / 500) + j.flowers * flowerLift;
            dx += j.flowers * 3 * wave;
            pts.Add(new Point3D(x + dx, -y - dy + jump * 37, j.depth - .06 * lookX * a * j.head));
        }
        pts.Freeze();
        mesh.Positions = pts;
        if (puppet.Material != expressions[expression])
            puppet.Material = expressions[expression];
    }
    void Frame()
    {
        if (!IsVisible || testing || edge != Side.None)
            return;
        double t = clock.Elapsed.TotalSeconds, dt = Math.Min(.05, t - last);
        last = t;
        var p = System.Windows.Input.Mouse.GetPosition(this);
        double u = p.X - Width / 2, v = p.Y - Height / 2;
        double mix = 1 - Math.Exp(-dt * 6);
        lookX += mix * ((follow ? Math.Tanh(u / 270) : 0) - lookX);
        lookY += mix * ((follow ? Math.Tanh(v / 230) : 0) - lookY);
        speed += dt * (38 * (lookX - lag) - 8 * speed);
        lag += dt * speed;
        Pose(t, t < reactUntil ? reaction : 0);
    }
    void Home()
    {
        Unfold(false);
        var a = SystemParameters.WorkArea;
        Left = a.Right - Width - 36;
        Top = a.Bottom - 28 - Height;
        Show();
    }
    Buddy(bool test)
    {
        testing = test;
        Title = "ElysiaBuddy";
        WindowStyle = WindowStyle.None;
        ResizeMode = ResizeMode.NoResize;
        AllowsTransparency = true;
        Background = Brushes.Transparent;
        Topmost = true;
        ShowInTaskbar = false;
        Width = Height = test ? 440 : 242;
        Setup();
        var grid = new Grid();
        grid.Children.Add(view);
        var mail = Talk.Mail();
        mail.HorizontalAlignment = HorizontalAlignment.Right;
        mail.VerticalAlignment = VerticalAlignment.Bottom;
        Hints.Set(mail, "打开爱莉的信箱，聊天、看屏或发送附件。");
        mail.Cursor = System.Windows.Input.Cursors.Hand;
        mail.MouseLeftButtonDown += (s, e) =>
        {
            e.Handled = true;
            Chat();
        };
        Hints.Set(view, "单击摸头，双击打开信箱，右键打开菜单。拖动可移动，滚轮可缩放。");
        watchOptions =
            new WatchOptions(test ? null
                                  : System.IO.Path.Combine(Environment.GetFolderPath(
                                                               Environment.SpecialFolder.LocalApplicationData),
                                                           "ElysiaBuddy.Open", "watch-settings.txt"));
        grid.Children.Add(mail);
        SetupDock(grid);
        ContextMenu = Menu();
        LocationChanged += delegate
        {
            PlaceWatch();
        };
        SizeChanged += delegate
        {
            PlaceWatch();
        };
        timer.Tick += delegate
        {
            Frame();
        };
        MouseLeftButtonDown += (s, e) =>
        {
            if (edge == Side.None && e.ClickCount == 2)
            {
                Chat();
                e.Handled = true;
                return;
            }
            start = e.GetPosition(this);
            dragging = false;
            CaptureMouse();
        };
        MouseMove += (s, e) =>
        {
            if (!IsMouseCaptured)
                return;
            var d = e.GetPosition(this) - start;
            if (d.Length > 4 || dragging)
            {
                if (edge != Side.None)
                {
                    var old = edge;
                    Unfold(false);
                    start = new Point(old == Side.Left    ? 10
                                      : old == Side.Right ? Width - 10
                                                          : Width / 2,
                                      old == Side.Top      ? 10
                                      : old == Side.Bottom ? Height - 10
                                                           : Height / 2);
                    var pointer = PointerDips();
                    Left = pointer.X - start.X;
                    Top = pointer.Y - start.Y;
                }
                else
                {
                    Left += d.X;
                    Top += d.Y;
                }
                dragging = true;
            }
        };
        MouseLeftButtonUp += delegate
        {
            if (!IsMouseCaptured)
                return;
            ReleaseMouseCapture();
            if (dragging)
            {
                FinishDrag();
                return;
            }
            if (edge != Side.None)
            {
                Unfold(true);
                return;
            }
            happy = clock.Elapsed.TotalSeconds;
            reactUntil = 0;
            if (!testing)
                Clips.Play("摸头");
        };
        MouseWheel += (s, e) =>
        {
            if (edge != Side.None || IsMouseCaptured)
                return;
            double size = Math.Max(96, Math.Min(460, Width + Math.Sign(e.Delta) * 16));
            Left += (Width - size) / 2;
            Top += (Height - size) / 2;
            Width = Height = size;
        };
        if (!test)
        {
            Clips.Prepare();
            tray = new TrayIcon(Menu(), Home);
            Closed += delegate
            {
                StopWatch();
                SystemParameters.StaticPropertyChanged -= WorkChanged;
                timer.Stop();
                Clips.Stop();
                if (talk != null)
                    talk.Shutdown();
                Clips.ReleaseEngine();
                tray.Dispose();
            };
            SystemParameters.StaticPropertyChanged += WorkChanged;
            IsVisibleChanged += delegate
            {
                if (IsVisible)
                {
                    if (edge == Side.None)
                        timer.Start();
                }
                else
                {
                    StopWatch();
                    timer.Stop();
                    Clips.Stop();
                }
            };
        }
        Home();
    }
    [STAThread]
    static void Main(string[] args)
    {
        if (args.Length == 1 && args[0] == "icon")
        {
            Talk.MakeIcon();
            return;
        }
        var app = new Application { ShutdownMode = ShutdownMode.OnMainWindowClose };
        RunPet(app, args);
    }
}
