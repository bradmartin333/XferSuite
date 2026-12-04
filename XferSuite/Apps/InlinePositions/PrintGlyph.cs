using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Windows.Forms;
using XferHelper;

namespace XferSuite.Apps.InlinePositions
{
    /// <summary>
    /// Draws the entries of the Fingerprint and Angleprint print lists, with each print's stats
    /// </summary>
    internal static class PrintGlyph
    {
        /// <summary>How far the largest rotation in the file turns the picture</summary>
        private const double MaxTurnDegrees = 20;
        /// <summary>How much the largest scale in the file grows or shrinks the picture</summary>
        private const double MaxGrowth = 0.25;

        private static readonly Color Accent = Color.FromArgb(40, 70, 160);

        /// <summary>
        /// A dashed square for the nominal print, a solid square turned by the print's rotation and
        /// grown or shrunk by its scale (both exaggerated relative to the largest in the file), and a
        /// line along the major axis. The plot reverses both X and Y, which turns everything by 180°;
        /// that keeps the sense of rotation and the axis direction, so the picture matches the plot.
        /// </summary>
        public static void Draw(Graphics g, Rectangle box, Placement.Summary s, double maxRotation, double maxScale, Color fore, bool selected)
        {
            GraphicsState state = g.Save();
            g.SmoothingMode = SmoothingMode.AntiAlias;
            float cx = box.X + box.Width / 2f;
            float cy = box.Y + box.Height / 2f;
            float half = Math.Min(box.Width, box.Height) * 0.3f;
            Color faint = selected ? fore : Color.FromArgb(160, 160, 160);
            Color accent = selected ? fore : Accent;

            using (Pen nominal = new Pen(faint) { DashStyle = DashStyle.Dash })
                g.DrawRectangle(nominal, cx - half, cy - half, half * 2, half * 2);

            bool hasFit = !StatsTable.IsMissing(s.Rotation) && !StatsTable.IsMissing(s.Scale);
            if (hasFit)
            {
                double turn = maxRotation > 0 ? MaxTurnDegrees * s.Rotation / maxRotation : 0;
                float size = half * (float)(1 + (maxScale > 0 ? MaxGrowth * s.Scale / maxScale : 0));
                g.TranslateTransform(cx, cy);
                // Screen Y points down, so a counter-clockwise turn is a negative angle here
                g.RotateTransform((float)-turn);
                using (Pen print = new Pen(fore, 1.5f))
                    g.DrawRectangle(print, -size, -size, size * 2, size * 2);
                g.ResetTransform();
            }

            if (!StatsTable.IsMissing(s.MajorAxisAngle))
            {
                double rad = s.MajorAxisAngle * Math.PI / 180;
                float reach = Math.Min(box.Width, box.Height) * 0.48f;
                float dx = (float)(Math.Cos(rad) * reach);
                float dy = (float)(Math.Sin(rad) * reach);
                using (Pen axis = new Pen(accent, 2f) { StartCap = LineCap.Round, EndCap = LineCap.Round })
                    g.DrawLine(axis, cx - dx, cy + dy, cx + dx, cy - dy);
            }
            g.Restore(state);
        }

        /// <summary>Draws lines of text top to bottom, starting at the given point</summary>
        public static void DrawLines(Graphics g, Font font, Color color, Point start, params string[] lines)
        {
            int y = start.Y;
            foreach (string line in lines)
            {
                TextRenderer.DrawText(g, line, font, new Point(start.X, y), color, TextFormatFlags.NoPrefix);
                y += font.Height;
            }
        }
    }
}
