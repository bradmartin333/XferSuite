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
using System.Windows.Forms;
using Sim = XferHelper.PrintSim;

namespace XferSuite.Apps.PrintSim
{
    /// <summary>
    /// Steps through a transfer map with a recipe, showing where each print picks, prints and cleans
    /// </summary>
    public partial class PrintSimulator : Form
    {
        /// <summary>
        /// Where XferPrint keeps the tool config, opened by default when it's there
        /// </summary>
        public const string DefaultToolPath = @"C:\XferPrint\XferPrintConfig.xml";

        /// <summary>
        /// Above this many recipe sites the outlines are left out, to keep the plot quick
        /// </summary>
        private const int MaxSiteOutlines = 20000;

        private int _PlayInterval = 50;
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

        private Sim.Recipe _recipe;
        private Sim.Tool _tool;
        private Sim.TransferMap _map;
        private string _recipePath;
        private string _mapPath;
        private string _toolPath;
        private Sim.Step[] _steps = new Sim.Step[0];
        private string[] _runWarnings = new string[0];
        private int _warningCount;

        /// <summary>
        /// Prints done so far, from 0 to every step
        /// </summary>
        private int _done;
        private bool _selecting;

        private readonly PlotModel _model = new PlotModel();
        private readonly RectangleBarSeries _pickSeries = new RectangleBarSeries
        {
            Title = "Picked",
            StrokeThickness = 0,
            TrackerFormatString = "Pick\nX: {2:0.###} to {3:0.###}\nY: {4:0.###} to {5:0.###}",
        };
        private readonly RectangleBarSeries _printSeries = new RectangleBarSeries
        {
            Title = "Printed",
            FillColor = OxyColor.FromAColor(180, OxyColors.BlueViolet),
            StrokeThickness = 0,
            TrackerFormatString = "Print\nX: {2:0.###} to {3:0.###}\nY: {4:0.###} to {5:0.###}",
        };
        private readonly RectangleBarSeries _cleanSeries = new RectangleBarSeries
        {
            Title = "Cleaned since the last tape index",
            FillColor = OxyColor.FromAColor(140, OxyColors.Orange),
            StrokeThickness = 0,
            TrackerFormatString = "Clean\nX: {2:0.###} to {3:0.###}\nY: {4:0.###} to {5:0.###}",
        };
        private readonly RectangleBarSeries _currentSeries = new RectangleBarSeries
        {
            Title = "Current print",
            FillColor = OxyColors.Transparent,
            StrokeColor = OxyColors.Red,
            StrokeThickness = 2,
            TrackerFormatString = "Current\nX: {2:0.###} to {3:0.###}\nY: {4:0.###} to {5:0.###}",
        };
        private readonly LineSeries _pathSeries = new LineSeries
        {
            Color = OxyColor.FromAColor(160, OxyColors.Red),
            LineStyle = LineStyle.Dash,
            StrokeThickness = 1,
            RenderInLegend = false,
            CanTrackerInterpolatePoints = false,
        };

        /// <summary>
        /// Opens the simulator on a recipe, with the tool config if this PC has one
        /// </summary>
        public PrintSimulator(string recipePath)
        {
            InitializeComponent();
            playTimer.Interval = _PlayInterval;
            plotView.Model = _model;
            if (File.Exists(DefaultToolPath)) LoadTool(DefaultToolPath, false);
            LoadRecipe(recipePath);
        }

        private void PrintSimulator_Shown(object sender, EventArgs e)
        {
            if (_recipe != null && _map == null) OpenMap();
        }

        private void PrintSimulator_FormClosing(object sender, FormClosingEventArgs e) => playTimer.Stop();

        #region Files

        private bool LoadRecipe(string path)
        {
            try
            {
                _recipe = Sim.loadRecipe(path);
                _recipePath = path;
            }
            catch (Exception ex)
            {
                ShowLoadError("recipe", path, ex);
                return false;
            }
            Simulate();
            return true;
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
            Simulate();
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

        private void BtnOpenRecipe_Click(object sender, EventArgs e)
        {
            string path = MainMenu.OpenFile("Open a XferPrint recipe", "xrec file (*.xrec)|*.xrec");
            if (path != null) LoadRecipe(path);
        }

        private void BtnOpenMap_Click(object sender, EventArgs e) => OpenMap();

        private void BtnOpenTool_Click(object sender, EventArgs e)
        {
            string path = MainMenu.OpenFile("Open the tool's XferPrintConfig.xml", "XferPrint config (*.xml)|*.xml");
            if (path != null) LoadTool(path, true);
        }

        #endregion

        /// <summary>
        /// Runs the map with the recipe from the start and redraws everything
        /// </summary>
        private void Simulate()
        {
            playTimer.Stop();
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
            _warningCount = _steps.Count(s => !s.Warnings.IsEmpty);
            _done = 0;
            listView.SelectedIndices.Clear();
            trackBar.Maximum = _steps.Length;
            trackBar.Value = 0;
            listView.VirtualListSize = _steps.Length;
            listView.Invalidate();
            UpdateText();
            MakePlot(true);
        }

        private void UpdateText()
        {
            var parts = new List<string>();
            if (_recipe != null) parts.Add("Recipe " + _recipe.Name + " (" + Path.GetFileName(_recipePath) + ")");
            if (_map != null)
                parts.Add(string.Format("Map {0}: {1} transfers{2}", Path.GetFileName(_mapPath), _map.Transfers.Length,
                    _map.LoopCount > 1 ? " x " + _map.LoopCount + " loops" : ""));
            parts.Add(_tool == null ? "No tool config" : "Tool " + _tool.Name);
            lblFiles.Text = string.Join("   |   ", parts);
            lblFiles.ToolTipText = string.Join("\n", new[] { _recipePath, _mapPath, _toolPath }.Where(p => p != null));

            var warnings = new List<string>(_runWarnings);
            if (_warningCount > 0)
                warnings.Add(string.Format("{0} print{1} with warnings", _warningCount, _warningCount == 1 ? "" : "s"));
            lblWarnings.Text = string.Join("; ", warnings);

            Text = _recipe == null ? "Print Cycle Simulation" : "Print Cycle Simulation - " + _recipe.Name;
        }

        #region Plot

        /// <summary>
        /// Draws the tool, the recipe's sites and the prints done so far
        /// </summary>
        private void MakePlot(bool resetAxes)
        {
            _model.Series.Clear();
            _model.Annotations.Clear();
            _model.Axes.Clear();
            _model.Legends.Clear();
            _model.PlotType = PlotType.Cartesian;
            _model.Legends.Add(new Legend
            {
                LegendPosition = LegendPosition.TopLeft,
                LegendPlacement = LegendPlacement.Inside,
                LegendBackground = OxyColor.FromAColor(200, OxyColors.White),
                LegendBorder = OxyColors.LightGray,
            });

            // Stage coordinates run the other way to the features on the wafers, so both axes are
            // reversed to show the wafers the way they lie on the tool
            _model.Axes.Add(new LinearAxis
            {
                Position = AxisPosition.Bottom,
                StartPosition = 1,
                EndPosition = 0,
                Title = "Stage X (mm)",
                MajorGridlineStyle = LineStyle.Dot,
                MajorGridlineColor = OxyColors.Gainsboro,
            });
            _model.Axes.Add(new LinearAxis
            {
                Position = AxisPosition.Left,
                StartPosition = 1,
                EndPosition = 0,
                Title = "Stage Y (mm)",
                MajorGridlineStyle = LineStyle.Dot,
                MajorGridlineColor = OxyColors.Gainsboro,
            });

            if (_tool != null) AddTool();
            if (_recipe != null && _ShowRecipeSites) AddRecipeSites();

            _pickSeries.FillColor = OxyColor.FromAColor(PickAlpha(), OxyColors.SeaGreen);
            foreach (var s in new Series[] { _pickSeries, _cleanSeries, _printSeries, _currentSeries, _pathSeries })
                _model.Series.Add(s);

            UpdateProgress();
            if (resetAxes) ResetView();
        }

        private void ResetView()
        {
            if (_tool != null)
            {
                const double margin = 5;
                _model.Axes[0].Zoom(-margin, _tool.StageRange.X + margin);
                _model.Axes[1].Zoom(-margin, _tool.StageRange.Y + margin);
                _model.InvalidatePlot(false);
            }
            else
            {
                _model.ResetAllAxes();
                _model.InvalidatePlot(true);
            }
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

        private void AddTool()
        {
            _model.Annotations.Add(new RectangleAnnotation
            {
                MinimumX = 0,
                MaximumX = _tool.StageRange.X,
                MinimumY = 0,
                MaximumY = _tool.StageRange.Y,
                Fill = OxyColors.Transparent,
                Stroke = OxyColors.Gray,
                StrokeThickness = 1,
                Layer = AnnotationLayer.BelowSeries,
                Text = "Stage range",
                TextHorizontalAlignment = OxyPlot.HorizontalAlignment.Left,
                TextVerticalAlignment = VerticalAlignment.Top,
                TextColor = OxyColors.Gray,
                TextPosition = new DataPoint(_tool.StageRange.X, _tool.StageRange.Y),
            });
            AddWafer(_tool.SourceWafer, _tool.SourceDiameter, OxyColors.SeaGreen, "Source");
            AddWafer(_tool.TargetWafer, _tool.TargetDiameter, OxyColors.BlueViolet, "Target");
            _model.Annotations.Add(new RectangleAnnotation
            {
                MinimumX = _tool.TapeOrigin.X - _tool.TapeSize.X,
                MaximumX = _tool.TapeOrigin.X,
                MinimumY = _tool.TapeOrigin.Y - _tool.TapeSize.Y,
                MaximumY = _tool.TapeOrigin.Y,
                Fill = OxyColor.FromAColor(25, OxyColors.Orange),
                Stroke = OxyColors.Orange,
                StrokeThickness = 2,
                Layer = AnnotationLayer.BelowSeries,
                Text = "Cleaning tape",
                TextColor = OxyColors.DarkOrange,
            });
        }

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
            _model.Annotations.Add(new TextAnnotation
            {
                Text = name,
                TextPosition = new DataPoint(center.X, center.Y - diameter / 2),
                TextVerticalAlignment = VerticalAlignment.Bottom,
                TextColor = color,
                Stroke = OxyColors.Transparent,
                Layer = AnnotationLayer.BelowSeries,
            });
        }

        /// <summary>
        /// Outlines each stamp-sized cluster the recipe can pick from and each site it can print on
        /// </summary>
        private void AddRecipeSites()
        {
            var s = _recipe.Source;
            var t = _recipe.Target;
            long count = (long)s.Regions.Cols * s.Regions.Rows * s.Clusters.Cols * s.Clusters.Rows
                + (long)t.Clusters.Cols * t.Clusters.Rows * t.Prints.Cols * t.Prints.Rows;
            if (count > MaxSiteOutlines) return;

            var sites = new RectangleBarSeries
            {
                Title = "Recipe sites",
                FillColor = OxyColors.Transparent,
                StrokeColor = OxyColors.Silver,
                StrokeThickness = 1,
                TrackerFormatString = "Recipe site\nX: {2:0.###} to {3:0.###}\nY: {4:0.###} to {5:0.###}",
            };
            for (int rr = 1; rr <= s.Regions.Rows; rr++)
                for (int rc = 1; rc <= s.Regions.Cols; rc++)
                    for (int r = 1; r <= s.Clusters.Rows; r++)
                        for (int c = 1; c <= s.Clusters.Cols; c++)
                        {
                            var p = Sim.pickPosition(_recipe, new Sim.Pick(rr, rc, r, c, 1));
                            sites.Items.Add(Footprint(p));
                        }
            for (int rr = 1; rr <= t.Clusters.Rows; rr++)
                for (int rc = 1; rc <= t.Clusters.Cols; rc++)
                    for (int r = 1; r <= t.Prints.Rows; r++)
                        for (int c = 1; c <= t.Prints.Cols; c++)
                        {
                            var p = Sim.printPosition(_recipe, new Sim.Place(rr, rc, r, c, 1, 1));
                            sites.Items.Add(Footprint(p));
                        }
            _model.Series.Add(sites);
        }

        /// <summary>
        /// The area under the stamp with the stage at a position. Later rows and columns are at
        /// lower stage positions, so the stamp's posts reach back from the position.
        /// </summary>
        private RectangleBarItem Footprint(Sim.Vec p)
        {
            var size = Sim.stampSize(_recipe);
            return new RectangleBarItem(p.X - size.X, p.Y - size.Y, p.X, p.Y);
        }

        private RectangleBarItem CleanFootprint(Sim.Vec p)
        {
            var size = Sim.cleanCell(_recipe).Item1;
            return new RectangleBarItem(p.X - size.X, p.Y - size.Y, p.X, p.Y);
        }

        /// <summary>
        /// Draws the prints done so far, and the current one on top
        /// </summary>
        private void UpdateProgress()
        {
            _pickSeries.Items.Clear();
            _printSeries.Items.Clear();
            _cleanSeries.Items.Clear();
            _currentSeries.Items.Clear();
            _pathSeries.Points.Clear();

            if (_recipe != null)
            {
                int lastIndex = 0;
                for (int i = 0; i < _done; i++)
                    if (_steps[i].TapeIndexed) lastIndex = i;

                // Loops go back over the same sites, so each footprint is drawn once
                var picks = new HashSet<Sim.Vec>();
                var prints = new HashSet<Sim.Vec>();
                var cleans = new HashSet<Sim.Vec>();
                for (int i = 0; i < _done; i++)
                {
                    var step = _steps[i];
                    if (picks.Add(step.Pick)) _pickSeries.Items.Add(Footprint(step.Pick));
                    if (prints.Add(step.Print)) _printSeries.Items.Add(Footprint(step.Print));
                    if (i >= lastIndex && step.Clean != null && cleans.Add(step.Clean.Value.Item2))
                        _cleanSeries.Items.Add(CleanFootprint(step.Clean.Value.Item2));
                }

                if (_done > 0)
                {
                    var current = _steps[_done - 1];
                    _currentSeries.Items.Add(Footprint(current.Pick));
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
                ? (_map == null ? "Open a transfer map" : "No prints")
                : string.Format("{0} / {1} prints", _done, _steps.Length);
            _model.InvalidatePlot(true);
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

        private void ListView_RetrieveVirtualItem(object sender, RetrieveVirtualItemEventArgs e)
        {
            var step = _steps[e.ItemIndex];
            var t = step.Transfer;
            string clean = step.Clean == null
                ? ""
                : string.Format("{0},{1}:{2}", step.Clean.Value.Item1.Row, step.Clean.Value.Item1.Col, step.Clean.Value.Item1.Index)
                    + (step.TapeIndexed ? " (new tape)" : "");
            string print = string.Format("{0},{1},{2},{3}", t.Place.RegionRow, t.Place.RegionCol, t.Place.Row, t.Place.Col);
            if (t.Place.StampRow != 1 || t.Place.StampCol != 1)
                print += string.Format(" post {0},{1}", t.Place.StampRow, t.Place.StampCol);
            string warnings = string.Join("; ", step.Warnings);

            e.Item = new ListViewItem(new[]
            {
                step.Number.ToString(),
                t.Id.ToString(),
                string.Format("{0},{1},{2},{3}:{4}", t.Pick.RegionRow, t.Pick.RegionCol, t.Pick.Row, t.Pick.Col, t.Pick.Index),
                print,
                clean,
                warnings,
            })
            {
                ToolTipText = string.Format("Pick at {0:0.###}, {1:0.###}\nPrint at {2:0.###}, {3:0.###}{4}{5}",
                    step.Pick.X, step.Pick.Y, step.Print.X, step.Print.Y,
                    step.Clean == null ? "" : string.Format("\nClean at {0:0.###}, {1:0.###}", step.Clean.Value.Item2.X, step.Clean.Value.Item2.Y),
                    warnings.Length == 0 ? "" : "\n" + string.Join("\n", step.Warnings)),
                BackColor = warnings.Length > 0 ? Color.MistyRose : SystemColors.Window,
            };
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
            using (var stream = File.Create(path))
                exporter.Export(_model, stream);
        }
    }
}
