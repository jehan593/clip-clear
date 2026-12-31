using System;
using System.Runtime.InteropServices;
using System.Windows.Forms;

namespace ClipClear.Native
{
    internal sealed class ClipboardMonitor : NativeWindow, IDisposable
    {
        private const int ClipboardUpdate = 0x031D;
        private readonly Action refresh;
        private readonly Timer fallback;

        [DllImport("user32.dll")]
        private static extern bool AddClipboardFormatListener(IntPtr window);
        [DllImport("user32.dll")]
        private static extern bool RemoveClipboardFormatListener(IntPtr window);
        [DllImport("user32.dll")]
        private static extern int CountClipboardFormats();

        public static bool HasContent { get { return CountClipboardFormats() > 0; } }

        public ClipboardMonitor(Action refresh)
        {
            this.refresh = refresh;
            CreateHandle(new CreateParams { Parent = new IntPtr(-3) });
            if (!AddClipboardFormatListener(Handle))
            {
                fallback = new Timer { Interval = 1000 };
                fallback.Tick += (s, e) => refresh();
                fallback.Start();
            }
        }

        protected override void WndProc(ref Message message)
        {
            if (message.Msg == ClipboardUpdate) refresh();
            base.WndProc(ref message);
        }

        public void Dispose()
        {
            if (fallback != null) fallback.Dispose();
            else RemoveClipboardFormatListener(Handle);
            DestroyHandle();
        }
    }
}
