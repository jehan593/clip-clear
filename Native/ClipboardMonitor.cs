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
        private static extern bool OpenClipboard(IntPtr window);
        [DllImport("user32.dll")]
        private static extern bool CloseClipboard();
        [DllImport("user32.dll")]
        private static extern bool EmptyClipboard();
        [DllImport("user32.dll")]
        private static extern uint EnumClipboardFormats(uint previous);
        [DllImport("user32.dll", CharSet = CharSet.Unicode)]
        private static extern uint RegisterClipboardFormat(string name);

        // WinForms Clipboard.Clear can leave these two OLE bookkeeping formats behind.
        private static readonly uint DataObject = RegisterClipboardFormat("DataObject");
        private static readonly uint OlePrivate = RegisterClipboardFormat("Ole Private Data");

        public static bool? HasContent
        {
            get
            {
                if (!OpenClipboard(IntPtr.Zero)) return null;
                try
                {
                    uint format = 0;
                    while ((format = EnumClipboardFormats(format)) != 0)
                        if (format != DataObject && format != OlePrivate) return true;
                    return false;
                }
                finally { CloseClipboard(); }
            }
        }

        public bool TryClear()
        {
            if (!OpenClipboard(Handle)) return false;
            try { return EmptyClipboard(); }
            finally { CloseClipboard(); }
        }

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
