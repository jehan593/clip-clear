using System;
using System.Runtime.InteropServices;
using System.Text;
using System.Text.RegularExpressions;

namespace ClipClear.Native
{
    internal static class ClipboardPreview
    {
        private const uint UnicodeText = 13, FileDrop = 15, Bitmap = 2, Dib = 8, DibV5 = 17;

        [DllImport("user32.dll")]
        internal static extern uint GetClipboardSequenceNumber();
        [DllImport("user32.dll")]
        private static extern bool OpenClipboard(IntPtr owner);
        [DllImport("user32.dll")]
        private static extern bool CloseClipboard();
        [DllImport("user32.dll")]
        private static extern bool IsClipboardFormatAvailable(uint format);
        [DllImport("user32.dll")]
        private static extern IntPtr GetClipboardData(uint format);
        [DllImport("kernel32.dll")]
        private static extern IntPtr GlobalLock(IntPtr memory);
        [DllImport("kernel32.dll")]
        private static extern bool GlobalUnlock(IntPtr memory);
        [DllImport("kernel32.dll")]
        private static extern UIntPtr GlobalSize(IntPtr memory);
        [DllImport("shell32.dll", CharSet = CharSet.Unicode)]
        private static extern uint DragQueryFile(IntPtr drop, uint index, StringBuilder path, uint length);

        // Leave room for the app name in the 63-character WinForms tooltip.
        internal static string Shorten(string value)
        {
            string line = Regex.Replace(value, @"[\s\p{Cc}]+", " ").Trim();
            if (line.Length <= 50) return line;
            int end = char.IsHighSurrogate(line[48]) ? 48 : 49;
            return line.Substring(0, end).TrimEnd() + "\u2026";
        }

        internal static string Read()
        {
            if (!OpenClipboard(IntPtr.Zero)) return null;
            try
            {
                if (IsClipboardFormatAvailable(FileDrop))
                {
                    var drop = GetClipboardData(FileDrop);
                    if (drop == IntPtr.Zero) return "Files";
                    uint count = DragQueryFile(drop, uint.MaxValue, null, 0);
                    var path = new StringBuilder(32768);
                    if (DragQueryFile(drop, 0, path, (uint)path.Capacity) == 0) return "Files";
                    string name = path.ToString();
                    return Shorten((count > 1 ? count + " files - " : "File - ") +
                        name.Substring(name.LastIndexOf('\\') + 1));
                }
                if (IsClipboardFormatAvailable(UnicodeText))
                {
                    var handle = GetClipboardData(UnicodeText);
                    if (handle == IntPtr.Zero) return "Text";
                    int length = (int)Math.Min(512UL, GlobalSize(handle).ToUInt64() / 2);
                    var ptr = GlobalLock(handle);
                    if (ptr == IntPtr.Zero) return "Text";
                    try
                    {
                        var text = Marshal.PtrToStringUni(ptr, length);
                        int end = text.IndexOf('\0');
                        string line = Shorten(end < 0 ? text : text.Substring(0, end));
                        return line.Length == 0 ? "Blank text" : line;
                    }
                    finally { GlobalUnlock(handle); }
                }
                if (IsClipboardFormatAvailable(Dib) || IsClipboardFormatAvailable(DibV5) ||
                    IsClipboardFormatAvailable(Bitmap)) return "Image";
                return "Other clipboard format";
            }
            finally { CloseClipboard(); }
        }
    }
}
