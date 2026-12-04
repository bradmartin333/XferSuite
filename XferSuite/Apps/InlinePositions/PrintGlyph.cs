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
        /// <summary>Limits on the solid box's size relative to nominal, so it stays visible and inside the picture</summary>
        private const double MinGrowth = 0.1;
        private const double MaxGrowth = 1.6;

        /// <summary>
        /// A dashed square for the nominal print and a solid square turned by the print's rotation
        /// (exaggerated relative to the largest in the file) and grown or shrunk by its scale times
        /// scaleMagnitude. The plot reverses both X and Y, which turns everything by 180°; that keeps
        /// the sense of rotation, so the picture matches the plot.
        /// </summary>
        public static void Draw(Graphics g, Rectangle box, double rotation, double scalePpm, double maxRotation, double scaleMagnitude, Color fore, bool selected)
        {
            GraphicsState state = g.Save();
            g.SmoothingMode = SmoothingMode.AntiAlias;
            g.SetClip(box);
            float cx = box.X + box.Width / 2f;
            float cy = box.Y + box.Height / 2f;
            float half = Math.Min(box.Width, box.Height) * 0.3f;
            Color faint = selected ? fore : Color.FromArgb(160, 160, 160);

            using (Pen nominal = new Pen(faint) { DashStyle = DashStyle.Dash })
                g.DrawRectangle(nominal, cx - half, cy - half, half * 2, half * 2);

            if (!StatsTable.IsMissing(rotation) && !StatsTable.IsMissing(scalePpm))
            {
                double turn = maxRotation > 0 ? MaxTurnDegrees * rotation / maxRotation : 0;
                double growth = Math.Max(MinGrowth, Math.Min(MaxGrowth, 1 + scalePpm * 1e-6 * scaleMagnitude));
                float size = half * (float)growth;
                g.TranslateTransform(cx, cy);
                // Screen Y points down, so a counter-clockwise turn is a negative angle here
                g.RotateTransform((float)-turn);
                using (Pen print = new Pen(fore, 1.5f))
                    g.DrawRectangle(print, -size, -size, size * 2, size * 2);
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
