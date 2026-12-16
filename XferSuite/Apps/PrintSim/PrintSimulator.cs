using Microsoft.FSharp.Core;
using OxyPlot;
using OxyPlot.Annotations;
using OxyPlot.Axes;
using OxyPlot.Legends;
using OxyPlot.Series;
using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Drawing;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Windows.Forms;
using System.Xml.Linq;
using Sim = XferHelper.PrintSim;

namespace XferSuite.Apps.PrintSim
{
    /// <summary>
    /// Steps through a transfer map with a recipe, showing where each print picks, prints and cleans
    /// </summary>
    public partial class PrintSimulator : Form
    {
        /// <summary>
        /// Where XferPrint keeps the tool config, opened with a recipe when it's there
        /// </summary>
        public const string DefaultToolPath = @"C:\XferPrint\XferPrintConfig.xml";

        /// <summary>
        /// Above this many recipe sites the outlines are left out, to keep the plot quick
        /// </summary>
        private const int MaxSiteOutlines = 20000;

        /// <summary>
        /// Chiplets are drawn only when fewer than this many are in view
        /// </summary>
        private const int MaxChiplets = 40000;

        #region Settings

        private int _PlayInterval = 100;
        [
            Category("User Parameters"),
            Description("Time in ms between prints when playing"),
            DisplayName("Play Interval")
        ]
        public int PlayInterval
        {
            get => _PlayInterval;
            set
            {
                _PlayInterval = Math.Max(1, value);
                playTimer.Interval = _PlayInterval;
            }
        }

        private bool _ShowChiplets = true;
        [
            Category("User Parameters"),
            Description("Draw each source chiplet and target device site when zoomed in to a region or so"),
            DisplayName("Show Chiplets")
        ]
        public bool ShowChiplets
        {
            get => _ShowChiplets;
            set
            {
                _ShowChiplets = value;
                UpdateProgress();
            }
        }

        private bool _SitesFromMap = true;
        [
            Category("User Parameters"),
            Description("Outline only the source clusters the map picks from. When off, every source cluster in the recipe is outlined"),
            DisplayName("Recipe Sites From Map")
        ]
        public bool SitesFromMap
        {
            get => _SitesFromMap;
            set
            {
                _SitesFromMap = value;
                MakePlot(false);
            }
        }

        private bool _ShowRecipeSites = true;
        [
            Category("User Parameters"),
            Description("Outline every source cluster and target print site in the recipe"),
            DisplayName("Show Recipe Sites")
        ]
        public bool ShowRecipeSites
        {
            get => _ShowRecipeSites;
            set
            {
                _ShowRecipeSites = value;
                MakePlot(false);
            }
        }

        private bool _ShowPath = true;
        [
            Category("User Parameters"),
            Description("Draw the stage's path from the current pick to its print and clean"),
            DisplayName("Show Path")
        ]
        public bool ShowPath
        {
            get => _ShowPath;
            set
            {
                _ShowPath = value;
                UpdateProgress();
            }
        }

        private bool _ShowLegend = false;
        [
            Category("User Parameters"),
            Description("Show the legend on the plot"),
            DisplayName("Show Legend")
        ]
        public bool ShowLegend
        {
            get => _ShowLegend;
            set
            {
                _ShowLegend = value;
                MakePlot(false);
            }
        }

        private bool _ShowSetupLegend = false;
        [
            Category("User Parameters"),
            Description("Show the recipe, transfer map and tool config in the bottom right of the plot"),
            DisplayName("Show Setup Legend")
        ]
        public bool ShowSetupLegend
        {
            get => _ShowSetupLegend;
            set
            {
                _ShowSetupLegend = value;
                MakePlot(false);
            }
        }

        private bool _ShowLabels = false;
        [
            Category("User Parameters"),
            Description("Name the stage range, wafers and cleaning tape on the plot"),
            DisplayName("Show Labels")
        ]
        public bool ShowLabels
        {
            get => _ShowLabels;
            set
            {
                _ShowLabels = value;
                MakePlot(false);
            }
        }

        private Color _SourceColor = Color.SeaGreen;
        [
            Category("User Parameters"),
            Description("Color of the source wafer, picks and chiplets"),
            DisplayName("Source Color")
        ]
        public Color SourceColor
        {
            get => _SourceColor;
            set
            {
                _SourceColor = value;
                MakePlot(false);
            }
        }

        private Color _TargetColor = Color.BlueViolet;
        [
            Category("User Parameters"),
            Description("Color of the target wafer and prints"),
            DisplayName("Target Color")
        ]
        public Color TargetColor
        {
            get => _TargetColor;
            set
            {
                _TargetColor = value;
                MakePlot(false);
            }
        }

        private Color _CleanColor = Color.Orange;
        [
            Category("User Parameters"),
            Description("Color of the cleaning tape and cleans"),
            DisplayName("Clean Color")
        ]
        public Color CleanColor
        {
            get => _CleanColor;
            set
            {
                _CleanColor = value;
                MakePlot(false);
            }
        }

        private Color _CurrentColor = Color.Red;
        [
            Category("User Parameters"),
            Description("Color of the current print's outlines and path"),
            DisplayName("Current Print Color")
        ]
        public Color CurrentColor
        {
            get => _CurrentColor;
            set
            {
                _CurrentColor = value;
                MakePlot(false);
            }
        }

        private Color _WarningColor = Color.Gold;
        [
            Category("User Parameters"),
            Description("Fill of each pick, print or clean with a warning, such as a map coordinate the recipe doesn't have"),
            DisplayName("Warning Color")
        ]
        public Color WarningColor
        {
            get => _WarningColor;
            set
            {
                _WarningColor = value;
                MakePlot(false);
            }
        }

        private Color _SiteColor = Color.Silver;
        [
            Category("User Parameters"),
            Description("Color of the recipe site outlines, picked chiplets and empty device sites"),
            DisplayName("Site Color")
        ]
        public Color SiteColor
        {
            get => _SiteColor;
            set
            {
                _SiteColor = value;
                MakePlot(false);
            }
        }

        #endregion

        private Sim.Recipe _recipe;
        private Sim.Tool _tool;
        private Sim.TransferMap _map;
        private string _recipePath;
        private string _mapPath;
        private string _toolPath;
        private Sim.Step[] _steps = new Sim.Step[0];
        private string[] _runWarnings = new string[0];
        private int[] _warningSteps = new int[0];

        /// <summary>
        /// Prints done so far, from 0 to every step
        /// </summary>
        private int _done;

        /// <summary>
        /// How many prints the footprint series and the sets below hold, or -1 when they are stale.
        /// Stepping forward by one print adds only that print.
        /// </summary>
        private int _drawn = -1;
        private readonly HashSet<Sim.Pick> _drawnPicks = new HashSet<Sim.Pick>();
        private readonly HashSet<Sim.Vec> _drawnPrints = new HashSet<Sim.Vec>();
        private readonly HashSet<Sim.Vec> _drawnCleans = new HashSet<Sim.Vec>();
        private readonly HashSet<Sim.Place> _drawnPlaces = new HashSet<Sim.Place>();

        /// <summary>
        /// The source clusters near the view, kept until the view or recipe changes
        /// </summary>
        private List<Sim.Pick> _viewClusters;
        private Tuple<object, double, double, double, double> _viewClustersKey;
        private bool _selecting;
        private bool _chipletsHidden;

        /// <summary>
        /// The ID column is hidden when every print's number is its transfer ID
        /// </summary>
        private bool _hideId;

        private readonly PlotModel _model = new PlotModel();
        private readonly LinearAxis _xAxis = new LinearAxis
        {
            Position = AxisPosition.Bottom,
            // Stage coordinates run the other way to the features on the wafers, so both axes are
            // reversed to show the wafers the way they lie on the tool
            StartPosition = 1,
            EndPosition = 0,
            Title = "Stage X (mm)",
        };
        private readonly LinearAxis _yAxis = new LinearAxis
        {
            Position = AxisPosition.Left,
            StartPosition = 1,
            EndPosition = 0,
            Title = "Stage Y (mm)",
        };
        private readonly RectangleBarSeries _pickSeries = Rectangles("Picked", "Pick");
        private readonly RectangleBarSeries _printSeries = Rectangles("Printed", "Print");
        private readonly RectangleBarSeries _cleanSeries = Rectangles("Cleaned since the last tape index", "Clean");
        private readonly RectangleBarSeries _currentSeries = Rectangles("Current print", "Current print");
        private readonly RectangleBarSeries _warningSeries = Rectangles("Warnings", "Warning");
        private readonly RectangleBarSeries _chipletSeries = Rectangles("Chiplets", "Chiplet");
        private readonly RectangleBarSeries _pickedChipletSeries = Rectangles("Picked chiplets", "Picked chiplet");
        private readonly RectangleBarSeries _deviceSeries = Rectangles("Printed devices", "Printed device");
        private readonly RectangleBarSeries _emptyDeviceSeries = Rectangles(null, "Device site");
        private readonly LineSeries _pathSeries = new LineSeries
        {
            LineStyle = LineStyle.Dash,
            StrokeThickness = 1,
            RenderInLegend = false,
            CanTrackerInterpolatePoints = false,
        };

        /// <summary>
        /// Opens the simulator on the demo recipe, map and tool
        /// </summary>
        public PrintSimulator()
        {
            InitializeComponent();
            playTimer.Interval = _PlayInterval;
            _model.Axes.Add(_xAxis);
            _model.Axes.Add(_yAxis);
            // OxyPlot 2.1 has no other event for a pan or zoom
#pragma warning disable CS0618
            _xAxis.AxisChanged += (s, e) => QueueDetail();
            _yAxis.AxisChanged += (s, e) => QueueDetail();
#pragma warning restore CS0618
            // The margin around the axes matches the form and the plot area itself is white
            _model.Background = Oxy(BackColor);
            _model.PlotAreaBackground = OxyColors.White;
            statusStrip.BackColor = Color.Gainsboro;
            plotView.Model = _model;
            SizeColumns();
            listView.OwnerDraw = true;
            listView.DrawColumnHeader += (s, e) => e.DrawDefault = true;
            listView.DrawSubItem += ListView_DrawSubItem;
            listView.ColumnWidthChanging += (s, e) =>
            {
                if (_hideId && e.ColumnIndex == colId.Index)
                {
                    e.Cancel = true;
                    e.NewWidth = 0;
                }
            };
            LoadDemo();
        }

        private static RectangleBarSeries Rectangles(string title, string trackerName)
        {
            return new RectangleBarSeries
            {
                Title = title,
                StrokeThickness = 0,
                TrackerFormatString = trackerName + "\nX: {2:0.###} to {3:0.###}\nY: {4:0.###} to {5:0.###}",
            };
        }

        private void PrintSimulator_FormClosing(object sender, FormClosingEventArgs e)
        {
            playTimer.Stop();
            detailTimer.Stop();
        }

        #region Files

        private bool RecipeIsDemo => _recipe != null && _recipePath == null;
        private bool MapIsDemo => _map != null && _mapPath == null;
        private bool ToolIsDemo => _tool != null && _toolPath == null;

        private static XDocument DemoFile(string name)
        {
            using (Stream stream = Assembly.GetExecutingAssembly().GetManifestResourceStream("XferSuite.PrintSimDemo." + name))
                return XDocument.Load(stream);
        }

        private void LoadDemo()
        {
            _recipe = Sim.parseRecipe(DemoFile("Demo.xrec"));
            _map = Sim.parseMapXml(DemoFile("Demo.xmap"));
            _tool = Sim.parseTool(DemoFile("DemoConfig.xml"));
            _recipePath = _mapPath = _toolPath = null;
            Simulate();
        }

        private void LoadRecipe(string path)
        {
            try
            {
                _recipe = Sim.loadRecipe(path);
                _recipePath = path;
            }
            catch (Exception ex)
            {
                ShowLoadError("recipe", path, ex);
                return;
            }
            LeaveDemo();
            Simulate();
            if (_map == null) OpenMap();
        }

        /// <summary>
        /// Drops whatever is left of the demo once a real recipe or map is open, since the demo
        /// files don't go with real ones. The tool becomes the PC's XferPrint config if it has
        /// one, or none, so real positions aren't checked against the demo tool.
        /// </summary>
        private void LeaveDemo()
        {
            if (RecipeIsDemo) _recipe = null;
            if (MapIsDemo) _map = null;
            if (ToolIsDemo)
            {
                _tool = null;
                if (File.Exists(DefaultToolPath)) LoadTool(DefaultToolPath, false);
            }
        }

        private void LoadMap(string path)
        {
            try
            {
                _map = Sim.loadMap(path);
                _mapPath = path;
            }
            catch (Exception ex)
            {
                ShowLoadError("transfer map", path, ex);
                return;
            }
            LeaveDemo();
            Simulate();
            if (_recipe == null) OpenRecipe();
        }

        private void LoadTool(string path, bool simulate)
        {
            try
            {
                _tool = Sim.loadTool(path);
                _toolPath = path;
            }
            catch (Exception ex)
            {
                ShowLoadError("tool config", path, ex);
                return;
            }
            if (simulate) Simulate();
        }

        private static void ShowLoadError(string what, string path, Exception ex)
        {
            MessageBox.Show(string.Format("Couldn't open {0} as a {1}\n\n{2}", Path.GetFileName(path), what, ex.Message), "XferSuite");
        }

        private void OpenMap()
        {
            string path = MainMenu.OpenFile("Open a Transfer Map or Cycle File",
                "Transfer maps (*.xmap;*.xml;*.csv;*.txt)|*.xmap;*.xml;*.csv;*.txt|All files (*.*)|*.*");
            if (path != null) LoadMap(path);
        }

        private void OpenRecipe()
        {
            string path = MainMenu.OpenFile("Open a XferPrint recipe", "xrec file (*.xrec)|*.xrec");
            if (path != null) LoadRecipe(path);
        }

        private void BtnOpenRecipe_Click(object sender, EventArgs e) => OpenRecipe();

        private void BtnOpenMap_Click(object sender, EventArgs e) => OpenMap();

        private void BtnOpenTool_Click(object sender, EventArgs e)
        {
            string path = MainMenu.OpenFile("Open the tool's XferPrintConfig.xml", "XferPrint config (*.xml)|*.xml");
            if (path != null) LoadTool(path, true);
        }

        private void BtnOpenDemo_Click(object sender, EventArgs e) => LoadDemo();

        #endregion

        /// <summary>
        /// Runs the map with the recipe from the start and redraws everything
        /// </summary>
        private void Simulate()
        {
            playTimer.Stop();
            btnPlay.Text = "Play";
            // The list must not claim rows that the new steps don't have while the steps are swapped
            listView.SelectedIndices.Clear();
            listView.VirtualListSize = 0;
            if (_recipe != null && _map != null)
            {
                var result = Sim.simulate(_recipe, _tool == null ? FSharpOption<Sim.Tool>.None : FSharpOption<Sim.Tool>.Some(_tool), _map);
                _steps = result.Item1;
                _runWarnings = result.Item2.ToArray();
            }
            else
            {
                _steps = new Sim.Step[0];
                _runWarnings = new string[0];
            }
            bool hideId = _steps.All(s => s.Number == s.Transfer.Id);
            if (hideId != _hideId)
            {
                _hideId = hideId;
                SizeColumns();
            }
            _warningSteps = Enumerable.Range(0, _steps.Length).Where(i => !_steps[i].Warnings.IsEmpty).ToArray();
            _done = 0;
            _drawn = -1;
            listView.SelectedIndices.Clear();
            trackBar.Maximum = _steps.Length;
            trackBar.Value = 0;
            listView.VirtualListSize = _steps.Length;
            listView.Invalidate();
            UpdateFileText();
            MakePlot(true);
        }

        private void UpdateFileText()
        {
            var parts = new List<string>();
            if (_map != null)
                parts.Add(string.Format("Map {0}: {1} transfers{2}", MapIsDemo ? "demo" : Path.GetFileName(_mapPath), _map.Transfers.Length,
                    _map.LoopCount > 1 ? " x " + _map.LoopCount + " loops" : ""));
            parts.Add(_tool == null ? "No tool config" : "Tool " + _tool.Name + (ToolIsDemo ? " (demo)" : ""));
            lblFiles.Text = string.Join("   |   ", parts);
            lblFiles.ToolTipText = string.Join("\n", new[] { _recipePath, _mapPath, _toolPath }.Where(p => p != null));
            Text = _recipe == null ? "Print Cycle Simulation"
                : "Print Cycle Simulation - " + (RecipeIsDemo ? _recipe.Name : Path.GetFileName(_recipePath));
        }

        private void UpdateWarningText()
        {
            if (_done > 0 && !_steps[_done - 1].Warnings.IsEmpty)
            {
                lblWarnings.Text = "Print " + _done + ": " + string.Join("; ", _steps[_done - 1].Warnings);
                return;
            }
            var warnings = new List<string>(_runWarnings);
            if (_warningSteps.Length > 0)
                warnings.Add(string.Format("{0} print{1} with warnings", _warningSteps.Length, _warningSteps.Length == 1 ? "" : "s"));
            lblWarnings.Text = string.Join("; ", warnings);
        }

        private void LblWarnings_Click(object sender, EventArgs e)
        {
            if (_warningSteps.Length == 0) return;
            SetPlaying(false);
            // Step i is print i + 1, so the prints after the current one start at step _done
            var later = _warningSteps.Where(i => i >= _done).ToArray();
            GoTo((later.Length > 0 ? later[0] : _warningSteps[0]) + 1);
        }

        #region Plot

        private static OxyColor Oxy(Color c, byte alpha) => OxyColor.FromArgb(alpha, c.R, c.G, c.B);
        private static OxyColor Oxy(Color c) => OxyColor.FromArgb(c.A, c.R, c.G, c.B);

        /// <summary>
        /// Draws the tool, the recipe's sites and the prints done so far, keeping the zoom
        /// unless <paramref name="resetAxes"/>
        /// </summary>
        private void MakePlot(bool resetAxes)
        {
            _model.Series.Clear();
            _model.Annotations.Clear();
            _model.Legends.Clear();
            _model.PlotType = PlotType.Cartesian;
            _model.IsLegendVisible = _ShowLegend;
            _model.Legends.Add(new Legend
            {
                LegendPosition = LegendPosition.TopLeft,
                LegendPlacement = LegendPlacement.Inside,
                LegendBackground = OxyColors.White,
                LegendBorder = OxyColors.LightGray,
            });

            if (_tool != null) AddTool();
            if (_recipe != null && _ShowRecipeSites) AddRecipeSites();
            var setup = SetupLines();
            if (_ShowSetupLegend && setup.Length > 0) _model.Annotations.Add(new SetupLegend(setup));

            _pickSeries.FillColor = Oxy(_SourceColor, PickAlpha());
            _printSeries.FillColor = Oxy(_TargetColor, 180);
            _cleanSeries.FillColor = Oxy(_CleanColor, 140);
            _warningSeries.FillColor = Oxy(_WarningColor, 200);
            _currentSeries.FillColor = OxyColors.Transparent;
            _currentSeries.StrokeColor = Oxy(_CurrentColor);
            _currentSeries.StrokeThickness = 2;
            _pathSeries.Color = Oxy(_CurrentColor, 160);
            _chipletSeries.FillColor = Oxy(_SourceColor, 200);
            _pickedChipletSeries.FillColor = Oxy(_SiteColor, 110);
            _deviceSeries.FillColor = Oxy(_TargetColor, 220);
            _emptyDeviceSeries.FillColor = Oxy(_SiteColor, 110);
            _emptyDeviceSeries.RenderInLegend = false;
            foreach (var s in new Series[] { _emptyDeviceSeries, _pickedChipletSeries, _chipletSeries, _deviceSeries,
                _pickSeries, _cleanSeries, _printSeries, _warningSeries, _currentSeries, _pathSeries })
                _model.Series.Add(s);

            if (resetAxes) ResetView();
            UpdateProgress();
        }

        /// <summary>
        /// The recipe file, map and tool the simulation is running, for the setup legend
        /// </summary>
        private string[] SetupLines()
        {
            var lines = new List<string>();
            if (_recipe != null) lines.Add(RecipeIsDemo ? "Demo recipe" : Path.GetFileName(_recipePath));
            if (_map != null)
                lines.Add(string.Format("{0}, {1} transfers{2}", MapIsDemo ? "Demo map" : Path.GetFileName(_mapPath), _map.Transfers.Length,
                    _map.LoopCount > 1 ? " x " + _map.LoopCount + " loops" : ""));
            if (_tool != null)
                lines.Add(_tool.Name != "" ? _tool.Name : ToolIsDemo ? "Demo tool" : Path.GetFileName(_toolPath));
            return lines.ToArray();
        }

        /// <summary>
        /// A box of text pinned to the bottom right of the plot area, whatever the zoom
        /// </summary>
        private class SetupLegend : Annotation
        {
            private const double Margin = 8;
            private const double Padding = 5;
            private readonly string[] _lines;

            public SetupLegend(string[] lines)
            {
                _lines = lines;
                Layer = AnnotationLayer.AboveSeries;
            }

            public override void Render(IRenderContext rc)
            {
                base.Render(rc);
                string font = PlotModel.DefaultFont;
                double size = PlotModel.DefaultFontSize;
                var sizes = _lines.Select(l => rc.MeasureText(l, font, size)).ToArray();
                double width = sizes.Max(s => s.Width) + (2 * Padding);
                double lineHeight = sizes.Max(s => s.Height);
                double height = (lineHeight * _lines.Length) + (2 * Padding);
                var area = PlotModel.PlotArea;
                var box = new OxyRect(area.Right - Margin - width, area.Bottom - Margin - height, width, height);
                rc.DrawRectangle(box, OxyColors.White, OxyColors.LightGray, 1, EdgeRenderingMode.Automatic);
                for (int i = 0; i < _lines.Length; i++)
                    rc.DrawText(new ScreenPoint(box.Left + Padding, box.Top + Padding + (i * lineHeight)), _lines[i], OxyColors.Black,
                        font, size, 400, 0, OxyPlot.HorizontalAlignment.Left, VerticalAlignment.Top);
            }
        }

        private void ResetView()
        {
            if (_tool?.StageRange != null)
            {
                const double margin = 5;
                _xAxis.Zoom(-margin, _tool.StageRange.Value.X + margin);
                _yAxis.Zoom(-margin, _tool.StageRange.Value.Y + margin);
            }
            else _model.ResetAllAxes();
        }

        /// <summary>
        /// A pick takes one chiplet of each post pitch, so each pick fills in its share of the
        /// footprint and a cluster with every index picked is solid
        /// </summary>
        private byte PickAlpha()
        {
            if (_recipe == null) return 160;
            var g = Sim.indexGrid(_recipe.Stamp.PostPitch, _recipe.Source.ChipletPitch);
            return (byte)Math.Max(70, Math.Min(200, 255 / Math.Max(1, g.Cols * g.Rows)));
        }

        /// <summary>
        /// Draws the parts of the tool its config has
        /// </summary>
        private void AddTool()
        {
            if (_tool.StageRange != null)
            {
                var range = _tool.StageRange.Value;
                _model.Annotations.Add(new RectangleAnnotation
                {
                    MinimumX = 0,
                    MaximumX = range.X,
                    MinimumY = 0,
                    MaximumY = range.Y,
                    Fill = OxyColors.Transparent,
                    Stroke = OxyColors.Gray,
                    StrokeThickness = 1,
                    Layer = AnnotationLayer.BelowSeries,
                    Text = _ShowLabels ? "Stage range" : null,
                    TextHorizontalAlignment = OxyPlot.HorizontalAlignment.Left,
                    TextVerticalAlignment = VerticalAlignment.Top,
                    TextColor = OxyColors.Gray,
                    TextPosition = new DataPoint(range.X, range.Y),
                });
            }
            // The recipe knows the wafers it was taught on, so its sizes win over the config's
            if (_tool.SourceWafer != null)
                AddWafer(_tool.SourceWafer.Value, WaferDiameter(_recipe?.SourceWaferSize, _tool.SourceDiameter), Oxy(_SourceColor), "Source");
            if (_tool.TargetWafer != null)
                AddWafer(_tool.TargetWafer.Value, WaferDiameter(_recipe?.TargetWaferSize, _tool.TargetDiameter), Oxy(_TargetColor), "Target");
            if (_tool.Tape != null)
            {
                var tape = _tool.Tape.Value;
                _model.Annotations.Add(new RectangleAnnotation
                {
                    MinimumX = tape.Origin.X - tape.Size.X,
                    MaximumX = tape.Origin.X,
                    MinimumY = tape.Origin.Y - tape.Size.Y,
                    MaximumY = tape.Origin.Y,
                    Fill = Oxy(_CleanColor, 25),
                    Stroke = Oxy(_CleanColor),
                    StrokeThickness = 2,
                    Layer = AnnotationLayer.BelowSeries,
                    Text = _ShowLabels ? "Cleaning tape" : null,
                    TextVerticalAlignment = VerticalAlignment.Bottom,
                    TextPosition = new DataPoint(tape.Origin.X - (tape.Size.X / 2),tape.Origin.Y - tape.Size.Y),
                    TextColor = Oxy(_CleanColor),
                });
            }
        }

        private static double WaferDiameter(FSharpOption<double> fromRecipe, double fromConfig) =>
            FSharpOption<double>.get_IsSome(fromRecipe) ? fromRecipe.Value : fromConfig;

        private void AddWafer(Sim.Vec center, double diameter, OxyColor color, string name)
        {
            _model.Annotations.Add(new EllipseAnnotation
            {
                X = center.X,
                Y = center.Y,
                Width = diameter,
                Height = diameter,
                Fill = OxyColor.FromAColor(12, color),
                Stroke = color,
                StrokeThickness = 2,
                Layer = AnnotationLayer.BelowSeries,
            });
            if (!_ShowLabels) return;
            _model.Annotations.Add(new TextAnnotation
            {
                Text = name,
                TextPosition = new DataPoint(center.X, center.Y - (diameter / 2)),
                TextVerticalAlignment = VerticalAlignment.Bottom,
                TextColor = color,
                Stroke = OxyColors.Transparent,
                Layer = AnnotationLayer.BelowSeries,
            });
        }

        private IEnumerable<Sim.Vec> TargetSites()
        {
            var t = _recipe.Target;
            for (int rr = 1; rr <= t.Clusters.Rows; rr++)
                for (int rc = 1; rc <= t.Clusters.Cols; rc++)
                    for (int r = 1; r <= t.Prints.Rows; r++)
                        for (int c = 1; c <= t.Prints.Cols; c++)
                            yield return Sim.printPosition(_recipe, new Sim.Place(rr, rc, r, c, 1, 1));
        }

        private long SiteCount()
        {
            var s = _recipe.Source;
            var t = _recipe.Target;
            return ((long)s.Regions.Cols * s.Regions.Rows * s.Clusters.Cols * s.Clusters.Rows)
                + ((long)t.Clusters.Cols * t.Clusters.Rows * t.Prints.Cols * t.Prints.Rows);
        }

        /// <summary>
        /// Outlines each stamp-sized cluster the recipe can pick from and each site it can print on
        /// </summary>
        private void AddRecipeSites()
        {
            if (SiteCount() > MaxSiteOutlines) return;
            var sites = new RectangleBarSeries
            {
                Title = "Recipe sites",
                FillColor = OxyColors.Transparent,
                StrokeColor = Oxy(_SiteColor),
                StrokeThickness = 1,
                TrackerFormatString = "Recipe site\nX: {2:0.###} to {3:0.###}\nY: {4:0.###} to {5:0.###}",
            };
            // Regions and clusters set up with the same pitch name the same locations
            var clusters = _map == null || !_SitesFromMap ?Sim.sourceClusters(_recipe).ToList()
                : _map.Transfers.Select(t => t.Pick).GroupBy(p => new { p.RegionRow, p.RegionCol, p.Row, p.Col }).Select(g => g.First()).ToList();
            var drawn = new HashSet<Tuple<long, long>>();
            foreach (var pick in clusters)
            {
                var center = Sim.clusterCenter(_recipe, pick.RegionRow, pick.RegionCol, pick.Row, pick.Col);
                if (drawn.Add(Tuple.Create((long)Math.Round(center.X * 1e4), (long)Math.Round(center.Y * 1e4))))
                    sites.Items.Add(Footprint(center));
            }
            foreach (var site in TargetSites())
                sites.Items.Add(Footprint(site));
            _model.Series.Add(sites);
        }

        /// <summary>
        /// The area under the stamp, which is centered on the stage position
        /// </summary>
        private RectangleBarItem Footprint(Sim.Vec p) => Centered(p, Sim.stampSize(_recipe));

        /// <summary>
        /// The chiplets a pick takes, one under each post. Picks at the corner indices line up
        /// with two sides of their cluster's outline.
        /// </summary>
        private RectangleBarItem PickFootprint(Sim.Pick p) =>
            Centered(Sim.pickPosition(_recipe, p), Sim.pickedSize(_recipe));

        private RectangleBarItem CleanFootprint(Sim.Vec p) => Centered(p, Sim.stampSize(_recipe));

        private static RectangleBarItem Centered(Sim.Vec p, Sim.Vec size) =>
            new RectangleBarItem(p.X - (size.X / 2), p.Y - (size.Y / 2), p.X + (size.X / 2), p.Y + (size.Y / 2));

        /// <summary>
        /// Draws the prints done so far, and the current one on top
        /// </summary>
        private void UpdateProgress()
        {
            _currentSeries.Items.Clear();
            _pathSeries.Points.Clear();

            if (_recipe == null)
            {
                ClearDrawn();
                _drawn = -1;
            }
            else
            {
                // A new tape index starts the cleans over, so it redraws too
                if (_done > 0 && _done == _drawn + 1 && !_steps[_done - 1].TapeIndexed)
                    DrawStep(_steps[_done - 1], true);
                else
                    RedrawSteps();
                _drawn = _done;

                if (_done > 0)
                {
                    var current = _steps[_done - 1];
                    _currentSeries.Items.Add(PickFootprint(current.Transfer.Pick));
                    _currentSeries.Items.Add(Footprint(current.Print));
                    if (current.Clean != null) _currentSeries.Items.Add(CleanFootprint(current.Clean.Value.Item2));
                    if (_ShowPath)
                    {
                        _pathSeries.Points.Add(new DataPoint(current.Pick.X, current.Pick.Y));
                        _pathSeries.Points.Add(new DataPoint(current.Print.X, current.Print.Y));
                        if (current.Clean != null)
                            _pathSeries.Points.Add(new DataPoint(current.Clean.Value.Item2.X, current.Clean.Value.Item2.Y));
                    }
                }
            }

            lblProgress.Text = _steps.Length == 0
                ? (_recipe == null ? "Open a recipe" : _map == null ? "Open a transfer map" : "No prints")
                : string.Format("{0} / {1} prints", _done, _steps.Length);
            UpdateWarningText();
            UpdateChiplets();
        }

        private void ClearDrawn()
        {
            _pickSeries.Items.Clear();
            _printSeries.Items.Clear();
            _cleanSeries.Items.Clear();
            _warningSeries.Items.Clear();
            _drawnPicks.Clear();
            _drawnPrints.Clear();
            _drawnCleans.Clear();
            _drawnPlaces.Clear();
        }

        /// <summary>
        /// Draws every print done so far from the start
        /// </summary>
        private void RedrawSteps()
        {
            ClearDrawn();
            int lastIndex = 0;
            for (int i = 0; i < _done; i++)
                if (_steps[i].TapeIndexed) lastIndex = i;
            for (int i = 0; i < _done; i++)
                DrawStep(_steps[i], i >= lastIndex);
        }

        /// <summary>
        /// Adds a print's footprints. Loops go back over the same sites, so each footprint is drawn once.
        /// Each index picked adds to its cluster's fill.
        /// </summary>
        private void DrawStep(Sim.Step step, bool sinceLastIndex)
        {
            if (_drawnPicks.Add(step.Transfer.Pick)) _pickSeries.Items.Add(PickFootprint(step.Transfer.Pick));
            if (_drawnPrints.Add(step.Print)) _printSeries.Items.Add(Footprint(step.Print));
            if (sinceLastIndex && step.Clean != null && _drawnCleans.Add(step.Clean.Value.Item2))
                _cleanSeries.Items.Add(CleanFootprint(step.Clean.Value.Item2));
            _drawnPlaces.Add(step.Transfer.Place);
            if (!step.Warnings.IsEmpty) AddWarnings(step);
        }

        /// <summary>
        /// Fills the pick, print or clean footprint that each of the step's warnings is about.
        /// Every warning starts with "Pick", "Print" or "Clean".
        /// </summary>
        private void AddWarnings(Sim.Step step)
        {
            bool About(string what) => step.Warnings.Any(w => w.StartsWith(what + " "));
            if (About("Pick")) _warningSeries.Items.Add(PickFootprint(step.Transfer.Pick));
            if (About("Print")) _warningSeries.Items.Add(Footprint(step.Print));
            if (About("Clean") && step.Clean != null) _warningSeries.Items.Add(CleanFootprint(step.Clean.Value.Item2));
        }

        /// <summary>
        /// Redraws the chiplets once panning or zooming settles
        /// </summary>
        private void QueueDetail()
        {
            detailTimer.Stop();
            detailTimer.Start();
        }

        private void DetailTimer_Tick(object sender, EventArgs e)
        {
            detailTimer.Stop();
            UpdateChiplets();
        }

        /// <summary>
        /// When few enough are in view, draws each source chiplet, empty where it has been picked,
        /// and each target device site, filled where it has been printed. The stamp footprints are
        /// hidden while the chiplets show the same thing in more detail.
        /// </summary>
        private void UpdateChiplets()
        {
            foreach (var s in new[] { _chipletSeries, _pickedChipletSeries, _deviceSeries, _emptyDeviceSeries })
                s.Items.Clear();
            bool shown = _ShowChiplets && _recipe != null && DrawChiplets();
            _chipletsHidden = _ShowChiplets && _recipe != null && !shown;
            foreach (var s in new[] { _pickSeries, _printSeries })
                s.IsVisible = s.RenderInLegend = !shown;
            foreach (var s in new[] { _chipletSeries, _pickedChipletSeries, _deviceSeries })
                s.IsVisible = s.RenderInLegend = shown;
            lblProgress.ToolTipText = _chipletsHidden ? "Zoom in to a region to see each chiplet" : "";
            _model.InvalidatePlot(true);
        }

        private bool DrawChiplets()
        {
            double x0 = Math.Min(_xAxis.ActualMinimum, _xAxis.ActualMaximum);
            double x1 = Math.Max(_xAxis.ActualMinimum, _xAxis.ActualMaximum);
            double y0 = Math.Min(_yAxis.ActualMinimum, _yAxis.ActualMaximum);
            double y1 = Math.Max(_yAxis.ActualMinimum, _yAxis.ActualMaximum);
            if (double.IsNaN(x0) || double.IsNaN(y0) || x1 <= x0 || y1 <= y0) return false;

            var stamp = Sim.stampSize(_recipe);
            var pitch = _recipe.Stamp.PostPitch;
            var g = Sim.indexGrid(pitch, _recipe.Source.ChipletPitch);
            int posts = _recipe.Stamp.Posts.Cols * _recipe.Stamp.Posts.Rows;
            bool InView(Sim.Vec p, double margin) => p.X + margin >= x0 && p.X - margin <= x1 && p.Y + margin >= y0 && p.Y - margin <= y1;
            double reach = (Math.Max(stamp.X, stamp.Y) / 2) + Math.Max(pitch.X, pitch.Y);

            // Stepping doesn't move the view, so the clusters near it are only found again when it changes
            var key = _viewClustersKey;
            if (_viewClusters == null || !ReferenceEquals(key.Item1, _recipe)
                || key.Item2 != x0 || key.Item3 != x1 || key.Item4 != y0 || key.Item5 != y1)
            {
                // Regions and clusters set up with the same pitch name the same locations, so each is drawn once
                _viewClusters = Sim.sourceClusters(_recipe).Where(p => InView(Sim.pickPosition(_recipe, p), reach)).ToList();
                _viewClustersKey = Tuple.Create((object)_recipe, x0, x1, y0, y1);
            }
            var clusters = _viewClusters;
            // The sites only add to the clusters' chiplets, so too many here means too many overall
            if ((long)clusters.Count * posts * g.Cols * g.Rows > MaxChiplets) return false;

            // Each print site in view that has been printed, even one the recipe doesn't have.
            // A repair print's site is where it would print with its first post.
            var donePlaces = new HashSet<Sim.Place>(_drawnPlaces
                .Where(p => InView(Sim.printPosition(_recipe, new Sim.Place(p.RegionRow, p.RegionCol, p.Row, p.Col, 1, 1)), reach)));
            var sites = new HashSet<Sim.Vec>(TargetSites().Where(p => InView(p, reach)));
            var printed = new HashSet<Sim.Vec>();
            foreach (var place in donePlaces)
            {
                var devices = Sim.printedDevices(_recipe, place);
                sites.Add(devices.Item1);
                printed.UnionWith(devices.Item2);
            }
            if (((long)clusters.Count * posts * g.Cols * g.Rows) + ((long)sites.Count * posts) > MaxChiplets) return false;

            // The map can name a location by another region and cluster than the one drawn there,
            // so each pick is matched to the drawn cluster at the same place
            Tuple<long, long> Key(Sim.Vec v) => Tuple.Create((long)Math.Round(v.X * 1e4), (long)Math.Round(v.Y * 1e4));
            var drawnAt = new Dictionary<Tuple<long, long>, Sim.Pick>();
            foreach (var cluster in clusters)
                drawnAt[Key(Sim.pickPosition(_recipe, cluster))] = cluster;
            var picked = new HashSet<Sim.Pick>();
            foreach (var p in _drawnPicks)
                if (drawnAt.TryGetValue(Key(Sim.pickPosition(_recipe, new Sim.Pick(p.RegionRow, p.RegionCol, p.Row, p.Col, 1))), out var c))
                    picked.Add(new Sim.Pick(c.RegionRow, c.RegionCol, c.Row, c.Col, p.Index));
            var size = new Sim.Vec(_recipe.Source.ChipletPitch.X * 0.8, _recipe.Source.ChipletPitch.Y * 0.8);
            foreach (var cluster in clusters)
                foreach (var chiplet in Sim.clusterChiplets(_recipe, cluster.RegionRow, cluster.RegionCol, cluster.Row, cluster.Col))
                {
                    if (!InView(chiplet.Item1, 0)) continue;
                    var pick = new Sim.Pick(cluster.RegionRow, cluster.RegionCol, cluster.Row, cluster.Col, chiplet.Item2);
                    (picked.Contains(pick) ? _pickedChipletSeries : _chipletSeries).Items.Add(Centered(chiplet.Item1, size));
                }
            foreach (var site in sites)
                foreach (var post in Sim.postCenters(_recipe, site))
                    if (InView(post, 0))
                        (printed.Contains(post) ? _deviceSeries : _emptyDeviceSeries).Items.Add(Centered(post, size));
            return true;
        }

        #endregion

        #region Stepping

        private void GoTo(int done)
        {
            _done = Math.Max(0, Math.Min(_steps.Length, done));
            if (trackBar.Value != _done) trackBar.Value = _done;
            SelectCurrent();
            UpdateProgress();
        }

        private void SelectCurrent()
        {
            _selecting = true;
            try
            {
                listView.SelectedIndices.Clear();
                if (_done > 0)
                {
                    listView.SelectedIndices.Add(_done - 1);
                    listView.EnsureVisible(_done - 1);
                }
            }
            finally
            {
                _selecting = false;
            }
        }

        private void SetPlaying(bool playing)
        {
            if (playing && _done >= _steps.Length) GoTo(0);
            if (playing && _steps.Length > 0) playTimer.Start();
            else playTimer.Stop();
            btnPlay.Text = playTimer.Enabled ? "Pause" : "Play";
        }

        private void PlayTimer_Tick(object sender, EventArgs e)
        {
            GoTo(_done + 1);
            if (_done >= _steps.Length) SetPlaying(false);
        }

        private void BtnPlay_Click(object sender, EventArgs e) => SetPlaying(!playTimer.Enabled);

        private void BtnFirst_Click(object sender, EventArgs e)
        {
            SetPlaying(false);
            GoTo(0);
        }

        private void BtnBack_Click(object sender, EventArgs e)
        {
            SetPlaying(false);
            GoTo(_done - 1);
        }

        private void BtnNext_Click(object sender, EventArgs e)
        {
            SetPlaying(false);
            GoTo(_done + 1);
        }

        private void BtnLast_Click(object sender, EventArgs e)
        {
            SetPlaying(false);
            GoTo(_steps.Length);
        }

        private void TrackBar_Scroll(object sender, EventArgs e)
        {
            SetPlaying(false);
            GoTo(trackBar.Value);
        }

        private void PrintSimulator_KeyDown(object sender, KeyEventArgs e)
        {
            if (ActiveControl == listView && (e.KeyCode == Keys.Up || e.KeyCode == Keys.Down)) return;
            switch (e.KeyCode)
            {
                case Keys.Left:
                    BtnBack_Click(sender, e);
                    break;
                case Keys.Right:
                    BtnNext_Click(sender, e);
                    break;
                case Keys.Home:
                    BtnFirst_Click(sender, e);
                    break;
                case Keys.End:
                    BtnLast_Click(sender, e);
                    break;
                case Keys.Space:
                    BtnPlay_Click(sender, e);
                    break;
                default:
                    return;
            }
            e.Handled = true;
            e.SuppressKeyPress = true;
        }

        #endregion

        #region List

        /// <summary>
        /// Fits each column to its heading and a wide value, and the list to its columns
        /// </summary>
        private void SizeColumns()
        {
            var samples = new Dictionary<ColumnHeader, string>
            {
                { colNumber, "99999" },
                { colId, "99999" },
                { colPick, "99,99,99,99:99" },
                { colPrint, "99,99,99,99" },
                { colClean, "99,99:99" },
            };
            int total = 0;
            foreach (var pair in samples)
            {
                int header = TextRenderer.MeasureText(pair.Key.Text, listView.Font).Width;
                int value = TextRenderer.MeasureText(pair.Value, listView.Font).Width;
                pair.Key.Width = pair.Key == colId && _hideId ? 0 : Math.Max(header, value) + 14;
                total += pair.Key.Width;
            }
            int listWidth = total + SystemInformation.VerticalScrollBarWidth + 6;
            // The splitter can't go outside the panels' minimum sizes, and a narrow window may leave no room
            int least = splitContainer.Panel1MinSize;
            int most = splitContainer.Width - splitContainer.Panel2MinSize - splitContainer.SplitterWidth;
            if (most < least) return;
            int distance = Math.Max(200, splitContainer.Width - splitContainer.SplitterWidth - listWidth);
            splitContainer.SplitterDistance = Math.Min(most, Math.Max(least, distance));
        }

        private void ListView_RetrieveVirtualItem(object sender, RetrieveVirtualItemEventArgs e)
        {
            if ((uint)e.ItemIndex >= (uint)_steps.Length)
            {
                e.Item = new ListViewItem(new string[5]);
                return;
            }
            var step = _steps[e.ItemIndex];
            var t = step.Transfer;
            string clean = step.Clean == null
                ? ""
                : string.Format("{0},{1}:{2}", step.Clean.Value.Item1.Row, step.Clean.Value.Item1.Col, step.Clean.Value.Item1.Index);
            string print = string.Format("{0},{1},{2},{3}", t.Place.RegionRow, t.Place.RegionCol, t.Place.Row, t.Place.Col);
            if (t.Place.StampRow != 1 || t.Place.StampCol != 1)
                print += string.Format(" post {0},{1}", t.Place.StampRow, t.Place.StampCol);
            bool warned = !step.Warnings.IsEmpty;

            e.Item = new ListViewItem(new[]
            {
                step.Number.ToString(),
                t.Id.ToString(),
                string.Format("{0},{1},{2},{3}:{4}", t.Pick.RegionRow, t.Pick.RegionCol, t.Pick.Row, t.Pick.Col, t.Pick.Index),
                print,
                clean,
            })
            {
                ToolTipText = (warned ? string.Join("\n", step.Warnings) + "\n\n" : "")
                    + string.Format("Pick at {0:0.###}, {1:0.###}\nPrint at {2:0.###}, {3:0.###}{4}",
                        step.Pick.X, step.Pick.Y, step.Print.X, step.Print.Y,
                        step.Clean == null ? "" : string.Format("\nClean at {0:0.###}, {1:0.###}", step.Clean.Value.Item2.X, step.Clean.Value.Item2.Y)),
                BackColor = warned ? Color.MistyRose : SystemColors.Window,
                ForeColor = warned ? Color.Firebrick : SystemColors.WindowText,
            };
        }

        /// <summary>
        /// Rows with warnings are pink, and the current print is a deeper red in place of the usual
        /// selection color. Every other row is drawn as usual.
        /// </summary>
        private void ListView_DrawSubItem(object sender, DrawListViewSubItemEventArgs e)
        {
            if ((uint)e.ItemIndex >= (uint)_steps.Length || _steps[e.ItemIndex].Warnings.IsEmpty)
            {
                e.DrawDefault = true;
                return;
            }
            bool current = e.ItemIndex == _done - 1;
            using (var back = new SolidBrush(current ? Color.LightCoral : Color.MistyRose))
                e.Graphics.FillRectangle(back, e.Bounds);
            // A list view always draws its first column on the left
            var align = e.ColumnIndex > 0 && listView.Columns[e.ColumnIndex].TextAlign == System.Windows.Forms.HorizontalAlignment.Right
                ? TextFormatFlags.Right
                : TextFormatFlags.Left;
            var bounds = Rectangle.Inflate(e.Bounds, -1, 0);
            TextRenderer.DrawText(e.Graphics, e.SubItem.Text, listView.Font, bounds, current ? Color.DarkRed : Color.Firebrick,
                align | TextFormatFlags.VerticalCenter | TextFormatFlags.EndEllipsis | TextFormatFlags.NoPrefix);
        }

        private void ListView_SelectedIndexChanged(object sender, EventArgs e)
        {
            if (_selecting || listView.SelectedIndices.Count == 0) return;
            SetPlaying(false);
            GoTo(listView.SelectedIndices[0] + 1);
        }

        #endregion

        private void BtnSaveImage_Click(object sender, EventArgs e)
        {
            string path = MainMenu.SaveFile("Save the print simulation as an image", "png file (*.png)|*.png");
            if (path == null) return;
            var exporter = new OxyPlot.WindowsForms.PngExporter
            {
                Width = Math.Max(1, plotView.Width),
                Height = Math.Max(1, plotView.Height),
            };
            var background = _model.Background;
            try
            {
                // The plot has no background of its own, which saves as transparent
                _model.Background = OxyColors.White;
                // The file is only written once the image is made, so a failed export leaves nothing behind
                using (var stream = new MemoryStream())
                {
                    exporter.Export(_model, stream);
                    File.WriteAllBytes(path, stream.ToArray());
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show(string.Format("Couldn't save {0}\n\n{1}", Path.GetFileName(path), ex.Message), "XferSuite");
            }
            finally
            {
                _model.Background = background;
            }
        }
    }
}
