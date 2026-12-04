using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Linq;
using System.Runtime.InteropServices;
using System.Text;
using System.Windows.Forms;

namespace XferSuite.Apps.InlinePositions
{
    /// <summary>
    /// The stats area below the Fingerprint and Angleprint plots: a print number table, then a
    /// small table per stat with its colour bar beside it (or a compass for axis directions).
    /// The tables share one scrollbar so their rows stay lined up.
    /// </summary>
    internal class StatsView : UserControl
    {
        private const int HeaderHeight = 34;
        private const int RowHeight = 30;
        private const int PrintColumnWidth = 44;

        private readonly TableLayoutPanel _Layout;
        private readonly VScrollBar _Scroll;
        private readonly Panel _ScrollHost;
        private readonly List<DataGridView> _Grids = new List<DataGridView>();
        /// <summary>One per column, null for columns without a colour bar</summary>
        private readonly List<ColorBar> _Bars = new List<ColorBar>();
        private StatsTable.Column[] _Columns;
        private List<KeyValuePair<string, double[]>> _Rows = new List<KeyValuePair<string, double[]>>();
        private bool _Syncing;

        [DllImport("uxtheme.dll", CharSet = CharSet.Unicode)]
        private static extern int SetWindowTheme(IntPtr hWnd, string appName, string idList);

        public StatsView()
        {
            _Layout = new TableLayoutPanel { Dock = DockStyle.Fill, RowCount = 1, Margin = Padding.Empty, Padding = Padding.Empty };
            _Layout.RowStyles.Add(new RowStyle(SizeType.Percent, 100F));
            // Sits below the header row like a grid's own scrollbar
            _Scroll = new VScrollBar { Dock = DockStyle.Fill };
            _Scroll.ValueChanged += (s, e) => ScrollTo(_Scroll.Value);
            // The classic look keeps the track and arrows on screen, where the Windows 11 style
            // shrinks to a thin line until hovered
            _Scroll.HandleCreated += (s, e) => SetWindowTheme(_Scroll.Handle, "", "");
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
                _Bars[i]?.SetRange(column, range);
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

        /// <summary>Lays out the print table, then a table (and colour bar where it has one) for each column</summary>
        private void Build(StatsTable.Column[] columns)
        {
            _Columns = columns;
            _Layout.SuspendLayout();
            _Layout.Controls.Clear();
            _Layout.ColumnStyles.Clear();
            foreach (DataGridView grid in _Grids) grid.Dispose();
            foreach (ColorBar bar in _Bars) bar?.Dispose();
            _Grids.Clear();
            _Bars.Clear();

            _Layout.ColumnCount = 1 + columns.Length + columns.Count(HasBar);
            _Layout.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, PrintColumnWidth));
            int layoutColumn = 0;
            AddGrid("Print", layoutColumn++, true);
            for (int i = 0; i < columns.Length; i++)
            {
                _Layout.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100F / columns.Length));
                // A table right after another table shares its left line with it
                bool afterBar = i > 0 && HasBar(columns[i - 1]);
                DataGridView grid = AddGrid(columns[i].Header, layoutColumn++, afterBar);
                if (columns[i].Shading == StatsTable.Shading.Compass)
                    grid.CellPainting += CompassCell_Painting;

                ColorBar bar = null;
                if (HasBar(columns[i]))
                {
                    _Layout.ColumnStyles.Add(new ColumnStyle(SizeType.AutoSize));
                    bar = new ColorBar { Dock = DockStyle.Fill, Margin = Padding.Empty };
                    _Layout.Controls.Add(bar, layoutColumn++, 0);
                }
                _Bars.Add(bar);
            }
            _Layout.ResumeLayout();
        }

        private static bool HasBar(StatsTable.Column column) => column.Shading != StatsTable.Shading.Compass;

        /// <param name="leftLine">False when the table to the left already draws the line between them</param>
        private DataGridView AddGrid(string header, int column, bool leftLine)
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
            grid.RowTemplate.Height = RowHeight;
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
            return grid;
        }

        /// <summary>
        /// Draws a small compass with a line along the axis direction, then the angle.
        /// The plot's X and Y are both reversed, which turns a direction by 180°, so an axis
        /// (which has a 180° period) is drawn the same way it appears on the plot.
        /// </summary>
        private void CompassCell_Painting(object sender, DataGridViewCellPaintingEventArgs e)
        {
            if (e.RowIndex < 0) return;
            DataGridView grid = (DataGridView)sender;
            int column = _Grids.IndexOf(grid) - 1;
            if (column < 0 || e.RowIndex >= _Rows.Count) return;
            double angle = _Rows[e.RowIndex].Value[column];

            e.Paint(e.CellBounds, DataGridViewPaintParts.Background | DataGridViewPaintParts.Border);
            bool missing = StatsTable.IsMissing(angle);
            string text = missing ? "-" : StatsTable.Format(angle, _Columns[column].Format) + "°";
            Font font = e.CellStyle.Font;
            Size textSize = TextRenderer.MeasureText(text, font);
            int diameter = Math.Min(e.CellBounds.Height - 8, 22);
            const int gap = 6;
            int width = missing ? textSize.Width : diameter + gap + textSize.Width;
            int x = e.CellBounds.X + (e.CellBounds.Width - width) / 2;
            int midY = e.CellBounds.Y + e.CellBounds.Height / 2;

            if (!missing)
            {
                Graphics g = e.Graphics;
                SmoothingMode smoothing = g.SmoothingMode;
                g.SmoothingMode = SmoothingMode.AntiAlias;
                RectangleF circle = new RectangleF(x, midY - diameter / 2f, diameter, diameter);
                float cx = circle.X + diameter / 2f;
                float cy = circle.Y + diameter / 2f;
                float r = diameter / 2f;
                using (Pen guide = new Pen(Color.FromArgb(200, 200, 200)))
                {
                    g.DrawLine(guide, cx - r, cy, cx + r, cy);
                    g.DrawLine(guide, cx, cy - r, cx, cy + r);
                }
                g.DrawEllipse(SystemPens.ControlDark, circle);
                double rad = angle * Math.PI / 180;
                float dx = (float)(Math.Cos(rad) * (r - 1));
                float dy = (float)(Math.Sin(rad) * (r - 1));
                using (Pen axis = new Pen(Color.FromArgb(40, 70, 160), 2f) { StartCap = LineCap.Round, EndCap = LineCap.Round })
                    g.DrawLine(axis, cx - dx, cy + dy, cx + dx, cy - dy);
                g.SmoothingMode = smoothing;
                x += diameter + gap;
            }
            TextRenderer.DrawText(e.Graphics, text, font, new Point(x, midY - textSize.Height / 2), e.CellStyle.ForeColor);
            e.Handled = true;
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
