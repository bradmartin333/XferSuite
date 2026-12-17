using System;
using System.IO;
using System.Linq;
using System.Windows.Forms;
using XferHelper;

namespace XferSuite
{
    public partial class MainMenu : Form
    {
        public static int MajorVersion = 4;
        public static int MinorVerson = 12;
        public static readonly Settings Settings = new Settings();

        /// <summary>Inlinepositions files given when XferSuite was started, to open once it shows</summary>
        private readonly string[] _StartFiles = new string[0];

        public MainMenu()
        {
            InitializeComponent();
            Text = string.Format("XferSuite v{0}.{1}", MajorVersion, MinorVerson);
            foreach (Button b in tableLayoutPanel.Controls.OfType<Button>())
            {
                ToolTip tip = new ToolTip { InitialDelay = 0 };
                tip.SetToolTip(b, b.AccessibleName);
            }
        }

        /// <param name="files">Inlinepositions files to open in Inline Positions, merged, once the menu shows</param>
        public MainMenu(string[] files) : this()
        {
            _StartFiles = files ?? new string[0];
        }

        protected override void OnFormClosing(FormClosingEventArgs e)
        {
            foreach (Apps.Camera.CameraViewer cameraViewer in Application.OpenForms.OfType<Apps.Camera.CameraViewer>())
                cameraViewer.EndStream();
            base.OnFormClosing(e);
        }

        private void Btn_Click(object sender, EventArgs e)
        {
            Button btn = (Button)sender;
            int idx = int.Parse(btn.Tag.ToString());
            string[] paths = GetPaths(idx);
            if (paths == null) return;
            CreateForm(idx, paths);
        }

        /// <returns>The files a tool opens, none for a tool that opens without one, or null if cancelled</returns>
        private string[] GetPaths(int idx)
        {
            switch (idx)
            {
                case 0:
                    // Several files are merged into one window
                    return OpenFiles("Open Inlinepositions Files", "txt file (*.txt)|*.txt");
                case 2:
                    string path = OpenFile("Open a SEYRUP file", "SEYRUP file (*.seyrup)|*.seyrup");
                    return path == null ? null : new[] { path };
                default:
                    return new string[0];
            }
        }

        private void CreateForm(int idx, string[] paths)
        {
            Form form;
            switch (idx)
            {
                case 0:
                    using (new Utility.HourGlass())
                    {
                        if (!paths.All(path => VerifyPath(path, idx, paths.Length > 1))) return;
                        string name = new FileInfo(paths[0]).Name;
                        if (paths.Length > 1) name += $" (+{paths.Length - 1} more)";
                        form = new Apps.InlinePositions.MetroGraphs(paths) { Text = name };
                    }
                    break;
                case 1:
                    using (new Utility.HourGlass())
                    {
                        // Opens on the demo; the window's buttons open real files
                        form = new Apps.PrintSim.PrintSimulator();
                    }
                    break;
                case 2:
                    using (new Utility.HourGlass())
                    {
                        form = new Apps.SEYR.ParseSEYR(paths[0]);
                    }
                    break;
                case 3:
                    form = new Apps.Camera.CameraViewer();
                    break;
                case 4:
                    form = new AdvancedTools.SelectTool();
                    break;
                default:
                    return;
            }
            form.Activated += Form_Activated;
            form.Show();
            Settings.PropertyGrid.SelectedObject = form;
        }

        public static void Form_Activated(object sender, EventArgs e)
        {
            if (!Settings.IsDisposed) // Prevents error on app close
                Settings.PropertyGrid.SelectedObject = sender;
        }

        private void BtnSettings_Click(object sender, EventArgs e)
        {
            Settings.Show();
            Settings.BringToFront();
        }

        public static string OpenFile(string title, string filter)
        {
            using (OpenFileDialog openFileDialog = new OpenFileDialog())
            {
                openFileDialog.RestoreDirectory = true;
                openFileDialog.Title = title;
                openFileDialog.Filter = filter;
                if (openFileDialog.ShowDialog() == DialogResult.OK)
                    return openFileDialog.FileName;
            }
            return null;
        }

        public static string[] OpenFiles(string title, string filter)
        {
            using (OpenFileDialog openFileDialog = new OpenFileDialog())
            {
                openFileDialog.RestoreDirectory = true;
                openFileDialog.Title = title;
                openFileDialog.Filter = filter;
                openFileDialog.Multiselect = true;
                if (openFileDialog.ShowDialog() == DialogResult.OK)
                    return openFileDialog.FileNames;
            }
            return null;
        }

        public static string SaveFile(string title, string filter)
        {
            using (SaveFileDialog saveFileDialog = new SaveFileDialog())
            {
                saveFileDialog.RestoreDirectory = true;
                saveFileDialog.Title = title;
                saveFileDialog.Filter = filter;
                if (saveFileDialog.ShowDialog() == DialogResult.OK)
                    return saveFileDialog.FileName;
            }
            return null;
        }

        /// <param name="named">Whether to name the file in a message, when it's one of several</param>
        private bool VerifyPath(string path, int idx, bool named = false)
        {
            string file = named ? new FileInfo(path).Name + "\n\n" : string.Empty;
            int result = -1;
            switch (idx)
            {
                case 0:
                    result = Metro.verify(path);
                    break;
                default:
                    break;
            }
            if (result == -1) return false;
            switch (result)
            {
                case 0:
                    MessageBox.Show(file + "Insufficient data in file", "XferSuite");
                    return false;
                case 1:
                case 2:
                    return true;
                default:
                    string[] missing = idx == 0 ? Metro.missingColumns(path) : new string[0];
                    MessageBox.Show(file + (missing.Length > 0
                        ? "Invalid file\n\nMissing columns: " + string.Join(", ", missing)
                        : "Invalid file"), "XferSuite");
                    return false;
            }
        }

        private void MainMenu_Load(object sender, EventArgs e)
        {
            Settings.CheckForUpdates();
            if (_StartFiles.Length > 0) BeginInvoke(new Action(OpenStartFiles));
        }

        /// <summary>Opens the files XferSuite was started with, as if chosen in Inline Positions' open dialog</summary>
        private void OpenStartFiles()
        {
            string[] missing = _StartFiles.Where(path => !File.Exists(path)).ToArray();
            if (missing.Length > 0)
                MessageBox.Show("Can't find\n\n" + string.Join("\n", missing), "XferSuite");
            string[] found = _StartFiles.Where(File.Exists).Select(Path.GetFullPath).ToArray();
            if (found.Length > 0) CreateForm(0, found);
        }
    }
}
