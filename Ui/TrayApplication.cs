using System;
using Microsoft.Win32;
using System.Drawing;
using System.Threading.Tasks;
using System.Windows.Forms;
using ClipClear.Native;

namespace ClipClear.Ui
{
    internal sealed class TrayApplication : ApplicationContext
    {
        private const string Settings = @"HKEY_CURRENT_USER\Software\clip-clear";
        private readonly ToolStripMenuItem history = new ToolStripMenuItem("Also clear history");
        private readonly ToolStripMenuItem pinned = new ToolStripMenuItem("Include pinned items");
        private bool clearing;
        private bool readingPreview;
        private bool exiting;
        private uint previewSequence;
        private ClipboardPreview preview;
        private readonly ToolStripMenuItem kind = new ToolStripMenuItem { Enabled = false, Tag = "kind" };
        private readonly ClipboardMonitor monitor;
        private readonly Timer retry = new Timer { Interval = 150 };
        private readonly ToolStripMenuItem status = new ToolStripMenuItem { Enabled = false, Tag = "detail" };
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
            menu.Items.Add(kind);
            menu.Items.Add(status);
            menu.Items.Add(new ToolStripSeparator());
            menu.Items.Add("Clear clipboard", null, ClearClipboard);
            menu.Items.Add(new ToolStripSeparator());
            BindSetting(history, "ClearHistory");
            BindSetting(pinned, "IncludePinned");
            pinned.Enabled = history.Checked;
            history.CheckedChanged += (s, e) => pinned.Enabled = history.Checked;
            menu.Items.Add(history);
            menu.Items.Add(pinned);
            menu.Items.Add(new ToolStripSeparator());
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
                catch (Exception)
                {
                    tray.Text = "clip-clear - Could not save setting";
                }
            };
            menu.Items.Add("Exit", null, (s, e) => ExitThread());

            tray = new NotifyIcon { Icon = empty, Text = "clip-clear", ContextMenuStrip = menu };
            monitor = new ClipboardMonitor(RefreshStatus);
            retry.Tick += (s, e) => RefreshStatus();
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
                exiting = true;
                retry.Dispose();
                monitor.Dispose();
                reset.Dispose();
                tray.Dispose();
                menu.Dispose();
                full.Dispose();
                empty.Dispose();
                cleared.Dispose();
            };
        }

        private void BindSetting(ToolStripMenuItem item, string name)
        {
            item.Checked = Equals(Registry.GetValue(Settings, name, 0), 1);
            item.Click += (s, e) =>
            {
                try
                {
                    Registry.SetValue(Settings, name, item.Checked ? 0 : 1);
                    item.Checked = !item.Checked;
                }
                catch (Exception)
                {
                    tray.Text = "clip-clear - Could not save setting";
                }
            };
        }

        private static Icon LoadIcon(string name)
        {
            using (var stream = typeof(TrayApplication).Assembly.GetManifestResourceStream(name))
                return new Icon(stream, SystemInformation.SmallIconSize);
        }

        private void RefreshStatus()
        {
            var populated = ClipboardMonitor.HasContent;
            retry.Enabled = !populated.HasValue;
            uint sequence = ClipboardPreview.GetClipboardSequenceNumber();
            if (sequence != previewSequence || populated != true) preview = null;
            if (!populated.HasValue)
            {
                kind.Visible = false;
                status.Text = "Clipboard busy";
                tray.Text = "clip-clear - Clipboard busy";
                return;
            }
            ShowStatus(populated.Value);
            if (populated.Value && preview == null && !readingPreview)
                ReadPreview(sequence);
        }

        private async void ReadPreview(uint sequence)
        {
            readingPreview = true;
            ClipboardPreview result;
            try { result = await Task.Run(() => ClipboardPreview.Read()); }
            catch (Exception) { result = new ClipboardPreview("Other", "Preview unavailable"); }
            finally { readingPreview = false; }
            if (exiting) return;
            if (sequence != ClipboardPreview.GetClipboardSequenceNumber() || result == null)
            {
                retry.Start();
                return;
            }
            previewSequence = sequence;
            preview = result;
            ShowStatus(true);
        }

        private void ShowStatus(bool populated)
        {
            kind.Visible = populated && preview != null;
            kind.Text = preview == null ? "" : preview.Kind.ToUpperInvariant();
            status.Text = !populated ? "Clipboard is empty" :
                preview == null ? "Reading clipboard..." : preview.Detail;
            if (populated) reset.Stop();
            tray.Icon = populated ? full : reset.Enabled ? cleared : empty;
            tray.Text = populated && preview != null ? preview.Tooltip :
                "clip-clear - " + (reset.Enabled ? "Clipboard cleared" : status.Text);
        }

        private async void ClearClipboard(object sender, EventArgs args)
        {
            if (clearing) return;
            clearing = true;
            reset.Stop();
            bool includeHistory = history.Checked;
            bool currentCleared = false;
            bool historyFailed = false;
            try
            {
                currentCleared = monitor.TryClear();
                if (currentCleared && includeHistory)
                    historyFailed = !await ClipboardHistory.ClearAsync(pinned.Checked);
            }
            catch (Exception)
            {
                historyFailed = currentCleared && includeHistory;
            }
            finally
            {
                clearing = false;
                if (currentCleared) reset.Start();
                RefreshStatus();
                if (!currentCleared) tray.Text = "clip-clear - Clipboard busy, try again";
                else if (historyFailed) tray.Text = "clip-clear - History off or unavailable";
            }
        }
    }
}
