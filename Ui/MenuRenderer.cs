using System.Drawing;
using System.Drawing.Drawing2D;
using System.Windows.Forms;

namespace ClipClear.Ui
{
    internal sealed class MenuRenderer : ToolStripProfessionalRenderer
    {
        protected override void OnRenderToolStripBackground(ToolStripRenderEventArgs e)
        {
            using (var brush = new SolidBrush(MenuTheme.Background))
            {
                e.Graphics.FillRectangle(brush, e.AffectedBounds);
            }
        }

        protected override void OnRenderToolStripBorder(ToolStripRenderEventArgs e)
        {
        }

        protected override void OnRenderImageMargin(ToolStripRenderEventArgs e)
        {
        }

        protected override void OnRenderMenuItemBackground(ToolStripItemRenderEventArgs e)
        {
            var color = e.Item.Selected && e.Item.Enabled ? MenuTheme.RowHover : MenuTheme.Background;
            using (var brush = new SolidBrush(color))
            {
                e.Graphics.FillRectangle(brush, new Rectangle(Point.Empty, e.Item.Size));
            }
        }

        protected override void OnRenderItemText(ToolStripItemTextRenderEventArgs e)
        {
            var color = Equals(e.Item.Tag, "kind") ? MenuTheme.Accent :
                e.Item.Enabled || Equals(e.Item.Tag, "detail") ? MenuTheme.Text : MenuTheme.DimText;
            TextRenderer.DrawText(e.Graphics, e.Text, e.TextFont, e.TextRectangle, color,
                TextFormatFlags.Left | TextFormatFlags.VerticalCenter | TextFormatFlags.EndEllipsis | TextFormatFlags.NoPrefix);
        }

        protected override void OnRenderItemImage(ToolStripItemImageRenderEventArgs e)
        {
            var image = e.Image;
            if (image == null) return;

            var x = e.ImageRectangle.X;
            var y = (e.Item.Height - image.Height) / 2;
            e.Graphics.DrawImage(image, x, y, image.Width, image.Height);
        }

        protected override void OnRenderItemCheck(ToolStripItemImageRenderEventArgs e)
        {
            var item = e.Item as ToolStripMenuItem;
            if (item == null || !item.Checked) return;

            var r = e.ImageRectangle;
            var points = new[]
            {
                new PointF(r.Left + r.Width * 0.25f, r.Top + r.Height * 0.52f),
                new PointF(r.Left + r.Width * 0.43f, r.Top + r.Height * 0.70f),
                new PointF(r.Left + r.Width * 0.75f, r.Top + r.Height * 0.32f)
            };

            var smoothing = e.Graphics.SmoothingMode;
            e.Graphics.SmoothingMode = SmoothingMode.AntiAlias;
            using (var pen = new Pen(MenuTheme.Accent, 2f))
            {
                e.Graphics.DrawLines(pen, points);
            }
            e.Graphics.SmoothingMode = smoothing;
        }

        protected override void OnRenderArrow(ToolStripArrowRenderEventArgs e)
        {
            var r = e.ArrowRectangle;
            var points = new[]
            {
                new PointF(r.Left + r.Width * 0.35f, r.Top + r.Height * 0.25f),
                new PointF(r.Left + r.Width * 0.70f, r.Top + r.Height * 0.50f),
                new PointF(r.Left + r.Width * 0.35f, r.Top + r.Height * 0.75f)
            };

            var smoothing = e.Graphics.SmoothingMode;
            e.Graphics.SmoothingMode = SmoothingMode.AntiAlias;
            using (var pen = new Pen(MenuTheme.DimText, 1.5f))
            {
                e.Graphics.DrawLines(pen, points);
            }
            e.Graphics.SmoothingMode = smoothing;
        }

        protected override void OnRenderSeparator(ToolStripSeparatorRenderEventArgs e)
        {
            var y = e.Item.Height / 2;
            using (var pen = new Pen(MenuTheme.Separator))
            {
                e.Graphics.DrawLine(pen, 12, y, e.Item.Width - 12, y);
            }
        }
    }
}
