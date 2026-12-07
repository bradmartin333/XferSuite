using System;
using System.Drawing;
using System.IO;
using System.Linq;
using System.Windows.Forms;
using XferHelper;

namespace XferSuite
{
    public partial class MainMenu : Form
    {
        public static int MajorVersion = 4;
        public static int MinorVerson = 11;
        public static readonly Settings Settings = new Settings();

        public MainMenu()
        {
            InitializeComponent();
            Text = string.Format("XferSuite v{0}.{1}", MajorVersion, MinorVerson);
        }

        /// <summary>The logo's blue and green, for the accent strip under the title bar</summary>
        private static readonly Color LogoBlue = Color.FromArgb(0, 185, 255);
        private static readonly Color LogoGreen = Color.FromArgb(39, 255, 0);

        private void AccentBar_Paint(object sender, PaintEventArgs e)
        {
            Rectangle bounds = accentBar.ClientRectangle;
            if (bounds.Width == 0 || bounds.Height == 0) return;
            using (var colors = new System.Drawing.Drawing2D.LinearGradientBrush(bounds, LogoBlue, LogoGreen, 0F))
                e.Graphics.FillRectangle(colors, bounds);
            // Feather the bottom edge into the background. The brush rectangle starts one pixel
            // above the strip so the top row keeps the full logo colors.
            Rectangle fadeArea = new Rectangle(bounds.X, bounds.Y - 1, bounds.Width, bounds.Height + 1);
            using (var fade = new System.Drawing.Drawing2D.LinearGradientBrush(fadeArea, Color.FromArgb(0, BackColor), BackColor, 90F))
                e.Graphics.FillRectangle(fade, bounds);
        }

        protected override void OnFormClosing(FormClosingEventArgs e)
        {
            foreach (Apps.Camera.CameraViewer cameraViewer in Application.OpenForms.OfType<Apps.Camera.CameraViewer>())
                cameraViewer.EndStream();
            base.OnFormClosing(e);
        }

        private void BtnInlinePositions_Click(object sender, EventArgs e)
        {
            string path = OpenFile("Open an Inlinepositions File", "txt file (*.txt)|*.txt");
            if (path == null) return;
            Form form;
            using (new Utility.HourGlass())
            {
                if (!VerifyInlinePositions(path)) return;
                form = new Apps.InlinePositions.MetroGraphs(path) { Text = new FileInfo(path).Name };
            }
            ShowTool(form);
        }

        private void BtnCameraViewer_Click(object sender, EventArgs e)
        {
            ShowTool(new Apps.Camera.CameraViewer());
        }

        private static void ShowTool(Form form)
        {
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

        /// <summary>
        /// Turns the Settings button into an update prompt, so a new release is noticed
        /// without opening the Settings window
        /// </summary>
        public void ShowUpdateAvailable(string version)
        {
            btnSettings.Text = $"Update to {version}";
            btnSettings.BackColor = Color.FromArgb(178, 245, 160);
            toolTip.SetToolTip(btnSettings, "A new version is available: open Settings to update");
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

        private static bool VerifyInlinePositions(string path)
        {
            switch (Metro.verify(path))
            {
                case 0:
                    MessageBox.Show("Insufficient data in file", "XferSuite");
                    return false;
                case 1:
                case 2:
                    return true;
                default:
                    MessageBox.Show("Invalid file", "XferSuite");
                    return false;
            }
        }

        private void MainMenu_Load(object sender, EventArgs e)
        {
            Settings.CheckForUpdates();
        }
    }
}
