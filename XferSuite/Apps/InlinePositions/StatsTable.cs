using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Windows.Forms;

namespace XferSuite.Apps.InlinePositions
{
    /// <summary>Formatting and copying for the per-print stats on the Fingerprint form</summary>
    internal static class StatsTable
    {
        /// <summary>Formats a value, showing a dash when it couldn't be computed</summary>
        public static string Format(double value, string format)
        {
            return IsMissing(value) ? "-" : value.ToString(format, CultureInfo.CurrentCulture);
        }

        public static bool IsMissing(double value) => double.IsNaN(value) || double.IsInfinity(value);

        /// <summary>The largest magnitude among the values that could be computed, or 0 if none could</summary>
        public static double MaxAbs(IEnumerable<double> values)
        {
            double[] present = values.Where(v => !IsMissing(v)).Select(System.Math.Abs).ToArray();
            return present.Length > 0 ? present.Max() : 0;
        }

        /// <summary>
        /// Copies the context lines, a header row, one row per print and, after a blank line,
        /// the notes to the clipboard as tab-separated text for pasting into Excel
        /// </summary>
        public static void CopyToClipboard(IEnumerable<string> context, string[] header, IEnumerable<string[]> rows, IEnumerable<string> notes)
        {
            System.Text.StringBuilder sb = new System.Text.StringBuilder();
            foreach (string line in context)
                sb.AppendLine(line);
            sb.AppendLine(string.Join("\t", header));
            foreach (string[] row in rows)
                sb.AppendLine(string.Join("\t", row));
            sb.AppendLine();
            foreach (string line in notes)
                sb.AppendLine(line);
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
