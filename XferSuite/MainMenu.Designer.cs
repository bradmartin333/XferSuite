
namespace XferSuite
{
    partial class MainMenu
    {
        /// <summary>
        /// Required designer variable.
        /// </summary>
        private System.ComponentModel.IContainer components = null;

        /// <summary>
        /// Clean up any resources being used.
        /// </summary>
        /// <param name="disposing">true if managed resources should be disposed; otherwise, false.</param>
        protected override void Dispose(bool disposing)
        {
            if (disposing && (components != null))
            {
                components.Dispose();
            }
            base.Dispose(disposing);
        }

        #region Windows Form Designer generated code

        /// <summary>
        /// Required method for Designer support - do not modify
        /// the contents of this method with the code editor.
        /// </summary>
        private void InitializeComponent()
        {
            this.components = new System.ComponentModel.Container();
            System.ComponentModel.ComponentResourceManager resources = new System.ComponentModel.ComponentResourceManager(typeof(MainMenu));
            this.rootLayout = new System.Windows.Forms.TableLayoutPanel();
            this.accentBar = new System.Windows.Forms.Panel();
            this.toolsLayout = new System.Windows.Forms.TableLayoutPanel();
            this.btnInlinePositions = new XferSuite.Utility.TileButton();
            this.btnCameraViewer = new XferSuite.Utility.TileButton();
            this.btnSettings = new XferSuite.Utility.TileButton();
            this.toolTip = new System.Windows.Forms.ToolTip(this.components);
            this.toolTip.InitialDelay = 1000;
            this.rootLayout.SuspendLayout();
            this.toolsLayout.SuspendLayout();
            this.SuspendLayout();
            //
            // rootLayout
            //
            this.rootLayout.ColumnCount = 1;
            this.rootLayout.ColumnStyles.Add(new System.Windows.Forms.ColumnStyle(System.Windows.Forms.SizeType.Percent, 100F));
            this.rootLayout.Controls.Add(this.accentBar, 0, 0);
            this.rootLayout.Controls.Add(this.toolsLayout, 0, 1);
            this.rootLayout.Dock = System.Windows.Forms.DockStyle.Fill;
            this.rootLayout.Location = new System.Drawing.Point(0, 0);
            this.rootLayout.Margin = new System.Windows.Forms.Padding(0);
            this.rootLayout.Name = "rootLayout";
            this.rootLayout.RowCount = 2;
            this.rootLayout.RowStyles.Add(new System.Windows.Forms.RowStyle(System.Windows.Forms.SizeType.Absolute, 12F));
            this.rootLayout.RowStyles.Add(new System.Windows.Forms.RowStyle(System.Windows.Forms.SizeType.Percent, 100F));
            this.rootLayout.Size = new System.Drawing.Size(370, 152);
            this.rootLayout.TabIndex = 0;
            //
            // accentBar
            //
            this.accentBar.Dock = System.Windows.Forms.DockStyle.Fill;
            this.accentBar.Location = new System.Drawing.Point(0, 0);
            this.accentBar.Margin = new System.Windows.Forms.Padding(0);
            this.accentBar.Name = "accentBar";
            this.accentBar.Size = new System.Drawing.Size(370, 12);
            this.accentBar.TabIndex = 3;
            this.accentBar.Paint += new System.Windows.Forms.PaintEventHandler(this.AccentBar_Paint);
            //
            // toolsLayout
            //
            this.toolsLayout.ColumnCount = 3;
            this.toolsLayout.ColumnStyles.Add(new System.Windows.Forms.ColumnStyle(System.Windows.Forms.SizeType.Percent, 33.33333F));
            this.toolsLayout.ColumnStyles.Add(new System.Windows.Forms.ColumnStyle(System.Windows.Forms.SizeType.Percent, 33.33333F));
            this.toolsLayout.ColumnStyles.Add(new System.Windows.Forms.ColumnStyle(System.Windows.Forms.SizeType.Percent, 33.33333F));
            this.toolsLayout.Controls.Add(this.btnInlinePositions, 0, 0);
            this.toolsLayout.Controls.Add(this.btnCameraViewer, 1, 0);
            this.toolsLayout.Controls.Add(this.btnSettings, 2, 0);
            this.toolsLayout.Dock = System.Windows.Forms.DockStyle.Fill;
            this.toolsLayout.Location = new System.Drawing.Point(0, 12);
            this.toolsLayout.Margin = new System.Windows.Forms.Padding(0);
            this.toolsLayout.Name = "toolsLayout";
            this.toolsLayout.Padding = new System.Windows.Forms.Padding(5);
            this.toolsLayout.RowCount = 1;
            this.toolsLayout.RowStyles.Add(new System.Windows.Forms.RowStyle(System.Windows.Forms.SizeType.Percent, 100F));
            this.toolsLayout.Size = new System.Drawing.Size(370, 140);
            this.toolsLayout.TabIndex = 0;
            //
            // btnInlinePositions
            //
            this.btnInlinePositions.Cursor = System.Windows.Forms.Cursors.Hand;
            this.btnInlinePositions.Dock = System.Windows.Forms.DockStyle.Fill;
            this.btnInlinePositions.Font = new System.Drawing.Font("Segoe UI", 10F, System.Drawing.FontStyle.Regular, System.Drawing.GraphicsUnit.Point, ((byte)(0)));
            this.btnInlinePositions.Image = ((System.Drawing.Image)(resources.GetObject("btnInlinePositions.Image")));
            this.btnInlinePositions.Location = new System.Drawing.Point(10, 10);
            this.btnInlinePositions.Margin = new System.Windows.Forms.Padding(5);
            this.btnInlinePositions.Name = "btnInlinePositions";
            this.btnInlinePositions.Padding = new System.Windows.Forms.Padding(0);
            this.btnInlinePositions.Size = new System.Drawing.Size(110, 120);
            this.btnInlinePositions.TabIndex = 0;
            this.btnInlinePositions.Text = "Inline Positions";
            this.toolTip.SetToolTip(this.btnInlinePositions, "Open an Inlinepositions file to plot placement accuracy");
            this.btnInlinePositions.Click += new System.EventHandler(this.BtnInlinePositions_Click);
            //
            // btnCameraViewer
            //
            this.btnCameraViewer.Cursor = System.Windows.Forms.Cursors.Hand;
            this.btnCameraViewer.Dock = System.Windows.Forms.DockStyle.Fill;
            this.btnCameraViewer.Font = new System.Drawing.Font("Segoe UI", 10F, System.Drawing.FontStyle.Regular, System.Drawing.GraphicsUnit.Point, ((byte)(0)));
            this.btnCameraViewer.Image = ((System.Drawing.Image)(resources.GetObject("btnCameraViewer.Image")));
            this.btnCameraViewer.Location = new System.Drawing.Point(130, 10);
            this.btnCameraViewer.Margin = new System.Windows.Forms.Padding(5);
            this.btnCameraViewer.Name = "btnCameraViewer";
            this.btnCameraViewer.Padding = new System.Windows.Forms.Padding(0);
            this.btnCameraViewer.Size = new System.Drawing.Size(110, 120);
            this.btnCameraViewer.TabIndex = 1;
            this.btnCameraViewer.Text = "Camera Viewer";
            this.toolTip.SetToolTip(this.btnCameraViewer, "Stream a camera with a crosshair, rotate the image and save pictures");
            this.btnCameraViewer.Click += new System.EventHandler(this.BtnCameraViewer_Click);
            //
            // btnSettings
            //
            this.btnSettings.Cursor = System.Windows.Forms.Cursors.Hand;
            this.btnSettings.Dock = System.Windows.Forms.DockStyle.Fill;
            this.btnSettings.Font = new System.Drawing.Font("Segoe UI", 10F, System.Drawing.FontStyle.Regular, System.Drawing.GraphicsUnit.Point, ((byte)(0)));
            this.btnSettings.Image = ((System.Drawing.Image)(resources.GetObject("btnSettings.Image")));
            this.btnSettings.Location = new System.Drawing.Point(250, 10);
            this.btnSettings.Margin = new System.Windows.Forms.Padding(5);
            this.btnSettings.Name = "btnSettings";
            this.btnSettings.Padding = new System.Windows.Forms.Padding(0);
            this.btnSettings.Size = new System.Drawing.Size(110, 120);
            this.btnSettings.TabIndex = 2;
            this.btnSettings.Text = "Settings";
            this.toolTip.SetToolTip(this.btnSettings, "Tool parameters, updates and documentation");
            this.btnSettings.Click += new System.EventHandler(this.BtnSettings_Click);
            //
            // MainMenu
            //
            this.AutoScaleDimensions = new System.Drawing.SizeF(6F, 13F);
            this.AutoScaleMode = System.Windows.Forms.AutoScaleMode.Font;
            this.BackColor = System.Drawing.Color.FromArgb(((int)(((byte)(236)))), ((int)(((byte)(248)))), ((int)(((byte)(255)))));
            this.ClientSize = new System.Drawing.Size(370, 152);
            this.Controls.Add(this.rootLayout);
            this.DoubleBuffered = true;
            this.FormBorderStyle = System.Windows.Forms.FormBorderStyle.FixedSingle;
            this.Icon = ((System.Drawing.Icon)(resources.GetObject("$this.Icon")));
            this.MaximizeBox = false;
            this.Name = "MainMenu";
            this.StartPosition = System.Windows.Forms.FormStartPosition.CenterScreen;
            this.Text = "XferSuite v0.0";
            this.Load += new System.EventHandler(this.MainMenu_Load);
            this.rootLayout.ResumeLayout(false);
            this.rootLayout.PerformLayout();
            this.toolsLayout.ResumeLayout(false);
            this.ResumeLayout(false);

        }

        #endregion
        private System.Windows.Forms.TableLayoutPanel rootLayout;
        private System.Windows.Forms.Panel accentBar;
        private System.Windows.Forms.TableLayoutPanel toolsLayout;
        private XferSuite.Utility.TileButton btnInlinePositions;
        private XferSuite.Utility.TileButton btnCameraViewer;
        private XferSuite.Utility.TileButton btnSettings;
        private System.Windows.Forms.ToolTip toolTip;
    }
}

