using System;
using System.Drawing;
using System.Globalization;
using System.Linq;
using System.Windows.Forms;

namespace XferSuite.Apps.InlinePositions
{
    /// <summary>
    /// Column definitions, formatting and colour mapping shared by the stats tables
    /// on the Fingerprint and Angleprint forms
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
            /// <summary>An axis direction in degrees, drawn as a compass instead of shaded</summary>
            Compass,
        }

        public class Column
        {
            public string Header;
            public string Format;
            public Shading Shading;

            public Column(string header, string format, Shading shading)
            {
                Header = header;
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

        /// <summary>Puts text on the clipboard, retrying in case another program briefly has it open</summary>
        public static void SetClipboard(string text)
        {
            if (string.IsNullOrEmpty(text)) return;
            try
            {
                Clipboard.SetDataObject(text, true, 5, 100);
            }
            catch (System.Runtime.InteropServices.ExternalException)
            {
                MessageBox.Show("The clipboard is in use by another program. Try again.", "Copy Stats");
            }
        }
    }
}
