using System;
using System.Drawing;
using System.Runtime.InteropServices;
using System.Windows.Forms;
using ClipClear.Native;

namespace ClipClear.Ui
{
    internal sealed class TrayApplication : ApplicationContext
    {
        private const string Hint = "clip-clear - Click to clear clipboard";
        private readonly NotifyIcon tray;
        private readonly Timer reset = new Timer { Interval = 1500 };

        public TrayApplication()
        {
            MenuTheme.LoadFont();
            var menu = new ContextMenuStrip
            {
                Font = MenuTheme.MenuFont,
                Renderer = new MenuRenderer()
            };
            menu.Items.Add("Clear clipboard", null, ClearClipboard);
            menu.Items.Add(new ToolStripSeparator());
            var startup = new ToolStripMenuItem("Start with Windows");
            menu.Items.Add(startup);
            menu.Opening += (s, e) => startup.Checked = StartupRegistration.IsEnabled();
            startup.Click += (s, e) =>
            {
                try { StartupRegistration.SetEnabled(!startup.Checked); }
                catch (Exception error)
                {
                    MessageBox.Show(error.Message, "clip-clear", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                }
            };
            menu.Items.Add("Exit", null, (s, e) => ExitThread());

            var icon = Icon.ExtractAssociatedIcon(Application.ExecutablePath);
            tray = new NotifyIcon { Icon = icon, Text = Hint, ContextMenuStrip = menu, Visible = true };
            tray.MouseClick += (s, e) =>
            {
                if (e.Button == MouseButtons.Left) ClearClipboard(s, e);
            };
            reset.Tick += (s, e) =>
            {
                reset.Stop();
                tray.Icon = icon;
                tray.Text = Hint;
            };
            ThreadExit += (s, e) =>
            {
                reset.Dispose();
                tray.Dispose();
                menu.Dispose();
                icon.Dispose();
            };
        }

        private void ClearClipboard(object sender, EventArgs args)
        {
            reset.Stop();
            try
            {
                Clipboard.Clear();
                tray.Icon = SystemIcons.Information;
                tray.Text = "Clipboard cleared";
            }
            catch (ExternalException)
            {
                tray.Icon = SystemIcons.Warning;
                tray.Text = "Could not clear clipboard";
                tray.ShowBalloonTip(3000, "clip-clear", "Clipboard unavailable. Try again.", ToolTipIcon.Warning);
            }
            reset.Start();
        }
    }
}
