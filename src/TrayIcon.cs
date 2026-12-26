using System;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using Forms = System.Windows.Forms;

sealed class TrayIcon : IDisposable
{
    readonly Forms.NotifyIcon icon;
    readonly System.Drawing.Icon image;
    internal readonly ContextMenu ContextMenu;
    internal TrayIcon(ContextMenu menu, Action show)
    {
        ContextMenu = menu;
        image = System.Drawing.Icon.ExtractAssociatedIcon(Forms.Application.ExecutablePath);
        icon = new Forms.NotifyIcon { Icon = image, Text = "小笺的信箱 · 双击找回桌宠，右键打开菜单",
                                      Visible = true };
        icon.MouseDoubleClick += (s, e) =>
        {
            if (e.Button == Forms.MouseButtons.Left)
                show();
        };
        icon.MouseUp += (s, e) =>
        {
            if (e.Button != Forms.MouseButtons.Right)
                return;
            menu.Placement = PlacementMode.MousePoint;
            menu.IsOpen = true;
        };
    }
    public void Dispose()
    {
        icon.Visible = false;
        icon.Dispose();
        image.Dispose();
    }
}
