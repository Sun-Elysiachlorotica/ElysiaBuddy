using System;
using System.Threading;

partial class Buddy
{
    static void RunPet(System.Windows.Application app, string[] args)
    {
        bool first;
        using (var wake = new EventWaitHandle(false, EventResetMode.AutoReset, @"Local\ElysiaBuddy.Open.Letter.Show",
                                              out first))
        {
            if (!first)
            {
                wake.Set();
                return;
            }
            var b = new Buddy(false);
            // An update may restore a folded tab without restoring any screen sharing.
            int x, y;
            if (args.Length == 3 && args[0] == "--restore-edge" && int.TryParse(args[1], out x) &&
                int.TryParse(args[2], out y))
            {
                b.Show();
                var area = b.WorkOn(System.Windows.Forms.Screen.FromPoint(new System.Drawing.Point(x, y)));
                var center = b.FromPixels().Transform(new System.Windows.Point(x, y));
                var side = Nearest(area, new System.Windows.Rect(center.X - 10, center.Y - 10, 20, 20));
                if (side != Side.None)
                {
                    var pt = Place(area, center, b.Width, b.Height, side, 0);
                    b.Left = pt.X;
                    b.Top = pt.Y;
                    b.Fold(side, area);
                }
            }
            if (args.Length > 0 && args[0] == "--tray")
                b.Hide();
            if (args.Length > 0 && args[0] == "letter")
                b.Dispatcher.BeginInvoke(new Action(b.Chat));
            var listener = ThreadPool.RegisterWaitForSingleObject(wake,
                                                                  (s, timeout) =>
                                                                  {
                                                                      if (b.Dispatcher.HasShutdownStarted)
                                                                          return;
                                                                      b.Dispatcher.BeginInvoke(
                                                                          new Action(() =>
                                                                                     {
                                                                                         if (!b.IsVisible)
                                                                                             b.Home();
                                                                                         else
                                                                                             b.Unfold(true);
                                                                                         b.Activate();
                                                                                     }));
                                                                  },
                                                                  null, Timeout.Infinite, false);
            try
            {
                app.Run();
            }
            finally
            {
                listener.Unregister(null);
            }
        }
    }
}
