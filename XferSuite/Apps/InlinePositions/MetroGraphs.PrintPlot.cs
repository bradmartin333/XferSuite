using OxyPlot;
using OxyPlot.Axes;
using OxyPlot.Series;
using OxyPlot.WindowsForms;
using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Drawing;
using System.Linq;
using System.Windows.Forms;
using XferHelper;

namespace XferSuite.Apps.InlinePositions
{
    /// <summary>
    /// The print plot on the Quality tab: placement error vectors, angle error, or a quality
    /// column across the wafer, for the prints picked in the print list
    /// </summary>
    public partial class MetroGraphs
    {
        private float _VectorMagnitude = 1500F;
        [
            Category("User Parameters"),
            Description("Value to multiply position error by in the Vectors plot"),
            DisplayName("Print Vector Magnitude")
        ]
        public float VectorMagnitude
        {
            get => _VectorMagnitude;
            set
            {
                _VectorMagnitude = value;
                MakePrintPlot();
            }
        }

        private float _AngleMagnitude = 2F;
        [
            Category("User Parameters"),
            Description("Value to multiply angle error by for the size of the points in the Angle plot"),
            DisplayName("Print Angle Magnitude")
        ]
        public float AngleMagnitude
        {
            get => _AngleMagnitude;
            set
            {
                _AngleMagnitude = value;
                MakePrintPlot();
            }
        }

        private float _PrintThresholdX = 1.5F;
        [
            Category("User Parameters"),
            Description("Positions with placement error greater than this micron value in the X direction, from the median error when it's removed or from each print's fitted transform when that is removed, are left out of the Vectors and Angle plots and the print list stats"),
            DisplayName("Print Threshold X")
        ]
        public float PrintThresholdX
        {
            get => _PrintThresholdX;
            set
            {
                _PrintThresholdX = value;
                MakePrintPlot();
            }
        }

        private float _PrintThresholdY = 1.5F;
        [
            Category("User Parameters"),
            Description("Positions with placement error greater than this micron value in the Y direction, from the median error when it's removed or from each print's fitted transform when that is removed, are left out of the Vectors and Angle plots and the print list stats"),
            DisplayName("Print Threshold Y")
        ]
        public float PrintThresholdY
        {
            get => _PrintThresholdY;
            set
            {
                _PrintThresholdY = value;
                MakePrintPlot();
            }
        }

        private bool _RemoveMedianError = true;
        [
            Category("User Parameters"),
            Description("Subtract the median placement error from the vectors, and center the print thresholds on it. No effect while Print Remove Fitted Transform is on"),
            DisplayName("Print Remove Median Error")
        ]
        public bool RemoveMedianError
        {
            get => _RemoveMedianError;
            set
            {
                _RemoveMedianError = value;
                MakePrintPlot();
            }
        }

        private bool _RemoveFittedTransform = false;
        [
            Category("User Parameters"),
            Description("Fit each print's shift, rotation and scale to its placement errors within the print thresholds of the print's own median error, and subtract them, so the vectors, pass/fail and the print list show only the error the transform can't explain. Each print's shift is removed with it, so Print Remove Median Error has no effect while this is on"),
            DisplayName("Print Remove Fitted Transform")
        ]
        public bool RemoveFittedTransform
        {
            get => _RemoveFittedTransform;
            set
            {
                _RemoveFittedTransform = value;
                MakePrintPlot();
            }
        }

        private bool _ColorByEntropy = false;
        [
            Category("User Parameters"),
            Description("Color each print in the Quality plot by the entropy of its values for the plot type, from 0 (values all alike) to 1 (spread evenly)"),
            DisplayName("Print Color By Entropy")
        ]
        public bool ColorByEntropy
        {
            get => _ColorByEntropy;
            set
            {
                _ColorByEntropy = value;
                MakePrintPlot();
            }
        }

        private const string Vectors = "Vectors";
        private const string Angle = "Angle";

        /// <summary>Bins for the entropy of one value, such as angle error or a score</summary>
        private const int EntropyBins = 16;

        /// <summary>Bins along each of X and Y error for the entropy of the vectors</summary>
        private const int VectorEntropyBins = 8;

        /// <summary>Vectors, Angle and the quality columns, in the order of the plot type list</summary>
        private string[] _PlotTypes;

        private bool _ResettingPrintList;

        /// <summary>The print list's selection before the click in progress, as the list changes it first</summary>
        private int[] _SelectionBeforeClick = new int[0];
        private bool _Clicking;
        private bool _SelectionChangedInClick;

        /// <summary>Stats of each print, in the order of the print list</summary>
        private Placement.Summary[] _Summaries;
        private double _MaxRotation;

        /// <summary>
        /// Rotation of each print left after removing its fitted transform, in the order of the
        /// print list, or null when the transform isn't removed
        /// </summary>
        private double[] _ResidualRotation;

        /// <summary>Entropy of each print for the plot type, or null when it isn't shown</summary>
        private double[] _Entropy;

        private string PlotType => comboPlotType.SelectedIndex < 0 ? null : _PlotTypes[comboPlotType.SelectedIndex];

        private static string Label(string plotType) => plotType.Replace('_', ' ');

        /// <summary>Lists the plot types, with the first chosen</summary>
        private void AddPlotTypes()
        {
            _PlotTypes = new[] { Vectors, Angle }.Concat(_Quality).ToArray();
            comboPlotType.Items.AddRange(_PlotTypes.Select(Label).ToArray());
            // Before the data is read, so choosing this doesn't plot early
            comboPlotType.SelectedIndex = 0;
        }

        private void ComboPlotType_SelectedIndexChanged(object sender, EventArgs e) => MakePrintPlot();

        /// <summary>Lists the prints of the data, with none selected, so every print is plotted</summary>
        private void ResetPrintList()
        {
            _ResettingPrintList = true;
            PrintList.BeginUpdate();
            PrintList.Items.Clear();
            for (int i = 0; i < _Prints.Count; i++)
                PrintList.Items.Add(string.Format("{0}: {1}", i + 1, _Prints[i]));
            PrintList.EndUpdate();
            _ResettingPrintList = false;
            _SelectionBeforeClick = new int[0];
        }

        /// <summary>The selected prints, or every print when none is selected</summary>
        private List<int> ShownPrints()
        {
            return PrintList.SelectedIndices.Count == 0
                ? Enumerable.Range(0, _Prints.Count).ToList()
                : PrintList.SelectedIndices.Cast<int>().ToList();
        }

        private void PrintList_SelectedIndexChanged(object sender, EventArgs e)
        {
            if (_ResettingPrintList) return;
            if (_Clicking)
            {
                // Redrawn once when the click ends
                _SelectionChangedInClick = true;
                return;
            }
            // Changed from the keyboard
            _SelectionBeforeClick = PrintList.SelectedIndices.Cast<int>().ToArray();
            MakePrintPlot();
        }

        private void PrintList_MouseDown(object sender, MouseEventArgs e)
        {
            // The list has already changed its selection for this click by now
            _Clicking = true;
        }

        /// <summary>
        /// A plain click on empty space, or on the only selected print, clears the selection,
        /// which plots every print again. So does ctrl-clicking the last selected print.
        /// </summary>
        private void PrintList_MouseUp(object sender, MouseEventArgs e)
        {
            if (e.Button == MouseButtons.Left && ModifierKeys == Keys.None)
            {
                int index = PrintList.IndexFromPoint(e.Location);
                bool onItem = index != ListBox.NoMatches && PrintList.GetItemRectangle(index).Contains(e.Location);
                bool wasOnlySelected = _SelectionBeforeClick.Length == 1 && _SelectionBeforeClick[0] == index;
                if (!onItem || wasOnlySelected)
                    PrintList.ClearSelected();
            }

            _Clicking = false;
            int[] selection = PrintList.SelectedIndices.Cast<int>().ToArray();
            bool changed = _SelectionChangedInClick || !selection.SequenceEqual(_SelectionBeforeClick);
            _SelectionChangedInClick = false;
            _SelectionBeforeClick = selection;
            if (changed) MakePrintPlot();
        }

        private void PrintList_DoubleClick(object sender, EventArgs e)
        {
            // Shows every print, as it did before a click could clear the selection
            PrintList.ClearSelected();
        }

        private void MakePrintPlot()
        {
            string type = PlotType;
            if (type == null || _Data == null) return;

            double xErrorMedian = 0;
            double yErrorMedian = 0;
            if (RemoveMedianError && _Data.Length > 0)
            {
                xErrorMedian = Metro.xErrorMedian(_Data);
                yErrorMedian = Metro.yErrorMedian(_Data);
            }

            // Vectors, Angle and the stats use the positions within the print thresholds.
            // A quality column shows every placed position with a value; missing positions
            // are left out, as the files give them 999 in every column.
            Metro.Position[] passing;
            double[] listBefore = _Summaries == null ? null : PrintListValues();
            if (RemoveFittedTransform)
            {
                // Each print's transform is fitted around its own median error, so a shifted print
                // still has positions to fit. The vectors, pass/fail, entropy and the residual stats
                // then use the error the transform leaves, with the thresholds centered on zero.
                IDictionary<string, Metro.Position[]> byPrint = Metro.groupByPrint(_Data);
                Tuple<Placement.Summary, Metro.Position[]>[] removed = _Prints
                    .Select(p => Placement.removePrintFit(PrintThresholdX, PrintThresholdY, Metro.printFrom(byPrint, p)))
                    .ToArray();
                UpdateStats(removed.Select(r => r.Item1));
                passing = removed.SelectMany(r => r.Item2).ToArray();
                xErrorMedian = 0;
                yErrorMedian = 0;
                // The rotation each print has left, for the print list pictures
                _ResidualRotation = removed.Select(r => Placement.summarize(r.Item2).Rotation).ToArray();
            }
            else
            {
                passing = Metro.within(PrintThresholdX, PrintThresholdY, xErrorMedian, yErrorMedian, _Data);
                // Fitted to the passing positions, so failed positions don't skew the stats
                IDictionary<string, Metro.Position[]> passingByPrint = Metro.groupByPrint(passing);
                UpdateStats(_Prints.Select(p => Placement.summarize(Metro.printFrom(passingByPrint, p))));
                _ResidualRotation = null;
            }
            RedrawPrintListIfChanged(listBefore);

            bool isQuality = type != Vectors && type != Angle;
            Metro.Position[] source = isQuality ? Metro.withQuality(type, _Data).Item1 : passing;
            IDictionary<string, Metro.Position[]> sourceByPrint = Metro.groupByPrint(source);
            Metro.Position[][] printData = _Prints.Select(p => Metro.printFrom(sourceByPrint, p)).ToArray();

            // Every print's entropy, not just the shown ones', so a value doesn't change with the selection
            _Entropy = ColorByEntropy ? PrintEntropy(type, printData, xErrorMedian, yErrorMedian) : null;

            List<int> shown = ShownPrints();

            PlotModel model = new PlotModel() { TitleFontSize = 15 };
            OxyPalette palette = OxyPalettes.Viridis(200);
            double entropyMin = 0, entropyMax = 1;
            if (_Entropy != null)
            {
                double[] values = shown.Select(i => _Entropy[i]).Where(v => !double.IsNaN(v)).ToArray();
                if (values.Length > 0)
                {
                    entropyMin = values.Min();
                    entropyMax = values.Max();
                }
                // A color bar needs a range, even when every print has the same entropy
                if (entropyMax - entropyMin < 1e-6)
                {
                    entropyMin -= 0.005;
                    entropyMax += 0.005;
                }
                model.Axes.Add(new LinearColorAxis()
                {
                    Position = AxisPosition.Right,
                    Palette = palette,
                    Title = "Entropy",
                    Minimum = entropyMin,
                    Maximum = entropyMax,
                });
            }

            OxyColor EntropyColor(int print) => PaletteColor(palette, _Entropy[print], entropyMin, entropyMax);
            string EntropyLine(int print) => _Entropy == null ? "" : Environment.NewLine + "Entropy: " + StatsTable.Format(_Entropy[print], "F3");

            if (type == Vectors)
            {
                // One series for every arrow instead of one per arrow, so large prints draw quickly
                ArrowSeries arrows = new ArrowSeries() { LineStyle = LineStyle.Solid, StrokeThickness = 2 };
                foreach (int idx in shown)
                {
                    double[] normError = Metro.normErrorRange(printData[idx], xErrorMedian, yErrorMedian);
                    if (normError.Length == 0) continue;
                    double min = normError.Min();
                    double max = normError.Max();
                    for (int i = 0; i < printData[idx].Length; i++)
                    {
                        OxyColor color = _Entropy != null
                            ? EntropyColor(idx)
                            : ErrorColor(normError[i], min, max);
                        PlotVector(arrows, printData[idx][i], color, xErrorMedian, yErrorMedian,
                            PrintList.Items[idx] + EntropyLine(idx));
                    }
                }
                model.Series.Add(arrows);
            }
            else if (type == Angle)
            {
                // One series for every point instead of one per point, so large prints draw quickly
                MarkerSeries markers = new MarkerSeries();
                foreach (int idx in shown)
                    foreach (Metro.Position pos in printData[idx])
                        markers.AddMarker(pos.X, pos.Y, AngleMagnitude * Math.Abs(pos.AE),
                            _Entropy != null ? EntropyColor(idx) : pos.AE > 0 ? OxyColors.Blue : OxyColors.Red,
                            PrintList.Items[idx] + Environment.NewLine +
                            "Angle Error: " + Math.Round(pos.AE, 6) + EntropyLine(idx));
                model.Series.Add(markers);
            }
            else
            {
                string label = Label(type);
                if (_Entropy == null)
                    model.Axes.Add(new LinearColorAxis()
                    {
                        Position = AxisPosition.Right,
                        Palette = palette,
                        Title = label,
                    });
                ScatterSeries scatter = new ScatterSeries()
                {
                    MarkerType = MarkerType.Circle,
                    MarkerSize = _PointSize,
                    TrackerFormatString = "{1}: {2:0.###}\n{3}: {4:0.###}\n{Tag}",
                };
                foreach (int idx in shown)
                    foreach (Metro.Position pos in printData[idx])
                    {
                        double value = Metro.quality(type, pos);
                        scatter.Points.Add(new ScatterPoint(pos.X, pos.Y, double.NaN, _Entropy != null ? _Entropy[idx] : value)
                        {
                            Tag = PrintList.Items[idx] + Environment.NewLine +
                                label + ": " + value.ToString("0.####") + EntropyLine(idx),
                        });
                    }
                model.Series.Add(scatter);

                double[] values = shown.SelectMany(i => printData[i]).Select(p => Metro.quality(type, p)).ToArray();
                model.Title = values.Length == 0
                    ? "No data"
                    : string.Format("Median {0}: {1}", label, Stats.median(values));
            }

            // Fit the view to the prints being shown, including the tips of any vectors
            Metro.Position[] shownData = shown.SelectMany(i => printData[i]).ToArray();
            IEnumerable<double> xPositions = shownData.Select(p => p.X);
            IEnumerable<double> yPositions = shownData.Select(p => p.Y);
            if (type == Vectors)
            {
                xPositions = xPositions.Concat(shownData.Select(p => p.X + ((p.XE - xErrorMedian) * VectorMagnitude)));
                yPositions = yPositions.Concat(shownData.Select(p => p.Y + ((p.YE - yErrorMedian) * VectorMagnitude)));
            }
            FitRange(xPositions.ToArray(), yPositions.ToArray(), out double xMin, out double xMax, out double yMin, out double yMax);
            AddPositionAxes(model, printPlot, xMin, xMax, yMin, yMax);

            printPlot.Model = model;
        }

        /// <summary>
        /// How spread out each print's values are for the plot type, from 0 (all alike) to 1
        /// (spread evenly). Every print shares the same bins, so prints can be compared.
        /// Vectors use the X and Y errors together, after removing the median error.
        /// </summary>
        private static double[] PrintEntropy(string type, Metro.Position[][] printData, double xErrorMedian, double yErrorMedian)
        {
            if (type == Vectors)
                return Stats.sharedEntropy2D(VectorEntropyBins, printData
                    .Select(d => Tuple.Create(
                        d.Select(p => p.XE - xErrorMedian).ToArray(),
                        d.Select(p => p.YE - yErrorMedian).ToArray()))
                    .ToArray());
            if (type == Angle)
                return Stats.sharedEntropy(EntropyBins, printData.Select(d => d.Select(p => p.AE).ToArray()).ToArray());
            return Stats.sharedEntropy(EntropyBins, printData.Select(d => d.Select(p => Metro.quality(type, p)).ToArray()).ToArray());
        }

        /// <summary>
        /// The smallest range around the given positions, with a small margin. Falls back to
        /// a default range when nothing is shown, such as when every position is filtered out.
        /// </summary>
        private static void FitRange(double[] x, double[] y, out double xMin, out double xMax, out double yMin, out double yMax)
        {
            if (x.Length == 0 || y.Length == 0)
            {
                xMin = yMin = -1;
                xMax = yMax = 1;
                return;
            }
            xMin = x.Min(); xMax = x.Max();
            yMin = y.Min(); yMax = y.Max();
            double margin = Math.Max(0.1, 0.03 * Math.Max(xMax - xMin, yMax - yMin));
            xMin -= margin; xMax += margin;
            yMin -= margin; yMax += margin;
        }

        /// <summary>Keeps every print's stats, in the order of the print list, for the print list and Copy Stats</summary>
        private void UpdateStats(IEnumerable<Placement.Summary> summaries)
        {
            _Summaries = summaries.ToArray();
            _MaxRotation = StatsTable.MaxAbs(_Summaries.Select(s => s.Rotation));
        }

        /// <summary>What the print list shows of each print: its rotation, on the scale of the largest, and the rotation left by a removed fit</summary>
        private double[] PrintListValues()
        {
            IEnumerable<double> values = _Summaries.Select(s => s.Rotation).Append(_MaxRotation);
            return (_ResidualRotation == null ? values : values.Concat(_ResidualRotation)).ToArray();
        }

        /// <summary>
        /// Redraws the print list only when what it shows has changed. A redraw repaints every entry,
        /// which flickers, and changing the selection leaves the stats as they were.
        /// </summary>
        private void RedrawPrintListIfChanged(double[] before)
        {
            // SequenceEqual uses Double.Equals, which counts NaN as equal to NaN, unlike ==.
            // Turning the removed fit on or off changes the number of values.
            if (before == null || !before.SequenceEqual(PrintListValues()))
                PrintList.Invalidate();
        }

        /// <summary>Draws each print with a picture of its rotation, and the rotation</summary>
        private void PrintList_DrawItem(object sender, DrawItemEventArgs e)
        {
            if (e.Index < 0) return;
            // Drawn off-screen and copied in one step, so the entry never shows half drawn
            using (BufferedGraphics buffer = BufferedGraphicsManager.Current.Allocate(e.Graphics, e.Bounds))
            {
                DrawPrintItem(new DrawItemEventArgs(buffer.Graphics, e.Font, e.Bounds, e.Index, e.State, e.ForeColor, e.BackColor));
                buffer.Render(e.Graphics);
            }
        }

        private void DrawPrintItem(DrawItemEventArgs e)
        {
            e.DrawBackground();
            bool selected = (e.State & DrawItemState.Selected) == DrawItemState.Selected;
            Rectangle glyph = new Rectangle(e.Bounds.X + 2, e.Bounds.Y + 2, e.Bounds.Height - 4, e.Bounds.Height - 4);
            string label = PrintList.Items[e.Index].ToString();

            if (_Summaries != null && e.Index < _Summaries.Length)
            {
                Placement.Summary s = _Summaries[e.Index];
                string stats = StatsTable.Format(s.Rotation, "F1") + " µrad";
                Point text = new Point(glyph.Right + 4, e.Bounds.Y + ((e.Bounds.Height - (2 * e.Font.Height)) / 2));
                if (_ResidualRotation != null && e.Index < _ResidualRotation.Length)
                    PrintGlyph.DrawCorrected(e.Graphics, glyph, s.Rotation, _ResidualRotation[e.Index], _MaxRotation, e.ForeColor, selected);
                else
                    PrintGlyph.Draw(e.Graphics, glyph, s.Rotation, _MaxRotation, e.ForeColor, selected);
                PrintGlyph.DrawLines(e.Graphics, e.Font, e.ForeColor, text, label, stats);
            }
            else
            {
                Point text = new Point(glyph.Right + 4, e.Bounds.Y + ((e.Bounds.Height - e.Font.Height) / 2));
                PrintGlyph.DrawLines(e.Graphics, e.Font, e.ForeColor, text, label);
            }
            e.DrawFocusRectangle();
        }

        private void BtnCopyStats_Click(object sender, EventArgs e)
        {
            if (_Summaries == null) return;
            List<string> headers = new List<string>
            {
                "Print", "Region (RR, RC, R, C)", "Rotation (µrad)", "Scale (ppm)", "Major Axis (°)",
                "Residual 3σ X (µm)", "Residual 3σ Y (µm)",
            };
            if (_Entropy != null) headers.Add("Entropy (" + Label(PlotType) + ")");

            StatsTable.CopyToClipboard(
                new string[]
                {
                    "File\t" + Text,
                    "Print Threshold X (µm)\t" + PrintThresholdX,
                    "Print Threshold Y (µm)\t" + PrintThresholdY,
                    "Remove Median Error\t" + RemoveMedianError,
                    "Remove Fitted Transform\t" + RemoveFittedTransform,
                },
                headers.ToArray(),
                _Summaries.Select((s, i) =>
                {
                    List<string> row = new List<string>
                    {
                        (i + 1).ToString(),
                        _Prints[i],
                        StatsTable.Format(s.Rotation, "F1"),
                        StatsTable.Format(s.Scale, "F1"),
                        StatsTable.Format(s.MajorAxisAngle, "F1"),
                        StatsTable.Format(s.ResidualX3Sigma, "F3"),
                        StatsTable.Format(s.ResidualY3Sigma, "F3"),
                    };
                    if (_Entropy != null) row.Add(StatsTable.Format(_Entropy[i], "F3"));
                    return row.ToArray();
                }),
                PrintFooter(false));
        }

        private void BtnSavePlot_Click(object sender, EventArgs e)
        {
            string type = PlotType;
            if (type == null || printPlot.Model == null) return;
            string name = type == Vectors ? "Fingerprint" : type == Angle ? "Angleprint" : type.Replace("_", "");
            if (RemoveFittedTransform && (type == Vectors || type == Angle)) name += "Residual";
            if (_Entropy != null) name += "Entropy";

            using (SaveFileDialog saveFileDialog = new SaveFileDialog())
            {
                saveFileDialog.RestoreDirectory = true;
                saveFileDialog.Title = "Export Plot";
                saveFileDialog.DefaultExt = ".png";
                saveFileDialog.Filter = "png file (*.png)|*.png";
                saveFileDialog.FileName = Text.Replace(".txt", name);
                if (saveFileDialog.ShowDialog() == DialogResult.OK)
                {
                    using (Bitmap bmp = new Bitmap(printPlot.Width, printPlot.Height))
                    {
                        using (Graphics g = Graphics.FromImage(bmp))
                        {
                            g.FillRectangle(Brushes.White, new Rectangle(Point.Empty, bmp.Size));
                            DrawPlot(g, printPlot, new Rectangle(Point.Empty, bmp.Size));
                        }
                        using (Bitmap output = WithFooter(bmp, PrintFooter(true)))
                            output.Save(saveFileDialog.FileName);
                    }
                }
            }
        }

        /// <summary>Adds the arrow for one position</summary>
        private void PlotVector(ArrowSeries arrows, Metro.Position vector, OxyColor color,
            double xErrorMedian, double yErrorMedian, string info)
        {
            double adjusted_xe = (vector.XE - xErrorMedian) * VectorMagnitude;
            double adjusted_ye = (vector.YE - yErrorMedian) * VectorMagnitude;

            var fromP = new DataPoint(vector.X, vector.Y);
            var toP = new DataPoint(vector.X + adjusted_xe, vector.Y + adjusted_ye);

            double radius = Math.Max(Math.Abs(adjusted_xe), Math.Abs(adjusted_ye)) / 3;
            double angle = Math.Atan2(toP.Y - fromP.Y, toP.X - fromP.X);
            double arrowheadAngle = 150 * Math.PI / 180;
            DataPoint arrowheadA = new DataPoint(
                toP.X + (radius * Math.Cos(angle - arrowheadAngle)),
                toP.Y + (radius * Math.Sin(angle - arrowheadAngle))
            );
            DataPoint arrowheadB = new DataPoint(
                toP.X + (radius * Math.Cos(angle + arrowheadAngle)),
                toP.Y + (radius * Math.Sin(angle + arrowheadAngle))
            );

            arrows.AddArrow(fromP, toP, arrowheadA, arrowheadB, color,
                info + Environment.NewLine + (RemoveFittedTransform ? "Residual" : "Error") +
                ": (" + vector.XE + ", " + vector.YE + ")");
        }

        /// <summary>The color of a palette for a value between min and max, or gray for NaN</summary>
        private static OxyColor PaletteColor(OxyPalette palette, double value, double min, double max)
        {
            if (double.IsNaN(value)) return OxyColors.Gray;
            double t = max > min ? (value - min) / (max - min) : 0.5;
            int index = (int)Math.Round(t * (palette.Colors.Count - 1));
            return palette.Colors[Math.Max(0, Math.Min(palette.Colors.Count - 1, index))];
        }

        /// <summary>A vector's color by its error, relative to the smallest and largest in its print</summary>
        private static OxyColor ErrorColor(double error, double min, double max)
        {
            // When every error is the same there is no range to scale by, so use the middle of the color scale
            Color color = Lux2Color(max > min ? (error - max) / (max - min) : 0.5);
            return OxyColor.FromRgb(color.R, color.G, color.B);
        }

        private static Color Lux2Color(double lux)
        {
            lux = Math.Abs(lux);
            double r = 0.5;
            double g = 0.5;
            double b = 0.5;
            double v = 0.75;
            double m = 1 - v;
            double sv = (v - m) / v;
            lux *= 4.0;
            int sextant = (int)lux;
            double fract = lux - sextant;
            double vsf = v * sv * fract;
            double mid1 = m + vsf;
            double mid2 = v - vsf;
            switch (sextant)
            {
                case 0:
                    r = v;
                    g = mid1;
                    b = m;
                    break;
                case 1:
                    r = mid2;
                    g = v;
                    b = m;
                    break;
                case 2:
                    r = m;
                    g = v;
                    b = mid1;
                    break;
                case 3:
                    r = m;
                    g = mid2;
                    b = v;
                    break;
                case 4:
                    r = mid1;
                    g = m;
                    b = v;
                    break;
            }
            return Color.FromArgb(255, Convert.ToByte(r * 255.0f), Convert.ToByte(g * 255.0f), Convert.ToByte(b * 255.0f));
        }
    }
}
