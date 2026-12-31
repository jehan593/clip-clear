using System;
using System.Runtime.InteropServices;
using System.Text;
using System.Text.RegularExpressions;

namespace ClipClear.Native
{
    internal sealed class ClipboardPreview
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

        internal readonly string Kind;
        internal readonly string Detail;

        internal ClipboardPreview(string kind, string detail)
        {
            Kind = kind;
            Detail = Shorten(detail, 50);
        }

        internal string Tooltip
        {
            get
            {
                string prefix = Kind + "  |  ";
                return prefix + Shorten(Detail, 63 - prefix.Length);
            }
        }

        private static string Shorten(string line, int limit)
        {
            if (line.Length <= limit) return line;
            int end = limit - 1;
            if (char.IsHighSurrogate(line[end - 1])) end--;
            return line.Substring(0, end).TrimEnd() + "\u2026";
        }

        internal static ClipboardPreview FromText(string text)
        {
            string line = Regex.Replace(text, @"[\s\p{Cc}]+", " ").Trim();
            if (line.Length == 0) return new ClipboardPreview("Text", "Whitespace only");
            Uri uri;
            if (!Regex.IsMatch(line, @"\s") && Uri.TryCreate(line, UriKind.Absolute, out uri) &&
                (uri.Scheme == Uri.UriSchemeHttp || uri.Scheme == Uri.UriSchemeHttps))
                return new ClipboardPreview("Link", line);
            return new ClipboardPreview("Text", "\u201c" + Shorten(line, 48) + "\u201d");
        }

        private static ClipboardPreview ImagePreview()
        {
            var handle = GetClipboardData(Dib);
            if (handle != IntPtr.Zero && GlobalSize(handle).ToUInt64() >= 40)
            {
                var ptr = GlobalLock(handle);
                if (ptr != IntPtr.Zero)
                {
                    try
                    {
                        int width = Marshal.ReadInt32(ptr, 4);
                        long height = Math.Abs((long)Marshal.ReadInt32(ptr, 8));
                        if (Marshal.ReadInt32(ptr) >= 40 && width > 0 && height > 0)
                            return new ClipboardPreview("Image", width + " \u00d7 " + height + " px");
                    }
                    finally { GlobalUnlock(handle); }
                }
            }
            return new ClipboardPreview("Image", "Dimensions unavailable");
        }

        internal static ClipboardPreview Read()
        {
            if (!OpenClipboard(IntPtr.Zero)) return null;
            try
            {
                if (IsClipboardFormatAvailable(FileDrop))
                {
                    var drop = GetClipboardData(FileDrop);
                    if (drop == IntPtr.Zero) return new ClipboardPreview("Files", "Names unavailable");
                    uint count = DragQueryFile(drop, uint.MaxValue, null, 0);
                    var path = new StringBuilder(32768);
                    if (DragQueryFile(drop, 0, path, (uint)path.Capacity) == 0) return new ClipboardPreview("Files", "Names unavailable");
                    string name = path.ToString();
                    return new ClipboardPreview(count > 1 ? count + " files" : "File",
                        name.Substring(name.LastIndexOf('\\') + 1));
                }
                if (IsClipboardFormatAvailable(UnicodeText))
                {
                    var handle = GetClipboardData(UnicodeText);
                    if (handle == IntPtr.Zero) return new ClipboardPreview("Text", "Preview unavailable");
                    int length = (int)Math.Min(512UL, GlobalSize(handle).ToUInt64() / 2);
                    var ptr = GlobalLock(handle);
                    if (ptr == IntPtr.Zero) return new ClipboardPreview("Text", "Preview unavailable");
                    try
                    {
                        var text = Marshal.PtrToStringUni(ptr, length);
                        int end = text.IndexOf('\0');
                        return FromText(end < 0 ? text : text.Substring(0, end));
                    }
                    finally { GlobalUnlock(handle); }
                }
                if (IsClipboardFormatAvailable(Dib) || IsClipboardFormatAvailable(DibV5) ||
                    IsClipboardFormatAvailable(Bitmap)) return ImagePreview();
                return new ClipboardPreview("Other", "Preview unavailable");
            }
            finally { CloseClipboard(); }
        }
    }
}
