using System;
using Microsoft.Win32;
using System.Drawing;
using System.Windows.Forms;
using ClipClear.Native;

namespace ClipClear.Ui
{
    internal sealed class TrayApplication : ApplicationContext
    {
        private const string Settings = @"HKEY_CURRENT_USER\Software\clip-clear";
        private readonly ToolStripMenuItem history = new ToolStripMenuItem("Also clear history (including pinned)");
        private bool clearing;
        private readonly ToolStripMenuItem status = new ToolStripMenuItem { Enabled = false };
        private readonly Icon full = LoadIcon("app.ico");
        private readonly Icon empty = LoadIcon("app-off.ico");
        private readonly Icon cleared = LoadIcon("cleared.ico");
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
            menu.Items.Add(status);
            menu.Items.Add(new ToolStripSeparator());
            menu.Items.Add("Clear clipboard", null, ClearClipboard);
            menu.Items.Add(new ToolStripSeparator());
            history.Checked = Equals(Registry.GetValue(Settings, "ClearHistory", 0), 1);
            history.Click += (s, e) =>
            {
                try
                {
                    Registry.SetValue(Settings, "ClearHistory", history.Checked ? 0 : 1);
                    history.Checked = !history.Checked;
                }
                catch (Exception error)
                {
                    MessageBox.Show(error.Message, "clip-clear", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                }
            };
            menu.Items.Add(history);
            var startup = new ToolStripMenuItem("Start with Windows");
            menu.Items.Add(startup);
            menu.Opening += (s, e) =>
            {
                RefreshStatus();
                startup.Checked = StartupRegistration.IsEnabled();
            };
            startup.Click += (s, e) =>
            {
                try { StartupRegistration.SetEnabled(!startup.Checked); }
                catch (Exception error)
                {
                    MessageBox.Show(error.Message, "clip-clear", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                }
            };
            menu.Items.Add("Exit", null, (s, e) => ExitThread());

            tray = new NotifyIcon { ContextMenuStrip = menu };
            var monitor = new ClipboardMonitor(RefreshStatus);
            RefreshStatus();
            tray.Visible = true;
            tray.MouseClick += (s, e) =>
            {
                if (e.Button == MouseButtons.Left) ClearClipboard(s, e);
            };
            reset.Tick += (s, e) =>
            {
                reset.Stop();
                RefreshStatus();
            };
            ThreadExit += (s, e) =>
            {
                monitor.Dispose();
                reset.Dispose();
                tray.Dispose();
                menu.Dispose();
                full.Dispose();
                empty.Dispose();
                cleared.Dispose();
            };
        }

        private static Icon LoadIcon(string name)
        {
            using (var stream = typeof(TrayApplication).Assembly.GetManifestResourceStream(name))
                return new Icon(stream, SystemInformation.SmallIconSize);
        }

        private void RefreshStatus()
        {
            ShowStatus(ClipboardMonitor.HasContent);
        }

        private void ShowStatus(bool populated)
        {
            status.Text = populated ? "Clipboard has content" : "Clipboard is empty";
            if (populated) reset.Stop();
            tray.Icon = populated ? full : reset.Enabled ? cleared : empty;
            tray.Text = "clip-clear - " + (reset.Enabled ? "Clipboard cleared" : status.Text);
        }

        private async void ClearClipboard(object sender, EventArgs args)
        {
            if (clearing) return;
            clearing = true;
            reset.Stop();
            bool includeHistory = history.Checked;
            bool currentCleared = false;
            try
            {
                Clipboard.Clear();
                currentCleared = true;
                if (includeHistory && !await ClipboardHistory.ClearAsync())
                {
                    Warn("Clipboard cleared. History is off or could not be fully cleared.");
                    return;
                }
                reset.Start();
            }
            catch (Exception)
            {
                Warn(currentCleared ? "Clipboard cleared. Could not verify history removal."
                                    : "Clipboard unavailable. Try again.");
            }
            finally
            {
                clearing = false;
                RefreshStatus();
            }
        }

        private void Warn(string message)
        {
            tray.ShowBalloonTip(3000, "clip-clear", message, ToolTipIcon.Warning);
        }
    }
}
