using System;
using System.Drawing;
using System.Windows.Forms;

namespace XferSuite.Apps.InlinePositions
{
    /// <summary>
    /// Vertical colour bars beside the stats table, one per column in the same order,
    /// each labelled with the values its colours stand for
    /// </summary>
    public class ColorbarLegend : Control
    {
        private const int SlotWidth = 62;
        private const int BarWidth = 14;
        private const int Pad = 6;
        private const int TitleHeight = 18;

        private StatsTable.Column[] _Columns = new StatsTable.Column[0];
        private StatsTable.Range[] _Ranges = new StatsTable.Range[0];

        public ColorbarLegend()
        {
            DoubleBuffered = true;
            ResizeRedraw = true;
            BackColor = SystemColors.Window;
        }

        /// <summary>Shows a bar for each column, scaled to that column's range</summary>
        internal void SetColumns(StatsTable.Column[] columns, StatsTable.Range[] ranges)
        {
            _Columns = columns;
            _Ranges = ranges;
            Width = Pad * 2 + columns.Length * SlotWidth;
            Invalidate();
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            base.OnPaint(e);
            Graphics g = e.Graphics;
            int top = TitleHeight + 4;
            int bottom = Height - Pad;
            if (bottom - top < 10) return;

            for (int i = 0; i < _Columns.Length; i++)
            {
                StatsTable.Column column = _Columns[i];
                StatsTable.Range range = _Ranges[i];
                int x = Pad + i * SlotWidth;
                TextRenderer.DrawText(g, column.LegendName, Font, new Point(x, 2), ForeColor);

                // Values at the top, middle and bottom of the bar
                double hi, lo;
                switch (column.Shading)
                {
                    case StatsTable.Shading.Diverging: hi = range.MaxAbs; lo = -range.MaxAbs; break;
                    case StatsTable.Shading.Axis: hi = 90; lo = -90; break;
                    default: hi = range.Max; lo = range.Min; break;
                }

                // Colour the bar one pixel row at a time with the same mapping as the table
                for (int y = top; y < bottom; y++)
                {
                    double v = hi - (hi - lo) * (y - top) / Math.Max(1, bottom - top - 1);
                    using (Pen pen = new Pen(StatsTable.ColorAt(v, column.Shading, range)))
                        g.DrawLine(pen, x, y, x + BarWidth - 1, y);
                }
                g.DrawRectangle(SystemPens.ControlDark, x, top, BarWidth - 1, bottom - top - 1);

                string format = column.Shading == StatsTable.Shading.Axis ? "F0" : column.Format;
                bool any = range.Any || column.Shading == StatsTable.Shading.Axis;
                string hiText = any ? StatsTable.Format(hi, format) : "-";
                string loText = any ? StatsTable.Format(lo, format) : "-";
                int textX = x + BarWidth + 2;
                Size size = TextRenderer.MeasureText("0", Font);
                TextRenderer.DrawText(g, hiText, Font, new Point(textX, top), ForeColor);
                TextRenderer.DrawText(g, loText, Font, new Point(textX, bottom - size.Height), ForeColor);
                if (any && column.Shading != StatsTable.Shading.Sequential)
                    TextRenderer.DrawText(g, "0", Font, new Point(textX, (top + bottom - size.Height) / 2), ForeColor);
            }
        }
    }
}
