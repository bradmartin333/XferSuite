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
        /// <summary>Fill colour for the scale shading, laid over the picture with transparency</summary>
        private static readonly Color ScaleColor = Color.FromArgb(235, 110, 40);
        /// <summary>Opacity of the fill at or above the maximum scale</summary>
        private const int MaxAlpha = 200;

        /// <summary>
        /// A dashed square for the nominal print and a solid square turned by the print's rotation
        /// (exaggerated relative to the largest in the file) and shaded by the size of its scale:
        /// clear at 0 ppm, strongest at maxScalePpm or above, whatever the sign. The plot reverses
        /// both X and Y, which turns everything by 180°; that keeps the sense of rotation, so the
        /// picture matches the plot.
        /// </summary>
        public static void Draw(Graphics g, Rectangle box, double rotation, double scalePpm, double maxRotation, double maxScalePpm, Color fore, bool selected)
        {
            GraphicsState state = g.Save();
            g.SmoothingMode = SmoothingMode.AntiAlias;
            g.SetClip(box);
            float cx = box.X + box.Width / 2f;
            float cy = box.Y + box.Height / 2f;
            float half = Math.Min(box.Width, box.Height) * 0.35f;
            Color faint = selected ? fore : Color.FromArgb(160, 160, 160);

            bool hasFit = !StatsTable.IsMissing(rotation) && !StatsTable.IsMissing(scalePpm);
            double turn = hasFit && maxRotation > 0 ? MaxTurnDegrees * rotation / maxRotation : 0;
            GraphicsState centred = g.Save();
            g.TranslateTransform(cx, cy);
            // Screen Y points down, so a counter-clockwise turn is a negative angle here
            g.RotateTransform((float)-turn);
            // On a selected entry, a white backing keeps the shading the same colour as unselected entries
            if (selected)
                g.FillRectangle(SystemBrushes.Window, -half, -half, half * 2, half * 2);
            if (hasFit && maxScalePpm > 0)
            {
                double strength = Math.Min(1, Math.Abs(scalePpm) / maxScalePpm);
                using (Brush fill = new SolidBrush(Color.FromArgb((int)Math.Round(MaxAlpha * strength), ScaleColor)))
                    g.FillRectangle(fill, -half, -half, half * 2, half * 2);
            }
            g.Restore(centred);

            // Nominal outline on top of the shading so it stays visible
            using (Pen nominal = new Pen(faint) { DashStyle = DashStyle.Dash })
                g.DrawRectangle(nominal, cx - half, cy - half, half * 2, half * 2);

            if (hasFit)
            {
                g.TranslateTransform(cx, cy);
                g.RotateTransform((float)-turn);
                using (Pen print = new Pen(fore, 1.5f))
                    g.DrawRectangle(print, -half, -half, half * 2, half * 2);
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
