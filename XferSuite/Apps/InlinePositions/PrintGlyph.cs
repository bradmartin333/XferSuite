using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Windows.Forms;
using XferHelper;

namespace XferSuite.Apps.InlinePositions
{
    /// <summary>
    /// Draws the entries of the Fingerprint print list, with each print's stats
    /// </summary>
    internal static class PrintGlyph
    {
        /// <summary>How far the largest rotation in the file turns the picture</summary>
        private const double MaxTurnDegrees = 20;

        /// <summary>The outline of the rotation a removed fit took out, apart from the gray nominal print</summary>
        private static readonly Color RemovedColor = Color.FromArgb(230, 130, 30);

        /// <summary>
        /// A dashed square for the nominal print and a solid square turned by the print's rotation
        /// (exaggerated relative to the largest in the file). The plot reverses both X and Y, which
        /// turns everything by 180°; that keeps the sense of rotation, so the picture matches the plot.
        /// </summary>
        public static void Draw(Graphics g, Rectangle box, double rotation, double maxRotation, Color fore, bool selected)
        {
            DrawPrint(g, box, rotation, double.NaN, maxRotation, fore, selected);
        }

        /// <summary>
        /// The print after its fitted transform is removed: an orange dashed outline turned by the
        /// rotation that was removed, and the solid outline turned by the rotation left, on the
        /// same scale, so the solid outline shows how close to square the correction brings it
        /// </summary>
        public static void DrawCorrected(Graphics g, Rectangle box, double removedRotation, double residualRotation,
            double maxRotation, Color fore, bool selected)
        {
            DrawPrint(g, box, residualRotation, removedRotation, maxRotation, fore, selected);
        }

        private static void DrawPrint(Graphics g, Rectangle box, double rotation, double removedRotation,
            double maxRotation, Color fore, bool selected)
        {
            GraphicsState state = g.Save();
            g.SmoothingMode = SmoothingMode.AntiAlias;
            g.SetClip(box);
            float cx = box.X + (box.Width / 2f);
            float cy = box.Y + (box.Height / 2f);
            float half = Math.Min(box.Width, box.Height) * 0.35f;
            Color faint = selected ? fore : Color.FromArgb(160, 160, 160);

            // Nominal print, smaller than the solid outline so the two don't overlap, with
            // horizontal and vertical lines through the center to judge the turn against
            float inner = half * 0.65f;
            using (Pen nominal = new Pen(faint) { DashStyle = DashStyle.Dash })
            {
                g.DrawRectangle(nominal, cx - inner, cy - inner, inner * 2, inner * 2);
                g.DrawLine(nominal, cx - half, cy, cx + half, cy);
                g.DrawLine(nominal, cx, cy - half, cx, cy + half);
            }

            if (!StatsTable.IsMissing(removedRotation))
                using (Pen removed = new Pen(selected ? fore : RemovedColor) { DashStyle = DashStyle.Dash })
                    DrawOutline(g, cx, cy, half, removedRotation, maxRotation, removed);
            if (!StatsTable.IsMissing(rotation))
                using (Pen print = new Pen(fore, 1.5f))
                    DrawOutline(g, cx, cy, half, rotation, maxRotation, print);
            g.Restore(state);
        }

        /// <summary>The print's outline around the center, turned by the rotation</summary>
        private static void DrawOutline(Graphics g, float cx, float cy, float half, double rotation, double maxRotation, Pen pen)
        {
            double turn = maxRotation > 0 ? MaxTurnDegrees * rotation / maxRotation : 0;
            GraphicsState state = g.Save();
            g.TranslateTransform(cx, cy);
            // Screen Y points down, so a counter-clockwise turn is a negative angle here
            g.RotateTransform((float)-turn);
            g.DrawRectangle(pen, -half, -half, half * 2, half * 2);
            g.Restore(state);
        }

        /// <summary>Draws lines of text top to bottom, starting at the given point</summary>
        public static void DrawLines(Graphics g, Font font, Color color, Point start, params string[] lines)
        {
            int y = start.Y;
            foreach (string line in lines)
            {
                // Keeps the graphics' offset, as when drawing into an off-screen buffer for one entry
                TextRenderer.DrawText(g, line, font, new Point(start.X, y), color,
                    TextFormatFlags.NoPrefix | TextFormatFlags.PreserveGraphicsTranslateTransform | TextFormatFlags.PreserveGraphicsClipping);
                y += font.Height;
            }
        }
    }
}
