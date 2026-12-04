using System;
using System.Collections.Generic;
using System.Drawing;
using System.Globalization;
using System.Linq;
using System.Text;
using System.Windows.Forms;

namespace XferSuite.Apps.InlinePositions
{
    /// <summary>
    /// Fills the summary stats grid on the Fingerprint and Angleprint forms, shading each column
    /// so prints can be compared at a glance, and copies it as tab-separated text for Excel
    /// </summary>
    internal static class StatsTable
    {
        /// <summary>How a column's cells are shaded relative to the other rows in that column</summary>
        public enum Shading
        {
            /// <summary>White for the smallest value to amber for the largest</summary>
            Sequential,
            /// <summary>Blue for negative and red for positive, deeper for larger magnitudes</summary>
            Diverging,
            /// <summary>An angle in degrees with a 180° period, so -90 and 90 get the same colour</summary>
            Axis,
        }

        public class Column
        {
            public string Header;
            /// <summary>Short name shown above this column's colour bar</summary>
            public string LegendName;
            public string Format;
            public Shading Shading;

            public Column(string header, string legendName, string format, Shading shading)
            {
                Header = header;
                LegendName = legendName;
                Format = format;
                Shading = shading;
            }
        }

        /// <summary>The range a column's colours are scaled to</summary>
        public struct Range
        {
            public double Min;
            public double Max;
            public double MaxAbs;
            /// <summary>False when the column has no values to shade</summary>
            public bool Any;

            public static Range Of(double[] values)
            {
                double[] present = values.Where(v => !IsMissing(v)).ToArray();
                if (present.Length == 0) return new Range();
                return new Range
                {
                    Min = present.Min(),
                    Max = present.Max(),
                    MaxAbs = present.Max(v => Math.Abs(v)),
                    Any = true,
                };
            }
        }

        private static readonly Color Amber = Color.FromArgb(245, 180, 80);
        private static readonly Color Blue = Color.FromArgb(110, 155, 230);
        private static readonly Color Red = Color.FromArgb(235, 120, 110);

        /// <summary>Formats a value for the grid, showing a dash when it couldn't be computed</summary>
        public static string Format(double value, string format)
        {
            return IsMissing(value) ? "-" : value.ToString(format, CultureInfo.CurrentCulture);
        }

        public static bool IsMissing(double value) => double.IsNaN(value) || double.IsInfinity(value);

        /// <summary>
        /// Replaces the grid's rows with one per print: the print name, then a value for each column.
        /// Columns share the grid width.
        /// </summary>
        public static void Fill(DataGridView grid, ColorbarLegend legend, Column[] columns, List<KeyValuePair<string, double[]>> rows)
        {
            Range[] ranges = new Range[columns.Length];
            for (int i = 0; i < columns.Length; i++)
                ranges[i] = Range.Of(rows.Select(r => r.Value[i]).ToArray());

            string[] headers = new string[] { "Print" }.Concat(columns.Select(c => c.Header)).ToArray();

            grid.SuspendLayout();
            grid.Rows.Clear();
            if (!grid.Columns.Cast<DataGridViewColumn>().Select(c => c.HeaderText).SequenceEqual(headers))
            {
                grid.Columns.Clear();
                foreach (string header in headers)
                {
                    int idx = grid.Columns.Add(header, header);
                    grid.Columns[idx].SortMode = DataGridViewColumnSortMode.NotSortable;
                }
            }

            foreach (KeyValuePair<string, double[]> row in rows)
            {
                object[] cells = new object[headers.Length];
                cells[0] = row.Key;
                for (int i = 0; i < columns.Length; i++)
                    cells[i + 1] = Format(row.Value[i], columns[i].Format);
                grid.Rows.Add(cells);
            }

            for (int i = 0; i < columns.Length; i++)
                for (int r = 0; r < rows.Count; r++)
                    grid.Rows[r].Cells[i + 1].Style.BackColor = ColorAt(rows[r].Value[i], columns[i].Shading, ranges[i]);

            grid.ClearSelection();
            grid.ResumeLayout();
            legend.SetColumns(columns, ranges);
        }

        /// <summary>Background colour for a value, relative to the range of its column</summary>
        public static Color ColorAt(double v, Shading shading, Range range)
        {
            if (IsMissing(v) || !range.Any) return Color.White;
            switch (shading)
            {
                case Shading.Sequential:
                    return range.Max > range.Min ? Blend(Amber, (v - range.Min) / (range.Max - range.Min)) : Color.White;
                case Shading.Diverging:
                    return range.MaxAbs > 0 ? Blend(v < 0 ? Blue : Red, Math.Abs(v) / range.MaxAbs) : Color.White;
                case Shading.Axis:
                    // Map the 180° period onto the full colour wheel
                    double hue = ((v % 180) + 180) % 180 * 2;
                    return Blend(FromHue(hue), 0.6);
                default:
                    return Color.White;
            }
        }

        /// <summary>Mixes white with the colour, keeping text readable at full strength</summary>
        private static Color Blend(Color color, double amount)
        {
            double t = Math.Max(0, Math.Min(1, amount)) * 0.8;
            return Color.FromArgb(
                (int)Math.Round(255 + (color.R - 255) * t),
                (int)Math.Round(255 + (color.G - 255) * t),
                (int)Math.Round(255 + (color.B - 255) * t));
        }

        /// <summary>A soft, fully saturated colour for a hue in degrees</summary>
        private static Color FromHue(double hue)
        {
            double h = hue / 60;
            double x = 1 - Math.Abs(h % 2 - 1);
            double r, g, b;
            if (h < 1) { r = 1; g = x; b = 0; }
            else if (h < 2) { r = x; g = 1; b = 0; }
            else if (h < 3) { r = 0; g = 1; b = x; }
            else if (h < 4) { r = 0; g = x; b = 1; }
            else if (h < 5) { r = x; g = 0; b = 1; }
            else { r = 1; g = 0; b = x; }
            // Pull toward a mid-tone so no hue is too dark behind text
            return Color.FromArgb((int)(90 + r * 165), (int)(90 + g * 165), (int)(90 + b * 165));
        }

        /// <summary>Stops the grid highlighting its first cell when the window first opens</summary>
        public static void ClearSelectionOnShow(DataGridView grid)
        {
            void handler(object sender, EventArgs e)
            {
                if (!grid.Visible) return;
                grid.VisibleChanged -= handler;
                grid.BeginInvoke(new Action(grid.ClearSelection));
            }
            grid.VisibleChanged += handler;
        }

        /// <summary>Copies the context lines and the whole grid to the clipboard as tab-separated text</summary>
        public static void CopyToClipboard(DataGridView grid, IEnumerable<string> context)
        {
            StringBuilder sb = new StringBuilder();
            foreach (string line in context)
                sb.AppendLine(line);
            sb.AppendLine(string.Join("\t", grid.Columns.Cast<DataGridViewColumn>().Select(c => c.HeaderText)));
            foreach (DataGridViewRow row in grid.Rows)
                sb.AppendLine(string.Join("\t", row.Cells.Cast<DataGridViewCell>().Select(c => Convert.ToString(c.Value))));
            try
            {
                // Retry in case another program briefly has the clipboard open
                Clipboard.SetDataObject(sb.ToString(), true, 5, 100);
            }
            catch (System.Runtime.InteropServices.ExternalException)
            {
                MessageBox.Show("The clipboard is in use by another program. Try again.", "Copy Stats");
            }
        }
    }
}
