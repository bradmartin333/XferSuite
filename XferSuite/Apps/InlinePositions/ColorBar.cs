using System;
using System.Drawing;
using System.Linq;
using System.Windows.Forms;

namespace XferSuite.Apps.InlinePositions
{
    /// <summary>
    /// A vertical colour bar for one stats column, labelled with the values its colours stand for.
    /// Padding.Top lines the bar up with the first row of the table beside it.
    /// </summary>
    internal class ColorBar : Control
    {
        private const int BarWidth = 12;
        private const int Gap = 3;
        private const int Pad = 4;

        private StatsTable.Column _Column;
        private StatsTable.Range _Range;

        public ColorBar()
        {
            DoubleBuffered = true;
            ResizeRedraw = true;
            BackColor = SystemColors.Control;
            Width = BarWidth + Pad * 2;
        }

        /// <summary>Scales the bar to the column's current range and sizes it to fit its labels</summary>
        public void SetRange(StatsTable.Column column, StatsTable.Range range)
        {
            _Column = column;
            _Range = range;
            int textWidth = Labels().Max(l => TextRenderer.MeasureText(l.Text, Font).Width);
            Width = Pad + BarWidth + Gap + textWidth + Pad;
            Invalidate();
        }

        /// <summary>Values at the top and bottom of the bar</summary>
        private void Ends(out double hi, out double lo)
        {
            switch (_Column.Shading)
            {
                case StatsTable.Shading.Diverging: hi = _Range.MaxAbs; lo = -_Range.MaxAbs; break;
                case StatsTable.Shading.Axis: hi = 90; lo = -90; break;
                default: hi = _Range.Max; lo = _Range.Min; break;
            }
        }

        /// <summary>Tick labels and where they go: 0 for the top, 0.5 for the middle, 1 for the bottom</summary>
        private (string Text, double Position)[] Labels()
        {
            if (_Column == null) return new[] { ("", 0.0) };
            Ends(out double hi, out double lo);
            bool axis = _Column.Shading == StatsTable.Shading.Axis;
            if (!_Range.Any && !axis) return new[] { ("-", 0.0), ("-", 1.0) };

            string unit = axis ? "°" : "";
            string format = axis ? "F0" : _Column.Format;
            var labels = new System.Collections.Generic.List<(string, double)>
            {
                (StatsTable.Format(hi, format) + unit, 0.0),
                (StatsTable.Format(lo, format) + unit, 1.0),
            };
            if (_Column.Shading != StatsTable.Shading.Sequential) labels.Add(("0" + unit, 0.5));
            return labels.ToArray();
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            base.OnPaint(e);
            if (_Column == null) return;
            Graphics g = e.Graphics;
            int top = Padding.Top;
            int bottom = Height - 1;
            if (bottom - top < 10) return;

            // Colour the bar one pixel row at a time with the same mapping as the table
            Ends(out double hi, out double lo);
            for (int y = top; y < bottom; y++)
            {
                double v = hi - (hi - lo) * (y - top) / Math.Max(1, bottom - top - 1);
                using (Pen pen = new Pen(StatsTable.ColorAt(v, _Column.Shading, _Range)))
                    g.DrawLine(pen, Pad, y, Pad + BarWidth - 1, y);
            }
            g.DrawRectangle(SystemPens.ControlDark, Pad, top, BarWidth - 1, bottom - top - 1);

            int textX = Pad + BarWidth + Gap;
            int textHeight = TextRenderer.MeasureText("0", Font).Height;
            foreach (var (text, position) in Labels())
            {
                int y = (int)Math.Round(top + (bottom - top - textHeight) * position);
                TextRenderer.DrawText(g, text, Font, new Point(textX, y), ForeColor);
            }
        }
    }
}
