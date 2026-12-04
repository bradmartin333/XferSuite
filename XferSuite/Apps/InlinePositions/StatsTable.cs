using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Text;
using System.Windows.Forms;

namespace XferSuite.Apps.InlinePositions
{
    /// <summary>
    /// Fills the summary stats grid on the Fingerprint and Angleprint forms
    /// and copies it as tab-separated text for pasting into Excel
    /// </summary>
    internal static class StatsTable
    {
        /// <summary>Formats a value for the grid, showing a dash when it couldn't be computed</summary>
        public static string Format(double value, string format)
        {
            return double.IsNaN(value) || double.IsInfinity(value) ? "-" : value.ToString(format, CultureInfo.CurrentCulture);
        }

        /// <summary>Replaces the grid's columns and rows. Columns share the grid width.</summary>
        public static void Fill(DataGridView grid, string[] headers, IEnumerable<string[]> rows)
        {
            grid.SuspendLayout();
            grid.Rows.Clear();
            if (grid.Columns.Count != headers.Length
                || !grid.Columns.Cast<DataGridViewColumn>().Select(c => c.HeaderText).SequenceEqual(headers))
            {
                grid.Columns.Clear();
                foreach (string header in headers)
                {
                    int idx = grid.Columns.Add(header, header);
                    grid.Columns[idx].SortMode = DataGridViewColumnSortMode.NotSortable;
                }
            }
            foreach (string[] row in rows)
                grid.Rows.Add(row);
            grid.ClearSelection();
            grid.ResumeLayout();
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
