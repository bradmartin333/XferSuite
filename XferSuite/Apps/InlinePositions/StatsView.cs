using System;
using System.Collections.Generic;
using System.Drawing;
using System.Linq;
using System.Text;
using System.Windows.Forms;

namespace XferSuite.Apps.InlinePositions
{
    /// <summary>
    /// The stats area below the Fingerprint and Angleprint plots: a print number table, then a
    /// small table per stat with its colour bar beside it. The tables share one scrollbar so
    /// their rows stay lined up.
    /// </summary>
    internal class StatsView : UserControl
    {
        private const int HeaderHeight = 34;
        private const int PrintColumnWidth = 44;

        private readonly TableLayoutPanel _Layout;
        private readonly VScrollBar _Scroll;
        private readonly Panel _ScrollHost;
        private readonly List<DataGridView> _Grids = new List<DataGridView>();
        private readonly List<ColorBar> _Bars = new List<ColorBar>();
        private StatsTable.Column[] _Columns;
        private List<KeyValuePair<string, double[]>> _Rows = new List<KeyValuePair<string, double[]>>();
        private bool _Syncing;

        public StatsView()
        {
            _Layout = new TableLayoutPanel { Dock = DockStyle.Fill, RowCount = 1, Margin = Padding.Empty, Padding = Padding.Empty };
            _Layout.RowStyles.Add(new RowStyle(SizeType.Percent, 100F));
            // Sits below the header row like a grid's own scrollbar
            _Scroll = new VScrollBar { Dock = DockStyle.Fill };
            _Scroll.ValueChanged += (s, e) => ScrollTo(_Scroll.Value);
            _ScrollHost = new Panel
            {
                Dock = DockStyle.Right,
                Width = SystemInformation.VerticalScrollBarWidth,
                Padding = new Padding(0, HeaderHeight, 0, 0),
                Visible = false,
            };
            _ScrollHost.Controls.Add(_Scroll);
            Controls.Add(_Layout);
            Controls.Add(_ScrollHost);
        }

        /// <summary>
        /// Shows one row per print: the print's label, then a value for each column.
        /// Each column is shaded relative to its own values.
        /// </summary>
        public void Fill(StatsTable.Column[] columns, List<KeyValuePair<string, double[]>> rows)
        {
            if (columns != _Columns) Build(columns);
            _Rows = rows;

            _Layout.SuspendLayout();
            Fill(_Grids[0], rows.Select(r => r.Key).ToArray(), _ => Color.White);
            for (int i = 0; i < columns.Length; i++)
            {
                StatsTable.Column column = columns[i];
                double[] values = rows.Select(r => r.Value[i]).ToArray();
                StatsTable.Range range = StatsTable.Range.Of(values);
                Fill(_Grids[i + 1], values.Select(v => StatsTable.Format(v, column.Format)).ToArray(),
                    r => StatsTable.ColorAt(values[r], column.Shading, range));
                _Bars[i].SetRange(column, range);
            }
            _Layout.ResumeLayout();
            UpdateScroll();
        }

        private static void Fill(DataGridView grid, string[] cells, Func<int, Color> color)
        {
            grid.Rows.Clear();
            for (int r = 0; r < cells.Length; r++)
            {
                int idx = grid.Rows.Add(cells[r]);
                DataGridViewCellStyle style = grid.Rows[idx].Cells[0].Style;
                style.BackColor = color(r);
                // Selecting a cell keeps its shading visible
                style.SelectionBackColor = style.BackColor;
                style.SelectionForeColor = grid.DefaultCellStyle.ForeColor;
            }
            grid.ClearSelection();
        }

        /// <summary>Lays out the print table, then a table and colour bar for each column</summary>
        private void Build(StatsTable.Column[] columns)
        {
            _Columns = columns;
            _Layout.SuspendLayout();
            _Layout.Controls.Clear();
            _Layout.ColumnStyles.Clear();
            foreach (DataGridView grid in _Grids) grid.Dispose();
            foreach (ColorBar bar in _Bars) bar.Dispose();
            _Grids.Clear();
            _Bars.Clear();

            _Layout.ColumnCount = 1 + columns.Length * 2;
            _Layout.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, PrintColumnWidth));
            AddGrid("Print", 0, true);
            for (int i = 0; i < columns.Length; i++)
            {
                _Layout.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100F / columns.Length));
                _Layout.ColumnStyles.Add(new ColumnStyle(SizeType.AutoSize));
                // The first stat table shares its left line with the print table
                AddGrid(columns[i].Header, 1 + i * 2, i > 0);
                ColorBar bar = new ColorBar { Dock = DockStyle.Fill, Margin = Padding.Empty };
                _Bars.Add(bar);
                _Layout.Controls.Add(bar, 2 + i * 2, 0);
            }
            _Layout.ResumeLayout();
        }

        /// <param name="leftLine">False when the table to the left already draws the line between them</param>
        private void AddGrid(string header, int column, bool leftLine)
        {
            DataGridView grid = new DataGridView
            {
                Dock = DockStyle.Fill,
                Margin = Padding.Empty,
                ReadOnly = true,
                AllowUserToAddRows = false,
                AllowUserToDeleteRows = false,
                AllowUserToResizeRows = false,
                AllowUserToResizeColumns = false,
                RowHeadersVisible = false,
                ScrollBars = ScrollBars.None,
                AutoSizeColumnsMode = DataGridViewAutoSizeColumnsMode.Fill,
                // No outer box and no white area below the last row, just the cell gridlines
                BorderStyle = BorderStyle.None,
                BackgroundColor = SystemColors.Control,
                // Same header height everywhere so rows line up across the tables
                ColumnHeadersHeightSizeMode = DataGridViewColumnHeadersHeightSizeMode.DisableResizing,
                ColumnHeadersHeight = HeaderHeight,
            };
            DataGridViewAdvancedCellBorderStyle lineLeft = leftLine
                ? DataGridViewAdvancedCellBorderStyle.Single
                : DataGridViewAdvancedCellBorderStyle.None;
            grid.AdvancedCellBorderStyle.Left = lineLeft;
            grid.AdvancedCellBorderStyle.Right = DataGridViewAdvancedCellBorderStyle.Single;
            grid.AdvancedCellBorderStyle.Top = DataGridViewAdvancedCellBorderStyle.None;
            grid.AdvancedCellBorderStyle.Bottom = DataGridViewAdvancedCellBorderStyle.Single;
            grid.AdvancedColumnHeadersBorderStyle.Left = lineLeft;
            grid.AdvancedColumnHeadersBorderStyle.Right = DataGridViewAdvancedCellBorderStyle.Single;
            grid.AdvancedColumnHeadersBorderStyle.Top = DataGridViewAdvancedCellBorderStyle.Single;
            grid.AdvancedColumnHeadersBorderStyle.Bottom = DataGridViewAdvancedCellBorderStyle.Single;
            grid.ColumnHeadersDefaultCellStyle.WrapMode = DataGridViewTriState.True;
            grid.ColumnHeadersDefaultCellStyle.Alignment = DataGridViewContentAlignment.MiddleCenter;
            grid.DefaultCellStyle.Alignment = DataGridViewContentAlignment.MiddleCenter;
            int idx = grid.Columns.Add(header, header);
            grid.Columns[idx].SortMode = DataGridViewColumnSortMode.NotSortable;
            grid.MouseWheel += Grid_MouseWheel;
            grid.Scroll += Grid_Scroll;
            grid.VisibleChanged += (s, e) => { if (grid.Visible) grid.BeginInvoke(new Action(grid.ClearSelection)); };
            _Grids.Add(grid);
            _Layout.Controls.Add(grid, column, 0);
        }

        protected override void OnResize(EventArgs e)
        {
            base.OnResize(e);
            UpdateScroll();
        }

        /// <summary>Shows the shared scrollbar only when there are more prints than fit</summary>
        private void UpdateScroll()
        {
            if (_Grids.Count == 0) return;
            int rows = _Rows.Count;
            int visible = Math.Max(1, _Grids[0].DisplayedRowCount(false));
            if (rows > visible)
            {
                _Scroll.Maximum = rows - 1;
                _Scroll.LargeChange = visible;
                _Scroll.SmallChange = 1;
                _ScrollHost.Visible = true;
                if (_Scroll.Value > MaxFirstRow()) _Scroll.Value = MaxFirstRow();
            }
            else
            {
                _ScrollHost.Visible = false;
                _Scroll.Value = 0;
            }
            ScrollTo(_Scroll.Value);
        }

        private int MaxFirstRow() => Math.Max(0, _Scroll.Maximum - _Scroll.LargeChange + 1);

        private void Grid_MouseWheel(object sender, MouseEventArgs e)
        {
            if (!_ScrollHost.Visible) return;
            int lines = -e.Delta / 120 * SystemInformation.MouseWheelScrollLines;
            _Scroll.Value = Math.Max(0, Math.Min(MaxFirstRow(), _Scroll.Value + lines));
            if (e is HandledMouseEventArgs handled) handled.Handled = true;
        }

        /// <summary>Keeps the other tables in step if one scrolls itself, such as by keyboard</summary>
        private void Grid_Scroll(object sender, ScrollEventArgs e)
        {
            if (_Syncing || e.ScrollOrientation != ScrollOrientation.VerticalScroll) return;
            int first = ((DataGridView)sender).FirstDisplayedScrollingRowIndex;
            if (first < 0) return;
            if (_ScrollHost.Visible) _Scroll.Value = Math.Min(MaxFirstRow(), first);
            else ScrollTo(first);
        }

        private void ScrollTo(int first)
        {
            if (_Syncing) return;
            _Syncing = true;
            try
            {
                foreach (DataGridView grid in _Grids)
                    if (grid.Rows.Count > first && grid.FirstDisplayedScrollingRowIndex != first)
                        grid.FirstDisplayedScrollingRowIndex = first;
            }
            finally
            {
                _Syncing = false;
            }
        }

        /// <summary>Copies the context lines and the stats as tab-separated text for pasting into Excel</summary>
        public void CopyToClipboard(IEnumerable<string> context)
        {
            if (_Columns == null) return;
            StringBuilder sb = new StringBuilder();
            foreach (string line in context)
                sb.AppendLine(line);
            sb.AppendLine(string.Join("\t", new[] { "Print" }.Concat(_Columns.Select(c => c.Header))));
            foreach (KeyValuePair<string, double[]> row in _Rows)
                sb.AppendLine(string.Join("\t", new[] { row.Key }.Concat(
                    _Columns.Select((c, i) => StatsTable.Format(row.Value[i], c.Format)))));
            StatsTable.SetClipboard(sb.ToString());
        }
    }
}
