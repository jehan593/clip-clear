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
                tray.Icon = SystemIcons.Information;
                tray.Text = includeHistory ? "Clipboard and history cleared" : "Clipboard cleared";
            }
            catch (Exception)
            {
                Warn(currentCleared ? "Clipboard cleared. Could not verify history removal."
                                    : "Clipboard unavailable. Try again.");
            }
            finally
            {
                clearing = false;
                reset.Start();
            }
        }

        private void Warn(string message)
        {
            tray.Icon = SystemIcons.Warning;
            tray.Text = "clip-clear - " + (message.StartsWith("Clipboard cleared") ? "Check history" : "Clear failed");
            tray.ShowBalloonTip(3000, "clip-clear", message, ToolTipIcon.Warning);
        }
    }
}
