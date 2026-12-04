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
    public partial class Fingerprinting : Form
    {
        private float _VectorMagnitude = 1500F;
        [
            Category("User Parameters"),
            Description("Value to multiply position error by")
        ]
        public float VectorMagnitude
        {
            get => _VectorMagnitude;
            set
            {
                _VectorMagnitude = value;
                MakePlot();
            }
        }

        private float _ThresholdX = 1.5F;
        [
            Category("User Parameters"),
            Description("Positions with placement error greater than this micron value in the X direction will be filtered out of the plotted data"),
            DisplayName("Threshold X")
        ]
        public float ThresholdX
        {
            get => _ThresholdX;
            set
            {
                _ThresholdX = value;
                MakePlot();
            }
        }

        private float _ThresholdY = 1.5F;
        [
            Category("User Parameters"),
            Description("Positions with placement error greater than this micron value in the Y direction will be filtered out of the plotted data"),
            DisplayName("Threshold Y")
        ]
        public float ThresholdY
        {
            get => _ThresholdY;
            set
            {
                _ThresholdY = value;
                MakePlot();
            }
        }

        private bool _ShowEntropy = false;
        [
            Category("User Parameters"),
            Description("Colorize prints based of their statistical entropy relative to each other")
        ]
        public bool ShowEntropy
        {
            get => _ShowEntropy;
            set
            {
                _ShowEntropy = value;
                MakePlot();
            }
        }

        private double _EntropyLowerBound = 0.0;
        [
            Category("User Parameters"),
        ]
        public double EntropyLowerBound
        {
            get => _EntropyLowerBound;
            set
            {
                _EntropyLowerBound = value;
                MakePlot();
            }
        }

        private double _EntropyUpperBound = 1.0;
        [
            Category("User Parameters"),
        ]
        public double EntropyUpperBound
        {
            get => _EntropyUpperBound;
            set
            {
                _EntropyUpperBound = value;
                MakePlot();
            }
        }

        private bool _RemoveMedianError = true;
        [
            Category("User Parameters"),
        ]
        public bool RemoveMedianError
        {
            get => _RemoveMedianError;
            set
            {
                _RemoveMedianError = value;
                MakePlot();
            }
        }

        private float _GraphicScaleMagnitude = 20000F;
        [
            Category("User Parameters"),
            Description("Value to multiply each print's scale by when drawing its picture in the print list. The solid box grows by scale (ppm) x this value / 1,000,000, so at 20000 a scale of 10 ppm draws it 20% larger than the dashed nominal box"),
            DisplayName("Graphic Scale Magnitude")
        ]
        public float GraphicScaleMagnitude
        {
            get => _GraphicScaleMagnitude;
            set
            {
                _GraphicScaleMagnitude = value;
                PrintList.Invalidate();
            }
        }

        public Fingerprinting(Metro.Position[] data)
        {
            InitializeComponent();
            ResizeEnd += Fingerprinting_ResizeEnd;

            _raw = data;
            Tuple<Metro.Position[], Metro.Position[]> _splitData = Metro.missingData(_raw);
            _data = _splitData.Item2;

            string[] indices = Metro.prints(_raw);
            int printIdx = 1;
            int posIdx = 0;
            foreach (string index in indices)
            {
                if (!_prints.Contains(index))
                {
                    _prints.Add(index);
                    PrintList.Items.Add(string.Format("{0}: {1}", printIdx, index));
                    printIdx += 1;
                }
                _raw[posIdx].PrintNum = printIdx;
                posIdx += 1;
            }

            MakePlot();
        }

        private void Fingerprinting_ResizeEnd(object sender, EventArgs e)
        {
            MakePlot();
        }

        private readonly Metro.Position[] _raw; // Gets split into data and missing
        private readonly Metro.Position[] _data; // Gets split into pass and fail
        private bool _PlotAll = true; // On by default
        readonly List<string> _prints = new List<string>();

        private void PrintList_SelectedIndexChanged(object sender, EventArgs e)
        {
            _PlotAll = false;
            MakePlot();
        }

        private void PrintList_DoubleClick(object sender, EventArgs e)
        {
            _PlotAll = true;
            MakePlot();
        }

        private void MakePlot()
        {
            double xErrorMedian = 0;
            double yErrorMedian = 0;
            if (RemoveMedianError)
            {
                xErrorMedian = Metro.xErrorMedian(_data);
                yErrorMedian = Metro.yErrorMedian(_data);
            }

            Metro.rescore(_data, ThresholdX, ThresholdY, xErrorMedian, yErrorMedian);
            Tuple<Metro.Position[], Metro.Position[]> _scoredData = Metro.failData(_data);
            Metro.Position[] plotData = _scoredData.Item2; // Passing positions

            PlotModel vectorPlot = new PlotModel() { TitleFontSize = 15 };

            // Hacky, but fast way of selecting all by default
            List<int> loopSet = new List<int>();
            if (_PlotAll)
            {
                for (int idx = 0; idx < PrintList.Items.Count; idx++)
                {
                    loopSet.Add(idx);
                }
            }
            else
            {
                foreach (int idx in PrintList.SelectedIndices)
                {
                    loopSet.Add(idx);
                }
            }

            IDictionary<string, Metro.Position[]> plotDataByPrint = Metro.groupByPrint(plotData);
            if (!_ShowEntropy)
            {
                foreach (int idx in loopSet)
                {
                    Metro.Position[] printData = Metro.printFrom(plotDataByPrint, _prints[idx]);
                    double[] normError = Metro.normErrorRange(printData, xErrorMedian, yErrorMedian);
                    for (int i = 0; i < printData.Length; i++)
                    {
                        vectorPlot.Series.Add(PlotVector(printData[i], normError, normError[i], xErrorMedian, yErrorMedian, idx));
                    }
                }
            }
            else
            {
                Metro.Position[][] printData = new Metro.Position[_prints.Count()][];
                double[] printEntropy = new double[_prints.Count()];
                foreach (int idx in loopSet)
                {
                    printData[idx] = Metro.printFrom(plotDataByPrint, _prints[idx]);
                    printEntropy[idx] = Metro.nextMagnitudeEntropy(printData[idx], xErrorMedian, yErrorMedian) / 1e10;
                }
                foreach (int idx in loopSet)
                {
                    for (int i = 0; i < printData[idx].Length; i++)
                    {
                        vectorPlot.Series.Add(PlotVector(printData[idx][i], 
                            new double[] { _EntropyLowerBound, _EntropyUpperBound }, printEntropy[idx], xErrorMedian, yErrorMedian, idx));
                    }
                }
            }

            LinearAxis myXaxis = new LinearAxis()
            {
                Position = AxisPosition.Bottom,
                IsAxisVisible = true,
                StartPosition = 1,
                EndPosition = 0,
                IsZoomEnabled = true,
                IsPanEnabled = true,
                Title = "X Position (mm)"
            };

            LinearAxis myYaxis = new LinearAxis()
            {
                Position = AxisPosition.Left,
                IsAxisVisible = true,
                StartPosition = 1,
                EndPosition = 0,
                IsZoomEnabled = true,
                IsPanEnabled = true,
                Title = "Y Position (mm)"
            };

            // Fit the view to the prints being shown, including the tips of their vectors
            Metro.Position[] shown = loopSet.SelectMany(idx => Metro.printFrom(plotDataByPrint, _prints[idx])).ToArray();
            double[] xPositions = shown.Select(p => p.X)
                .Concat(shown.Select(p => p.X + (p.XE - xErrorMedian) * VectorMagnitude)).ToArray();
            double[] yPositions = shown.Select(p => p.Y)
                .Concat(shown.Select(p => p.Y + (p.YE - yErrorMedian) * VectorMagnitude)).ToArray();
            FitRange(xPositions, yPositions, out double xMin, out double xMax, out double yMin, out double yMax);

                double plotAspectRatio = (double)plot.Width / plot.Height;
                double dataAspectRatio = (xMax - xMin) / (yMax - yMin);

                if (dataAspectRatio > plotAspectRatio)
                {
                    double adjustedHeight = (xMax - xMin) / plotAspectRatio;
                    double yMid = (yMax + yMin) / 2;
                    yMin = yMid - adjustedHeight / 2;
                    yMax = yMid + adjustedHeight / 2;
                }
                else
                {
                    double adjustedWidth = (yMax - yMin) * plotAspectRatio;
                    double xMid = (xMax + xMin) / 2;
                    xMin = xMid - adjustedWidth / 2;
                    xMax = xMid + adjustedWidth / 2;
                }

                myXaxis.Minimum = xMin;
                myXaxis.Maximum = xMax;
                myYaxis.Minimum = yMin;
                myYaxis.Maximum = yMax;

            vectorPlot.Axes.Add(myXaxis);
            vectorPlot.Axes.Add(myYaxis);
            plot.Model = vectorPlot;

            UpdateStats(plotDataByPrint);
        }

        /// <summary>
        /// The smallest range around the given positions, with a small margin. Falls back to
        /// a default range when nothing is shown, such as when every position is filtered out.
        /// </summary>
        internal static void FitRange(double[] x, double[] y, out double xMin, out double xMax, out double yMin, out double yMax)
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

        private Placement.Summary[] _Summaries;
        private double _MaxRotation;

        /// <summary>Summarises the plotted (passing) positions of every print for the print list</summary>
        private void UpdateStats(IDictionary<string, Metro.Position[]> plotDataByPrint)
        {
            _Summaries = _prints.Select(p => Placement.summarize(Metro.printFrom(plotDataByPrint, p))).ToArray();
            _MaxRotation = StatsTable.MaxAbs(_Summaries.Select(s => s.Rotation));
            PrintList.Invalidate();
        }

        /// <summary>Draws each print with a picture of its rotation and scale, and the values</summary>
        private void PrintList_DrawItem(object sender, DrawItemEventArgs e)
        {
            if (e.Index < 0) return;
            e.DrawBackground();
            bool selected = (e.State & DrawItemState.Selected) == DrawItemState.Selected;
            Rectangle glyph = new Rectangle(e.Bounds.X + 2, e.Bounds.Y + 2, e.Bounds.Height - 4, e.Bounds.Height - 4);
            string label = PrintList.Items[e.Index].ToString();

            if (_Summaries != null && e.Index < _Summaries.Length)
            {
                Placement.Summary s = _Summaries[e.Index];
                Point text = new Point(glyph.Right + 4, e.Bounds.Y + (e.Bounds.Height - 2 * e.Font.Height) / 2);
                PrintGlyph.Draw(e.Graphics, glyph, s.Rotation, s.Scale, _MaxRotation, GraphicScaleMagnitude, e.ForeColor, selected);
                PrintGlyph.DrawLines(e.Graphics, e.Font, e.ForeColor, text, label,
                    StatsTable.Format(s.Rotation, "F1") + " µrad, " + StatsTable.Format(s.Scale, "F1") + " ppm");
            }
            else
            {
                Point text = new Point(glyph.Right + 4, e.Bounds.Y + (e.Bounds.Height - e.Font.Height) / 2);
                PrintGlyph.DrawLines(e.Graphics, e.Font, e.ForeColor, text, label);
            }
            e.DrawFocusRectangle();
        }

        private void BtnCopyStats_Click(object sender, EventArgs e)
        {
            if (_Summaries == null) return;
            StatsTable.CopyToClipboard(
                new string[]
                {
                    "File\t" + Text,
                    "Threshold X (µm)\t" + ThresholdX,
                    "Threshold Y (µm)\t" + ThresholdY,
                },
                new string[] { "Print", "Region (RR, RC, R, C)", "Rotation (µrad)", "Scale (ppm)", "Major Axis (°)" },
                _Summaries.Select((s, i) => new string[]
                {
                    (i + 1).ToString(),
                    _prints[i],
                    StatsTable.Format(s.Rotation, "F1"),
                    StatsTable.Format(s.Scale, "F1"),
                    StatsTable.Format(s.MajorAxisAngle, "F1"),
                }));
        }

        private LineSeries PlotVector(Metro.Position vector, double[] colorRangeVals, double colorVal, double xErrorMedian, double yErrorMedian, int idx)
        {
            double adjusted_xe = (vector.XE - xErrorMedian) * VectorMagnitude;
            double adjusted_ye = (vector.YE - yErrorMedian) * VectorMagnitude;

            var fromP = new DataPoint(vector.X, vector.Y);
            var toP = new DataPoint(vector.X + adjusted_xe, vector.Y + adjusted_ye);

            double radius = Math.Max(Math.Abs(adjusted_xe), Math.Abs(adjusted_ye)) / 3;
            double angle = Math.Atan2(toP.Y - fromP.Y, toP.X - fromP.X);
            double arrowheadAngle = 150 * Math.PI / 180;
            DataPoint arrowheadA = new DataPoint(
                toP.X + radius * Math.Cos(angle - arrowheadAngle),
                toP.Y + radius * Math.Sin(angle - arrowheadAngle)
            );
            DataPoint arrowheadB = new DataPoint(
                toP.X + radius * Math.Cos(angle + arrowheadAngle),
                toP.Y + radius * Math.Sin(angle + arrowheadAngle)
            );

            Color color = Lux2Color((colorVal - colorRangeVals.Max()) / (colorRangeVals.Max() - colorRangeVals.Min()));
            LineSeries post = new LineSeries() { Color = OxyColor.FromRgb(color.R, color.G, color.B), LineStyle = LineStyle.Solid, StrokeThickness = 0.5 };
            post.TrackerFormatString = post.TrackerFormatString + Environment.NewLine + 
                PrintList.Items[idx].ToString() + Environment.NewLine +
                "Error: (" + vector.XE + ", " + vector.YE + ")" + Environment.NewLine +
                "Color Value: " + Math.Round(colorVal, 6).ToString();
            post.StrokeThickness = 2;
            post.Points.Add(fromP);
            post.Points.Add(toP);
            post.Points.Add(arrowheadA);
            post.Points.Add(arrowheadB);
            post.Points.Add(toP);

            return post;
        }

        public static Color Lux2Color(double lux)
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
                //case 5:
                //    r = v;
                //    g = m;
                //    b = mid2;
                //    break;
            }
            return Color.FromArgb(255, Convert.ToByte(r * 255.0f), Convert.ToByte(g * 255.0f), Convert.ToByte(b * 255.0f));
        }

        private void BtnSavePlot_Click(object sender, EventArgs e)
        {
            using (SaveFileDialog saveFileDialog = new SaveFileDialog())
            {
                saveFileDialog.RestoreDirectory = true;
                saveFileDialog.Title = "Export Fingerprint Plot";
                saveFileDialog.DefaultExt = ".png";
                saveFileDialog.Filter = "png file (*.png)|*.png";
                if (_ShowEntropy)
                {
                    saveFileDialog.FileName = Text.Replace(".txt", "FingerprintEntropy");
                }
                else
                {
                    saveFileDialog.FileName = Text.Replace(".txt", "Fingerprint");
                }
                if (saveFileDialog.ShowDialog() == DialogResult.OK)
                {
                    var pngExporter = new PngExporter { Width = plot.Width, Height = plot.Height };
                    using (Bitmap fg = pngExporter.ExportToBitmap(plot.Model))
                    using (Bitmap bg = new Bitmap(fg.Width, fg.Height))
                    {
                        using (Graphics g = Graphics.FromImage(bg))
                        {
                            g.FillRectangle(Brushes.White, new Rectangle(Point.Empty, bg.Size));
                            g.DrawImage(fg, new Point(0, 0));
                        }
                        bg.Save(saveFileDialog.FileName);
                    }
                }
            }
        }
    }
}
