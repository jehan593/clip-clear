using System.Drawing;
using System.Drawing.Text;
using System.IO;
using System.Reflection;
using System.Runtime.InteropServices;

namespace ClipClear.Ui
{
    internal static class MenuTheme
    {
        public static readonly Color Background = Color.FromArgb(0x2E, 0x34, 0x40);
        public static readonly Color RowHover = Color.FromArgb(0x43, 0x4C, 0x5E);
        public static readonly Color Text = Color.FromArgb(0xEC, 0xEF, 0xF4);
        public static readonly Color DimText = Color.FromArgb(0xA0, 0xA9, 0xBA);
        public static readonly Color Separator = Color.FromArgb(0x4C, 0x56, 0x6A);
        public static readonly Color Accent = Color.FromArgb(0x81, 0xA1, 0xC1);

        public const int RowHeight = 26;
        public const int SeparatorHeight = 7;

        private static PrivateFontCollection _fonts;

        public static Font MenuFont { get; private set; }

        public static void LoadFont()
        {
            byte[] data;
            using (var stream = Assembly.GetExecutingAssembly().GetManifestResourceStream("martian_mono_regular.ttf"))
            {
                data = new BinaryReader(stream).ReadBytes((int)stream.Length);
            }

            var ptr = Marshal.AllocCoTaskMem(data.Length);
            try
            {
                Marshal.Copy(data, 0, ptr, data.Length);
                _fonts = new PrivateFontCollection();
                _fonts.AddMemoryFont(ptr, data.Length);
            }
            finally
            {
                Marshal.FreeCoTaskMem(ptr);
            }

            MenuFont = new Font(_fonts.Families[0], 10.5f, FontStyle.Regular, GraphicsUnit.Point);
        }
    }
}
