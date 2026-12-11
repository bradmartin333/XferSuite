using Accord.Video;
using Accord.Video.DirectShow;
using System;
using System.Linq;
using System.Drawing;
using System.Windows.Forms;
using System.IO;
using static XferSuite.Apps.Camera.CameraLayout;

namespace XferSuite.Apps.Camera
{
    public partial class CameraViewer : Form
    {
        // Session Memory
        private readonly string MemoryPath = CameraLayout.SavePath;
        private CameraLayout CameraLayout;

        // Video Feed
        private readonly FilterInfoCollection VideoDevices;
        private VideoCaptureDevice VideoSource;

        // Controls
        private readonly Splitter Splitter = new Splitter() { Dock = DockStyle.Left, MinExtra = 100, MinSize = 75 };
        private readonly ListBox ListBox = new ListBox() { Dock = DockStyle.Left };
        private readonly PictureBox PictureBox = new PictureBox() { Dock = DockStyle.Fill, BackgroundImageLayout = ImageLayout.Zoom, SizeMode = PictureBoxSizeMode.Zoom };

        // UI Elements
        private Size LastSize = Size.Empty;
        private Color Color = Color.LawnGreen;
        private RotateFlipTypeSubset RotateFlipType = RotateFlipTypeSubset.RotateNoneFlipNone;
        private int FramePending = 0; // 1 while a frame is queued for the UI thread
        private Bitmap PendingFrame; // The queued frame, owned by whoever takes it first so it is disposed exactly once

        public CameraViewer()
        {
            InitializeComponent();
            Controls.AddRange(new Control[] { PictureBox, Splitter, ListBox });
            ListBox.SelectedIndexChanged += ListBox_SelectedIndexChanged;
            VideoDevices = new FilterInfoCollection(FilterCategory.VideoInputDevice);
            ListBox.Items.AddRange(VideoDevices.Select(x => x.Name).ToArray());
            ResizeEnd += CameraViewer_WindowChanged; // Fires once at the end of a move or resize
            ToolStripComboBoxRotateFlip.Items.AddRange(Enum.GetNames(typeof(RotateFlipTypeSubset)));
            ToolStripComboBoxRotateFlip.SelectedIndexChanged += ToolStripComboBoxRotateFlip_SelectedIndexChanged;
            RestoreSessionMemory();
        }

        private void ListBox_SelectedIndexChanged(object sender, EventArgs e)
        {
            if (ListBox.SelectedIndex == -1) return;
            EndStream();
            StartStream(VideoDevices[ListBox.SelectedIndex].MonikerString);
            UpdateSessionMemory();
        }

        protected override void OnFormClosing(FormClosingEventArgs e)
        {
            EndStream();
            CameraViewer_WindowChanged(this, e); // Catches maximize/restore, which don't raise ResizeEnd
            base.OnFormClosing(e);
        }

        protected override void OnFormClosed(FormClosedEventArgs e)
        {
            // The stream has stopped, so a frame still queued for the UI thread will never be shown
            System.Threading.Interlocked.Exchange(ref PendingFrame, null)?.Dispose();
            FramePending = 0;
            base.OnFormClosed(e);
        }

        private void StartStream(string moniker)
        {
            try
            {
                CameraLayout.CamID = moniker;
                VideoSource = new VideoCaptureDevice(moniker);
                VideoSource.NewFrame += new NewFrameEventHandler(NewFrame);
                VideoSource.Start();
            }
            catch (Exception ex)
            {
                MessageBox.Show(ex.ToString());
            }  
        }

        public void EndStream()
        {
            if (VideoSource != null && VideoSource.IsRunning)
            {
                VideoSource.SignalToStop();
                VideoSource.WaitForStop();
            }
        }

        // Runs on the capture thread
        private void NewFrame(object sender, NewFrameEventArgs eventArgs)
        {
            // Drop this frame if the UI hasn't shown the previous one yet
            if (System.Threading.Interlocked.CompareExchange(ref FramePending, 1, 0) != 0) return;

            Bitmap bitmap = null;
            bool queued = false;
            try
            {
                bitmap = (Bitmap)eventArgs.Frame.Clone();
                RotateImage(ref bitmap);
                PendingFrame = bitmap;
                queued = true;
                BeginInvoke(new Action<Bitmap>(ShowFrame), bitmap);
            }
            catch (Exception ex)
            {
                // Once queued, the bitmap belongs to whoever takes it from PendingFrame first
                if (bitmap != null && (!queued || System.Threading.Interlocked.CompareExchange(ref PendingFrame, null, bitmap) == bitmap))
                    bitmap.Dispose();
                FramePending = 0;
                System.Diagnostics.Debug.WriteLine(ex);
            }
        }

        // Runs on the UI thread
        private void ShowFrame(Bitmap bitmap)
        {
            try
            {
                // The form took and disposed this frame when it closed
                if (System.Threading.Interlocked.CompareExchange(ref PendingFrame, null, bitmap) != bitmap) return;
                if (IsDisposed)
                {
                    bitmap.Dispose();
                    return;
                }
                Image old = PictureBox.BackgroundImage;
                PictureBox.BackgroundImage = bitmap;
                old?.Dispose();
                if (bitmap.Size != LastSize) DrawCrosshair();
            }
            finally
            {
                FramePending = 0;
            }
        }

        private Size RotateImage(ref Bitmap bitmap)
        {
            Enum.TryParse(RotateFlipType.ToString(), out RotateFlipType rotateFlipType);
            bitmap.RotateFlip(rotateFlipType);
            return bitmap.Size;
        }

        private void BtnToggleListView_Click(object sender, EventArgs e)
        {
            ListBox.Visible = btnToggleListView.Checked;
            if (btnToggleListView.Checked)
                btnToggleListView.Image = Properties.Resources.visible;
            else
                btnToggleListView.Image = Properties.Resources.invisible;
            UpdateSessionMemory();
        }

        private void BtnToggleCrosshair_Click(object sender, EventArgs e)
        {
            DrawCrosshair();
        }

        private void DrawCrosshair()
        {
            if (VideoSource == null || !VideoSource.IsRunning || PictureBox.BackgroundImage == null) return;
            Bitmap bitmap = new Bitmap(PictureBox.BackgroundImage.Width, PictureBox.BackgroundImage.Height);
            if (btnToggleCrosshair.Checked)
            {
                using (Pen pen = new Pen(Color.FromArgb(100, Color), bitmap.Height / 150))
                using (Graphics g = Graphics.FromImage(bitmap))
                {
                    g.DrawLine(pen, new Point(bitmap.Width / 2, 0), new Point(bitmap.Width / 2, bitmap.Height));
                    g.DrawLine(pen, new Point(0, bitmap.Height / 2), new Point(bitmap.Width, bitmap.Height / 2));
                }
            }
            Image old = PictureBox.Image;
            PictureBox.Image = bitmap;
            old?.Dispose();
            LastSize = bitmap.Size;
            UpdateSessionMemory();
        }

        private void BtnCrosshairColor_Click(object sender, EventArgs e)
        {
            if (colorDialog.ShowDialog() == DialogResult.OK)
            {
                Color = colorDialog.Color;
                DrawCrosshair();
            }
        }

        private void ToolStripComboBoxRotateFlip_SelectedIndexChanged(object sender, EventArgs e)
        {
            Enum.TryParse(ToolStripComboBoxRotateFlip.Text, out RotateFlipType);
            UpdateSessionMemory();
        }

        private void BtnSaveFrame_Click(object sender, EventArgs e)
        {
            if (VideoSource == null || !VideoSource.IsRunning || PictureBox.BackgroundImage == null) return;
            using (Bitmap bitmap = (Bitmap)PictureBox.BackgroundImage.Clone())
            using (SaveFileDialog saveFileDialog = new SaveFileDialog())
            {
                saveFileDialog.RestoreDirectory = true;
                saveFileDialog.Title = "Export Camera Frame";
                saveFileDialog.DefaultExt = ".png";
                saveFileDialog.Filter = "png file (*.png)|*.png";
                if (saveFileDialog.ShowDialog() == DialogResult.OK)
                    bitmap.Save(saveFileDialog.FileName);
            }
        }

        #region Session Memory

        private void BtnResetSessionMem_Click(object sender, EventArgs e)
        {
            DeleteFile(MemoryPath);
            DeleteFile(CameraLayout.LegacyPath);
            Close();
        }

        private static void DeleteFile(string path)
        {
            try
            {
                File.Delete(path);
            }
            catch (Exception ex) when (ex is IOException || ex is UnauthorizedAccessException)
            {
                // Nothing to reset if it can't be deleted
            }
        }

        private void CameraViewer_WindowChanged(object sender, EventArgs e)
        {
            if (File.Exists(MemoryPath)) UpdateSessionMemory();
        }

        private void UpdateSessionMemory()
        {
            if (Visible)
            {
                // A minimized window sits at -32000 and a maximized one fills the screen, so keep
                // the bounds it returns to instead
                Rectangle normal = WindowState == FormWindowState.Normal ? Bounds : RestoreBounds;
                CameraLayout.WindowSize = normal.Size;
                CameraLayout.WindowLocation = normal.Location;
                CameraLayout.ShowListView = btnToggleListView.Checked;
                CameraLayout.ShowCrosshair = btnToggleCrosshair.Checked;
                CameraLayout.CrosshairColor = Color;
                CameraLayout.RotateFlipType = RotateFlipType;
            }

            CameraLayout.Save(MemoryPath);
            btnResetSessionMem.Visible = File.Exists(MemoryPath);
        }

        private void RestoreSessionMemory()
        {
            CameraLayout = CameraLayout.Load(MemoryPath, CameraLayout.LegacyPath);
            if (CameraLayout == null)
            {
                CameraLayout = new CameraLayout();
                btnResetSessionMem.Visible = false;
                return;
            }
            if (!File.Exists(MemoryPath)) CameraLayout.Save(MemoryPath); // Moves an older binary layout to the new file

            // Restore Position, kept on a screen that is still connected
            Rectangle bounds = FitToScreens(new Rectangle(CameraLayout.WindowLocation, CameraLayout.WindowSize),
                Screen.AllScreens.Select(s => s.WorkingArea).ToArray());
            if (!bounds.IsEmpty)
            {
                StartPosition = FormStartPosition.Manual;
                Bounds = bounds;
            }
            else if (IsUsableSize(CameraLayout.WindowSize))
            {
                // Its screen is gone, so keep the size and let Windows place it
                Rectangle primary = Screen.PrimaryScreen.WorkingArea;
                Size = new Size(Math.Min(CameraLayout.WindowSize.Width, primary.Width),
                    Math.Min(CameraLayout.WindowSize.Height, primary.Height));
            }

            // Restore Options. The crosshair is drawn when the first frame arrives.
            RotateFlipType = CameraLayout.RotateFlipType;
            ToolStripComboBoxRotateFlip.Text = RotateFlipType.ToString();
            Color = CameraLayout.CrosshairColor;
            if (!CameraLayout.ShowListView) btnToggleListView.PerformClick();
            if (CameraLayout.ShowCrosshair) btnToggleCrosshair.PerformClick();

            // Start Video, if the camera is still connected
            if (VideoDevices.Cast<FilterInfo>().Any(d => d.MonikerString == CameraLayout.CamID))
                StartStream(CameraLayout.CamID);
        }

        /// <summary>
        /// Moves and shrinks a saved window so it lies inside the screen it overlaps most.
        /// </summary>
        /// <returns>The fitted bounds, or Rectangle.Empty if the window had no usable size or overlaps no screen</returns>
        internal static Rectangle FitToScreens(Rectangle saved, Rectangle[] workingAreas)
        {
            if (!IsUsableSize(saved.Size)) return Rectangle.Empty;

            Rectangle best = Rectangle.Empty;
            long bestOverlap = 0;
            foreach (Rectangle area in workingAreas)
            {
                Rectangle overlap = Rectangle.Intersect(saved, area);
                long size = (long)overlap.Width * overlap.Height;
                if (size > bestOverlap)
                {
                    bestOverlap = size;
                    best = area;
                }
            }
            if (bestOverlap == 0) return Rectangle.Empty;

            int width = Math.Min(saved.Width, best.Width);
            int height = Math.Min(saved.Height, best.Height);
            int x = Math.Max(best.Left, Math.Min(saved.X, best.Right - width));
            int y = Math.Max(best.Top, Math.Min(saved.Y, best.Bottom - height));
            return new Rectangle(x, y, width, height);
        }

        /// <summary>
        /// Whether a saved window size is worth restoring. Older versions could save the
        /// size of a minimized window, which is only a title bar.
        /// </summary>
        private static bool IsUsableSize(Size size) => size.Width >= 200 && size.Height >= 150;
        #endregion
    }
}
