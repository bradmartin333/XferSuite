using OxyPlot;
using OxyPlot.Axes;
using OxyPlot.Series;
using OxyPlot.WindowsForms;
using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Drawing;
using System.IO;
using System.Linq;
using System.Windows.Forms;
using XferHelper;

namespace XferSuite.Apps.InlinePositions
{
    /// <summary>
    /// Simple, Oxyplot driven graphs generated from
    /// Inlinepositions data that is parsed by F#
    /// </summary>
    public partial class MetroGraphs : Form
    {
        private float _TargetSigma = 1.5F;
        [
            Category("User Parameters"),
            Description("Print 3 Sigma values above this will be marked red"),
            DisplayName("Target 3 Sigma")
        ]
        public float TargetSigma
        {
            get => _TargetSigma;
            set
            {
                _TargetSigma = value;
                MakePlots();
            }
        }

        private float _TargetYield = 98F;
        [
            Category("User Parameters"),
            Description("Print %Yield below this will be marked red"),
            DisplayName("Target %Yield")
        ]
        public float TargetYield
        {
            get => _TargetYield;
            set
            {
                _TargetYield = value;
                MakePlots();
            }
        }

        private float _ThresholdX = 10F;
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
                MakePlots();
            }
        }

        private float _ThresholdY = 10F;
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
                MakePlots();
            }
        }

        private int _NumBins = 50;
        [
            Category("User Parameters"),
            Description("Number of bins in histogram plots"),
            DisplayName("Histogram Bin Count")
        ]
        public int NumBins
        {
            get => _NumBins;
            set
            {
                _NumBins = value;
                MakePlots();
            }
        }

        private int _PointSize = 1;
        [
            Category("User Parameters"),
            Description("Size of points in scatterplot"),
        ]
        public int PointSize
        {
            get => _PointSize;
            set
            {
                _PointSize = value;
                MakePlots();
            }
        }

        private readonly string _Path;
        private Metro.Position[] _Raw; // gets split into data and missing
        private Metro.Position[] _Data; // gets split into pass and fail
        private Metro.Position[] _Missing;
        private Metro.Position[] _Pass;
        private Metro.Position[] _Fail;
        private IDictionary<string, Metro.Position[]> _RawByPrint;
        private IDictionary<string, Metro.Position[]> _PassByPrint;
        readonly List<string> _Prints = new List<string>();

        /// <summary>The data filter field for each quality column</summary>
        private static readonly Dictionary<string, string> QualityFilterFields = new Dictionary<string, string>
        {
            { "Target_Score", "TScore" },
            { "Target_Contrast", "TContrast" },
            { "Source_Score", "SScore" },
            { "Source_Contrast", "SContrast" },
        };

        /// <summary>The quality columns the file has, in the order of the Quality tab's list</summary>
        private readonly string[] _Quality;

        public MetroGraphs(string path)
        {
            InitializeComponent();

            _Path = path;
            Metro.ReadResult result = Metro.read(_Path);
            _Raw = result.Positions;
            _Quality = result.Quality;

            if (_Quality.Length == 0)
                tabControl.TabPages.Remove(tabPageQuality);
            else
            {
                foreach (string column in _Quality)
                {
                    comboQuality.Items.Add(column.Replace('_', ' '));
                    Field.Items.Add(QualityFilterFields[column]);
                }
                // Set before the data is plotted, so this doesn't plot it early
                comboQuality.SelectedIndexChanged -= ComboQuality_SelectedIndexChanged;
                comboQuality.SelectedIndex = 0;
                comboQuality.SelectedIndexChanged += ComboQuality_SelectedIndexChanged;
            }

            _ = InitializeData();
            Utility.ResizeRedraw.Attach(this, () =>
            {
                MakeScatterPlot();
                MakeQualityPlots();
            });

            if (result.Skipped > 0)
                Shown += (sender, e) => MessageBox.Show(
                    $"Skipped {result.Skipped} row{(result.Skipped == 1 ? "" : "s")} that could not be read. " +
                    "The file may still be being written, or have damaged rows.",
                    "XferSuite");
        }

        private bool InitializeData()
        {
            Tuple<Metro.Position[], Metro.Position[]> _splitData = Metro.missingData(_Raw);
            _Data = _splitData.Item2;
            _Missing = _splitData.Item1;

            // Rebuild the print list from scratch so filtered-out prints don't linger
            _Prints.Clear();
            foreach (string index in Metro.prints(_Raw))
                if (!_Prints.Contains(index))
                    _Prints.Add(index);

            _RawByPrint = Metro.groupByPrint(_Raw);
            MakePlots();

            return true;
        }

        private void MakePlots()
        {
            Metro.rescore(_Data, ThresholdX, ThresholdY, 0, 0);
            MakeScatterPlot();
            MakeErrorScatterPlot();
            MakeHistograms();
            MakeErrorPlots();
            MakeSigmaPlots();
            MakeYieldPlot();
            MakeQualityPlots();
        }

        private void ComboQuality_SelectedIndexChanged(object sender, EventArgs e) => MakeQualityPlots();

        /// <summary>
        /// A wafer map coloured by the chosen quality column, and that column against
        /// placement error, to see whether poorly found images explain the outliers
        /// </summary>
        private void MakeQualityPlots()
        {
            if (_Quality.Length == 0 || comboQuality.SelectedIndex < 0) return;
            string column = _Quality[comboQuality.SelectedIndex];
            string label = column.Replace('_', ' ');

            // Missing positions are left out: the files give them 999 in every column
            var mapData = Metro.withQuality(column, _Data);
            Metro.Position[] mapped = mapData.Item1;
            double[] mapValues = mapData.Item2;

            PlotModel map = new PlotModel() { TitleFontSize = 15 };
            map.Axes.Add(new LinearColorAxis()
            {
                Position = AxisPosition.Right,
                Palette = OxyPalettes.Viridis(200),
                Title = label,
            });
            ScatterSeries mapSeries = new ScatterSeries()
            {
                MarkerType = MarkerType.Circle,
                MarkerSize = _PointSize,
                TrackerFormatString = "{1}: {2:0.###}\n{3}: {4:0.###}\n" + label + ": {Value:0.####}",
            };
            double[] x = Metro.xPos(mapped);
            double[] y = Metro.yPos(mapped);
            for (int i = 0; i < mapped.Length; i++)
                mapSeries.Points.Add(new ScatterPoint(x[i], y[i], double.NaN, mapValues[i]));
            map.Series.Add(mapSeries);
            AddPositionAxes(map, qualityMapPlot);
            map.Title = mapped.Length == 0
                ? "No data"
                : string.Format("Median {0}: {1}", label, Stats.median(mapValues));
            qualityMapPlot.Model = map;

            qualityErrorPlot.Model = MakeQualityErrorPlot(column, label);
        }

        private const int QualityBinCount = 10;

        /// <summary>Lowest error distance drawn, so the log axis can show positions placed exactly</summary>
        private const double MinErrorDistance = 0.01;

        /// <summary>
        /// Box plots of the placement error of the placed positions, split into bins by the
        /// quality column, lowest values on the left. Each bin is labelled with its range and
        /// the number of its positions that fail the thresholds.
        /// </summary>
        private PlotModel MakeQualityErrorPlot(string column, string label)
        {
            PlotModel model = new PlotModel() { TitleFontSize = 15 };
            Metro.QualityBin[] bins = Metro.qualityBins(column, QualityBinCount, _Data);
            if (bins.Length == 0)
            {
                model.Title = "No data";
                return model;
            }

            BoxPlotSeries series = new BoxPlotSeries()
            {
                Fill = OxyColor.FromAColor(120, OxyColors.SteelBlue),
                Stroke = OxyColors.Black,
                OutlierSize = 2,
                BoxWidth = 0.6,
            };
            CategoryAxis categories = new CategoryAxis()
            {
                Position = AxisPosition.Bottom,
                Title = label + " (equal-sized bins)",
                Angle = 0,
            };

            string format = column.EndsWith("Score") ? "0.000" : "0.0";
            for (int i = 0; i < bins.Length; i++)
            {
                Metro.QualityBin bin = bins[i];
                double[] distances = Metro.errorDistance(bin.Positions).Select(d => Math.Max(d, MinErrorDistance)).ToArray();
                Stats.BoxSummary box = Stats.box(distances);
                int fails = Metro.failData(bin.Positions).Item1.Length;

                series.Items.Add(new BoxPlotItem(i, box.LowerWhisker, box.Q1, box.Median, box.Q3, box.UpperWhisker)
                {
                    Outliers = box.Outliers.ToList(),
                    Tag = string.Format("{0} positions, {1} fail", bin.Positions.Length, fails),
                });
                // A count, not a percentage: the bins are the same size, and one fail in
                // thousands of positions would round to 0%
                categories.Labels.Add(string.Format("{0} to\n{1}\n{2} fail", bin.Low.ToString(format), bin.High.ToString(format), fails));
            }
            series.TrackerFormatString += Environment.NewLine + "{Tag}";

            model.Series.Add(series);
            model.Axes.Add(categories);
            model.Axes.Add(new LogarithmicAxis()
            {
                Position = AxisPosition.Left,
                Title = "Error Distance (microns)",
                MajorGridlineStyle = LineStyle.Dot,
            });
            model.Title = string.Format("Placement Error by {0}", label);
            return model;
        }

        private void MakeScatterPlot()
        {
            Tuple<Metro.Position[], Metro.Position[]> _scoredData = Metro.failData(_Data);
            _Pass = _scoredData.Item2;
            _Fail = _scoredData.Item1;
            _PassByPrint = Metro.groupByPrint(_Pass);

            PlotModel scatter = new PlotModel() { TitleFontSize = 15 };
            double[] passX = Metro.xPos(_Pass);
            double[] passY = Metro.yPos(_Pass);
            ScatterSeries passSeries = new ScatterSeries() { MarkerFill = OxyColors.Green, MarkerSize = _PointSize };
            for (int i = 0; i < _Pass.Length; i++)
            {
                passSeries.Points.Add(new ScatterPoint(passX[i], passY[i]));
            }
            scatter.Series.Add(passSeries);

            double[] failX = Metro.xPos(_Fail);
            double[] failY = Metro.yPos(_Fail);
            ScatterSeries failSeries = new ScatterSeries() { MarkerFill = OxyColors.Gold, MarkerSize = _PointSize };
            for (int i = 0; i < _Fail.Length; i++)
            {
                failSeries.Points.Add(new ScatterPoint(failX[i], failY[i]));
            }
            scatter.Series.Add(failSeries);

            double[] missingX = Metro.xPos(_Missing);
            double[] missingY = Metro.yPos(_Missing);
            ScatterSeries missingSeries = new ScatterSeries() { MarkerFill = OxyColors.Red, MarkerSize = _PointSize };
            for (int i = 0; i < _Missing.Length; i++)
            {
                missingSeries.Points.Add(new ScatterPoint(missingX[i], missingY[i]));
            }
            scatter.Series.Add(missingSeries);

            AddPositionAxes(scatter, scatterPlot);
            scatter.Title = string.Format("{0} Pass   {1} Fail   {2} Missing", _scoredData.Item2.Length, _scoredData.Item1.Length, _Missing.Length);
            scatterPlot.Model = scatter;
        }

        /// <summary>
        /// Adds X and Y position axes that fit the positions that weren't missing, with the
        /// same scale on both, so the wafer isn't stretched to the shape of the plot
        /// </summary>
        private void AddPositionAxes(PlotModel model, PlotView view)
        {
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

            var xPositions = Metro.xPos(_Data);
            var yPositions = Metro.yPos(_Data);
            // Fall back to a default range when every position is missing or filtered out
            var xMin = xPositions.Length > 0 ? xPositions.Min() - 1 : -1;
            var xMax = xPositions.Length > 0 ? xPositions.Max() + 1 : 1;
            var yMin = yPositions.Length > 0 ? yPositions.Min() - 1 : -1;
            var yMax = yPositions.Length > 0 ? yPositions.Max() + 1 : 1;

            double plotAspectRatio = (double)view.Width / view.Height;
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

            model.Axes.Add(myXaxis);
            model.Axes.Add(myYaxis);
        }

        private void MakeErrorScatterPlot()
        {
            PlotModel errorScatter = new PlotModel() { TitleFontSize = 15 };
            double[] errorX = Metro.xError(_Pass);
            double[] errorY = Metro.yError(_Pass);
            ScatterSeries errorScatterSeries = new ScatterSeries() { MarkerType = MarkerType.Circle, MarkerFill = OxyColors.Blue, MarkerSize = 1 };
            for (int i = 0; i < _Pass.Length; i++)
            {
                errorScatterSeries.Points.Add(new ScatterPoint(errorX[i], errorY[i]));
            }
            errorScatter.Series.Add(errorScatterSeries);

            LinearAxis myXaxis = new LinearAxis()
            {
                Position = AxisPosition.Bottom,
                Title = "X Error Distance (microns)"
            };
            LinearAxis myYaxis = new LinearAxis()
            {
                Position = AxisPosition.Left,
                Title = "Y Error Distance (microns)"
            };

            errorScatter.Axes.Add(myXaxis);
            errorScatter.Axes.Add(myYaxis);

            if (_Raw.Length == 0)
                errorScatter.Title = "No data";
            else
            {
                float FYld = _Pass.Length / (float) _Raw.Length;
                float PYld = (_Pass.Length + _Fail.Length) / (float) _Raw.Length;
                errorScatter.Title = string.Format("Func. Yield: {0}   Print Yield: {1}", FYld.ToString("p"), PYld.ToString("p"));
            }
            errorScatterPlot.Model = errorScatter;
        }

        private void MakeHistograms()
        {
            PlotModel histogramX = new PlotModel() { TitleFontSize = 15 };       
            double[] dataX = Metro.xError(_Pass);
            histogramX.Series.Add(MakeHistogram(dataX));
            histogramX.Series.Add(MakeHistStatBars(dataX));
            histogramX.Series.Add(MakeNormDistribution(dataX));
            histogramX.Title = string.Format("Median: {0} micron   3Sigma: {1}", Stats.median(dataX), Stats.threeSig(dataX));
            
            PlotModel histogramY = new PlotModel() { TitleFontSize = 15 };
            double[] dataY = Metro.yError(_Pass);
            histogramY.Series.Add(MakeHistogram(dataY));
            histogramY.Series.Add(MakeHistStatBars(dataY));
            histogramY.Series.Add(MakeNormDistribution(dataY));
            histogramY.Title = string.Format("Median: {0} micron   3Sigma: {1}", Stats.median(dataY), Stats.threeSig(dataY));

            LinearAxis myXaxis1 = new LinearAxis()
            {
                Position = AxisPosition.Bottom,
                Title = "X Error Distance (microns)",
                Minimum = -ThresholdX,
                Maximum = ThresholdX
            };
            LinearAxis myXaxis2 = new LinearAxis()
            {
                Position = AxisPosition.Bottom,
                Title = "Y Error Distance (microns)",
                Minimum = -ThresholdY,
                Maximum = ThresholdY
            };
            LinearAxis myYaxis1 = new LinearAxis()
            {
                Position = AxisPosition.Left,
                Title = "Relative Frequency",
                Maximum = 5
            };
            LinearAxis myYaxis2 = new LinearAxis()
            {
                Position = AxisPosition.Left,
                Title = "Relative Frequency",
                Maximum = 5
            };

            histogramX.Axes.Add(myXaxis1);
            histogramY.Axes.Add(myXaxis2);
            histogramX.Axes.Add(myYaxis1);
            histogramY.Axes.Add(myYaxis2);

            histogramPlotX.Model = histogramX;
            histogramPlotY.Model = histogramY;
        }

        private HistogramSeries MakeHistogram(double[] data)
        {
            HistogramSeries histogramSeries = new HistogramSeries() { FillColor = OxyColors.DarkBlue };
            try
            {
                BinningOptions binningOptions = new BinningOptions(BinningOutlierMode.CountOutliers, BinningIntervalType.InclusiveUpperBound, BinningExtremeValueMode.IncludeExtremeValues);
                var binBreaks = HistogramHelpers.CreateUniformBins(data.Min(), data.Max(), NumBins);
                histogramSeries.Items.AddRange(HistogramHelpers.Collect(data, binBreaks, binningOptions));
            }
            catch (Exception)
            {
                // Insufficient Data
            }
            return histogramSeries;
        }

        private RectangleBarSeries MakeHistStatBars(double[] data)
        {
            RectangleBarSeries barSeries = new RectangleBarSeries() { StrokeThickness = 3, StrokeColor = OxyColors.LightSeaGreen };
            double threeSig = Stats.threeSig(data);
            double median = Stats.median(data);
            barSeries.Items.Add(new RectangleBarItem((-threeSig / 2) + median, 0, (-threeSig / 2) + median, 1e6));
            barSeries.Items.Add(new RectangleBarItem((threeSig / 2) + median, 0,( threeSig / 2) + median, 1e6));
            return barSeries;
        }

        private LineSeries MakeNormDistribution(double[] data)
        {
            LineSeries lineSeries = new LineSeries() { StrokeThickness = 3, Color = OxyColors.LightGreen };
            try
            {
                double max = data.Max();
                List<double> points = new List<double>();
                for (double i = data.Min(); i < max; i += 0.01)
                    points.Add(i);
                // Build the distribution once rather than once per point
                double[] densities = Stats.normDensities(data, points.ToArray());
                for (int idx = 0; idx < points.Count; idx++)
                    lineSeries.Points.Add(new DataPoint(points[idx], densities[idx]));
            }
            catch (Exception)
            {
                // Insufficient Data
            }
            return lineSeries;
        }

        private void MakeErrorPlots()
        {
            PlotModel boxplotX = new PlotModel() { TitleFontSize = 15 };
            BoxPlotSeries[] plotsX = MakeBoxPlot("X");
            boxplotX.Series.Add(plotsX[0]);
            boxplotX.Series.Add(plotsX[1]);

            PlotModel boxplotY = new PlotModel() { TitleFontSize = 15 };
            BoxPlotSeries[] plotsY = MakeBoxPlot("Y");
            boxplotY.Series.Add(plotsY[0]);
            boxplotY.Series.Add(plotsY[1]);

            LinearAxis myXaxis1 = new LinearAxis()
            {
                Position = AxisPosition.Bottom,
                Title = "Print Number",
                Minimum = 0.5,
                Maximum = _Prints.Count + 0.5
            };
            LinearAxis myXaxis2 = new LinearAxis()
            {
                Position = AxisPosition.Bottom,
                Title = "Print Number",
                Minimum = 0.5,
                Maximum = _Prints.Count + 0.5
            };
            LinearAxis myYaxis1 = new LinearAxis()
            {
                Position = AxisPosition.Left,
                Title = "X Error (microns)",
                Minimum = -3,
                Maximum = 3
            };
            LinearAxis myYaxis2 = new LinearAxis()
            {
                Position = AxisPosition.Left,
                Title = "Y Error (microns)",
                Minimum = -3,
                Maximum = 3
            };

            boxplotX.Axes.Add(myXaxis1);
            boxplotY.Axes.Add(myXaxis2);
            boxplotX.Axes.Add(myYaxis1);
            boxplotY.Axes.Add(myYaxis2);

            errorBoxplotX.Model = boxplotX;
            errorBoxplotY.Model = boxplotY;
        }

        private BoxPlotSeries[] MakeBoxPlot(string axis)
        {
            BoxPlotSeries Red = new BoxPlotSeries() { Fill = OxyColors.Red };
            BoxPlotSeries Green = new BoxPlotSeries() { Fill = OxyColors.Green };

            foreach (string print in _Prints)
            {
                double[] data = new double[_Raw.Length];
                if (axis == "X")
                {
                    data = Metro.xError(Metro.printFrom(_PassByPrint, print));
                }
                else if (axis == "Y")
                {
                    data = Metro.yError(Metro.printFrom(_PassByPrint, print));
                }
                if (data.Length == 0)
                {
                    continue;
                }

                double[] summary = Stats.summary(data);
                double sig = Stats.threeSig(data);
                if (sig > TargetSigma)
                {
                    Red.Items.Add(new BoxPlotItem(_Prints.IndexOf(print) + 1, summary[0], summary[1], summary[2], summary[3], summary[4]) { Tag = print });
                }
                else
                {
                    Green.Items.Add(new BoxPlotItem(_Prints.IndexOf(print) + 1, summary[0], summary[1], summary[2], summary[3], summary[4]) { Tag = print });
                }
            }

            Red.TrackerFormatString = Red.TrackerFormatString + Environment.NewLine + "{Tag}";
            Green.TrackerFormatString = Green.TrackerFormatString + Environment.NewLine + "{Tag}";

            return new BoxPlotSeries[] { Red, Green };
        }

        private void MakeSigmaPlots()
        {
            PlotModel sigmaX = new PlotModel() { TitleFontSize = 15 };
            ScatterSeries[] sigmaScattersX = MakeSigmaScatter("X");
            sigmaX.Series.Add(sigmaScattersX[0]);
            sigmaX.Series.Add(sigmaScattersX[1]);
            sigmaX.Series.Add(sigmaScattersX[2]);

            PlotModel sigmaY = new PlotModel() { TitleFontSize = 15 };
            ScatterSeries[] sigmaScattersY = MakeSigmaScatter("Y");
            sigmaY.Series.Add(sigmaScattersY[0]);
            sigmaY.Series.Add(sigmaScattersY[1]);
            sigmaY.Series.Add(sigmaScattersY[2]);

            LinearAxis myXaxis1 = new LinearAxis()
            {
                Position = AxisPosition.Bottom,
                Title = "Print Number",
                Minimum = 0.5,
                Maximum = _Prints.Count + 0.5
            };
            LinearAxis myXaxis2 = new LinearAxis()
            {
                Position = AxisPosition.Bottom,
                Title = "Print Number",
                Minimum = 0.5,
                Maximum = _Prints.Count + 0.5
            };
            LinearAxis myYaxis1 = new LinearAxis()
            {
                Position = AxisPosition.Left,
                Title = "X 3Sigma (microns)",
                Minimum = 0,
                Maximum = TargetSigma + 0.6
            };
            LinearAxis myYaxis2 = new LinearAxis()
            {
                Position = AxisPosition.Left,
                Title =  "Y 3Sigma (microns)",
                Minimum = 0,
                Maximum = TargetSigma + 0.6
            };

            sigmaX.Axes.Add(myXaxis1);
            sigmaY.Axes.Add(myXaxis2);
            sigmaX.Axes.Add(myYaxis1);
            sigmaY.Axes.Add(myYaxis2);

            sigmaPlotX.Model = sigmaX;
            sigmaPlotY.Model = sigmaY;
        }

        private ScatterSeries[] MakeSigmaScatter(string axis)
        {
            ScatterSeries Green = new ScatterSeries() {MarkerSize = 3, MarkerType = MarkerType.Circle, MarkerFill = OxyColors.Green };
            ScatterSeries Red = new ScatterSeries() {MarkerSize = 3, MarkerType = MarkerType.Circle, MarkerFill = OxyColors.Red };
            ScatterSeries RedOut = new ScatterSeries() {MarkerSize = 3, MarkerType = MarkerType.Cross, MarkerStroke = OxyColors.Red };

            foreach (string print in _Prints)
            {
                double[] data = new double[_Raw.Length];
                if (axis == "X")
                {
                    data = Metro.xError(Metro.printFrom(_PassByPrint, print));
                }
                else if (axis == "Y")
                {
                    data = Metro.yError(Metro.printFrom(_PassByPrint, print));
                }
                if (data.Length == 0)
                {
                    continue;
                }

                double sig = Stats.threeSig(data);
                if (sig > TargetSigma + 0.5)
                {
                    RedOut.Points.Add(new ScatterPoint(_Prints.IndexOf(print) + 1, TargetSigma + 0.5) { Tag = print + $"\nActual Value = {sig}" });
                }
                else if (sig > TargetSigma)
                {
                    Red.Points.Add(new ScatterPoint(_Prints.IndexOf(print) + 1, sig) { Tag = print });
                }
                else
                {
                    Green.Points.Add(new ScatterPoint(_Prints.IndexOf(print) + 1, sig) { Tag = print });
                }
            }

            Green.TrackerFormatString = Green.TrackerFormatString + Environment.NewLine + "{Tag}";
            Red.TrackerFormatString = Red.TrackerFormatString + Environment.NewLine + "{Tag}";
            RedOut.TrackerFormatString = RedOut.TrackerFormatString + Environment.NewLine + "{Tag}";

            return new ScatterSeries[] { RedOut, Red, Green };
        }

        private void MakeYieldPlot()
        {
            PlotModel yield = new PlotModel() { TitleFontSize = 15 };

            List<double> yieldList = new List<double>();
            ScatterSeries Green = new ScatterSeries() { MarkerSize = 5, MarkerType = MarkerType.Circle, MarkerFill = OxyColors.Green };
            ScatterSeries Red = new ScatterSeries() { MarkerSize = 5, MarkerType = MarkerType.Circle, MarkerFill = OxyColors.Red };

            foreach (string print in _Prints)
            {
                // Prints with 0% functional yield are still plotted (in red) so the worst prints are visible
                int FYld = Metro.printFrom(_PassByPrint, print).Length;
                double yld = (FYld / (float) Metro.printFrom(_RawByPrint, print).Length) * 100;
                yieldList.Add(yld);
                if (yld < TargetYield)
                {
                    Red.Points.Add(new ScatterPoint(_Prints.IndexOf(print) + 1, yld) { Tag = print });
                }
                else
                {
                    Green.Points.Add(new ScatterPoint(_Prints.IndexOf(print) + 1, yld) { Tag = print });
                }
            }

            Green.TrackerFormatString = Green.TrackerFormatString + Environment.NewLine + "{Tag}";
            Red.TrackerFormatString = Red.TrackerFormatString + Environment.NewLine + "{Tag}";

            yield.Series.Add(Green);
            yield.Series.Add(Red);

            try
            {
                LinearAxis myXaxis = new LinearAxis()
                {
                    Position = AxisPosition.Bottom,
                    Title = "Print Number",
                    Minimum = 0.5,
                    Maximum = _Prints.Count + 0.5
                };
                LinearAxis myYaxis = new LinearAxis()
                {
                    Position = AxisPosition.Left,
                    Title = "Functional Yield (%)",
                    Minimum = yieldList.Min() - 0.25,
                    Maximum = 100.25
                };

                yield.Axes.Add(myXaxis);
                yield.Axes.Add(myYaxis);
            }
            catch (Exception)
            {
                // Insufficient Data
            }

            yieldPlot.Model = yield;
        }

        private void BtnSaveSummary_Click(object sender, EventArgs e)
        {
            using (SaveFileDialog saveFileDialog = new SaveFileDialog())
            {
                saveFileDialog.RestoreDirectory = true;
                saveFileDialog.Title = "Export Summary";
                saveFileDialog.DefaultExt = ".png";
                saveFileDialog.Filter = "png file (*.png)|*.png";
                saveFileDialog.FileName = Text.Replace(".txt", "Summary");
                if (saveFileDialog.ShowDialog() == DialogResult.OK)
                {
                    using (Bitmap output = ComposeSummary())
                        output.Save(saveFileDialog.FileName);
                }
            }
        }

        /// <summary>
        /// One image of the main plots: a row each of scatter, histogram and sigma plots,
        /// then the yield plot across the bottom. The plots are named here, so moving or
        /// adding tabs doesn't change the summary.
        /// </summary>
        private Bitmap ComposeSummary()
        {
            PlotView[][] rows =
            {
                new[] { scatterPlot, errorScatterPlot },
                new[] { histogramPlotX, histogramPlotY },
                new[] { sigmaPlotX, sigmaPlotY },
            };

            // Each cell is as big as the largest scatter or histogram plot on screen
            PlotView[] sizedBy = { scatterPlot, errorScatterPlot, histogramPlotX, histogramPlotY };
            Size size = new Size(sizedBy.Max(p => p.Width), sizedBy.Max(p => p.Height));
            int width = size.Width * 2;
            int height = size.Height * (rows.Length + 1);

            Bitmap bmp = new Bitmap(width, height);
            using (Graphics g = Graphics.FromImage(bmp))
            {
                g.FillRectangle(Brushes.White, new Rectangle(0, 0, width, height));

                for (int j = 0; j < rows.Length; j++)
                    for (int i = 0; i < rows[j].Length; i++)
                        DrawPlot(g, rows[j][i], new Rectangle(i * size.Width, j * size.Height, size.Width, size.Height));

                DrawPlot(g, yieldPlot, new Rectangle(0, rows.Length * size.Height, width, size.Height));
            }

            return bmp;
        }

        private static void DrawPlot(Graphics g, PlotView plot, Rectangle cell)
        {
            var pngExporter = new PngExporter { Width = cell.Width, Height = cell.Height };
            using (Bitmap plotImage = pngExporter.ExportToBitmap(plot.Model))
                g.DrawImage(plotImage, cell, new Rectangle(0, 0, cell.Width, cell.Height), GraphicsUnit.Pixel);
        }

        private void BtnShowFingerprintPlots_Click(object sender, EventArgs e)
        {
            // Use a copy of the filtered data, because the form rescores Aln
            Form form = new Fingerprinting(Metro.copyData(_Raw)) { Text = new FileInfo(_Path).Name };
            form.Activated += MainMenu.Form_Activated;
            form.Show();
        }

        private void BtnShowAnglePlots_Click(object sender, EventArgs e)
        {
            // Use a copy of the filtered data, because the form rescores Aln
            Form form = new Angleprinting(Metro.copyData(_Raw)) { Text = new FileInfo(_Path).Name };
            form.Activated += MainMenu.Form_Activated;
            form.Show();
        }

        private void BtnApplyDataFilters_Click(object sender, EventArgs e)
        {
            try
            {
                List<string[]> filters = new List<string[]>();
                foreach (DataGridViewRow row in dataGridView.Rows)
                {
                    List<string> cols = new List<string>();
                    foreach (DataGridViewCell cell in row.Cells)
                        if (cell.Value != null) cols.Add(cell.Value.ToString());
                    // Make sure all cols are valid
                    if (cols.Count == 3) filters.Add(cols.ToArray()); 
                }

                _Raw = Metro.filterData(filters.ToArray(), Metro.data(_Path));
                InitializeData();
            }        
            catch (Exception)
            {
                MessageBox.Show("Error in data filter entries", "XferSuite");
            }
        }
    }
}
