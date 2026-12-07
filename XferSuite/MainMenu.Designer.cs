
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
            this.btnInlinePositions = new System.Windows.Forms.Button();
            this.btnCameraViewer = new System.Windows.Forms.Button();
            this.btnSettings = new System.Windows.Forms.Button();
            this.toolTip = new System.Windows.Forms.ToolTip(this.components);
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
            this.rootLayout.Controls.Add(this.btnSettings, 0, 2);
            this.rootLayout.Dock = System.Windows.Forms.DockStyle.Fill;
            this.rootLayout.Location = new System.Drawing.Point(0, 0);
            this.rootLayout.Margin = new System.Windows.Forms.Padding(0);
            this.rootLayout.Name = "rootLayout";
            this.rootLayout.RowCount = 3;
            this.rootLayout.RowStyles.Add(new System.Windows.Forms.RowStyle(System.Windows.Forms.SizeType.Absolute, 12F));
            this.rootLayout.RowStyles.Add(new System.Windows.Forms.RowStyle(System.Windows.Forms.SizeType.Percent, 100F));
            this.rootLayout.RowStyles.Add(new System.Windows.Forms.RowStyle());
            this.rootLayout.Size = new System.Drawing.Size(384, 222);
            this.rootLayout.TabIndex = 0;
            //
            // accentBar
            //
            this.accentBar.Dock = System.Windows.Forms.DockStyle.Fill;
            this.accentBar.Location = new System.Drawing.Point(0, 0);
            this.accentBar.Margin = new System.Windows.Forms.Padding(0);
            this.accentBar.Name = "accentBar";
            this.accentBar.Size = new System.Drawing.Size(384, 12);
            this.accentBar.TabIndex = 3;
            this.accentBar.Paint += new System.Windows.Forms.PaintEventHandler(this.AccentBar_Paint);
            //
            // toolsLayout
            //
            this.toolsLayout.ColumnCount = 2;
            this.toolsLayout.ColumnStyles.Add(new System.Windows.Forms.ColumnStyle(System.Windows.Forms.SizeType.Percent, 50F));
            this.toolsLayout.ColumnStyles.Add(new System.Windows.Forms.ColumnStyle(System.Windows.Forms.SizeType.Percent, 50F));
            this.toolsLayout.Controls.Add(this.btnInlinePositions, 0, 0);
            this.toolsLayout.Controls.Add(this.btnCameraViewer, 1, 0);
            this.toolsLayout.Dock = System.Windows.Forms.DockStyle.Fill;
            this.toolsLayout.Location = new System.Drawing.Point(0, 12);
            this.toolsLayout.Margin = new System.Windows.Forms.Padding(0);
            this.toolsLayout.Name = "toolsLayout";
            this.toolsLayout.Padding = new System.Windows.Forms.Padding(8, 4, 8, 0);
            this.toolsLayout.RowCount = 1;
            this.toolsLayout.RowStyles.Add(new System.Windows.Forms.RowStyle(System.Windows.Forms.SizeType.Percent, 100F));
            this.toolsLayout.Size = new System.Drawing.Size(384, 173);
            this.toolsLayout.TabIndex = 0;
            //
            // btnInlinePositions
            //
            this.btnInlinePositions.BackColor = System.Drawing.Color.White;
            this.btnInlinePositions.Cursor = System.Windows.Forms.Cursors.Hand;
            this.btnInlinePositions.Dock = System.Windows.Forms.DockStyle.Fill;
            this.btnInlinePositions.FlatAppearance.BorderColor = System.Drawing.Color.FromArgb(((int)(((byte)(140)))), ((int)(((byte)(214)))), ((int)(((byte)(245)))));
            this.btnInlinePositions.FlatAppearance.MouseDownBackColor = System.Drawing.Color.FromArgb(((int)(((byte)(178)))), ((int)(((byte)(245)))), ((int)(((byte)(160)))));
            this.btnInlinePositions.FlatAppearance.MouseOverBackColor = System.Drawing.Color.FromArgb(((int)(((byte)(226)))), ((int)(((byte)(252)))), ((int)(((byte)(218)))));
            this.btnInlinePositions.FlatStyle = System.Windows.Forms.FlatStyle.Flat;
            this.btnInlinePositions.Font = new System.Drawing.Font("Segoe UI", 10F, System.Drawing.FontStyle.Regular, System.Drawing.GraphicsUnit.Point, ((byte)(0)));
            this.btnInlinePositions.Image = ((System.Drawing.Image)(resources.GetObject("btnInlinePositions.Image")));
            this.btnInlinePositions.ImageAlign = System.Drawing.ContentAlignment.BottomCenter;
            this.btnInlinePositions.Location = new System.Drawing.Point(14, 16);
            this.btnInlinePositions.Margin = new System.Windows.Forms.Padding(6);
            this.btnInlinePositions.Name = "btnInlinePositions";
            this.btnInlinePositions.Padding = new System.Windows.Forms.Padding(0, 12, 0, 12);
            this.btnInlinePositions.Size = new System.Drawing.Size(172, 151);
            this.btnInlinePositions.TabIndex = 0;
            this.btnInlinePositions.Text = "Inline Positions";
            this.btnInlinePositions.TextAlign = System.Drawing.ContentAlignment.TopCenter;
            this.btnInlinePositions.TextImageRelation = System.Windows.Forms.TextImageRelation.ImageAboveText;
            this.toolTip.SetToolTip(this.btnInlinePositions, "Open an Inlinepositions file to plot placement accuracy");
            this.btnInlinePositions.UseVisualStyleBackColor = false;
            this.btnInlinePositions.Click += new System.EventHandler(this.BtnInlinePositions_Click);
            //
            // btnCameraViewer
            //
            this.btnCameraViewer.BackColor = System.Drawing.Color.White;
            this.btnCameraViewer.Cursor = System.Windows.Forms.Cursors.Hand;
            this.btnCameraViewer.Dock = System.Windows.Forms.DockStyle.Fill;
            this.btnCameraViewer.FlatAppearance.BorderColor = System.Drawing.Color.FromArgb(((int)(((byte)(140)))), ((int)(((byte)(214)))), ((int)(((byte)(245)))));
            this.btnCameraViewer.FlatAppearance.MouseDownBackColor = System.Drawing.Color.FromArgb(((int)(((byte)(178)))), ((int)(((byte)(245)))), ((int)(((byte)(160)))));
            this.btnCameraViewer.FlatAppearance.MouseOverBackColor = System.Drawing.Color.FromArgb(((int)(((byte)(226)))), ((int)(((byte)(252)))), ((int)(((byte)(218)))));
            this.btnCameraViewer.FlatStyle = System.Windows.Forms.FlatStyle.Flat;
            this.btnCameraViewer.Font = new System.Drawing.Font("Segoe UI", 10F, System.Drawing.FontStyle.Regular, System.Drawing.GraphicsUnit.Point, ((byte)(0)));
            this.btnCameraViewer.Image = ((System.Drawing.Image)(resources.GetObject("btnCameraViewer.Image")));
            this.btnCameraViewer.ImageAlign = System.Drawing.ContentAlignment.BottomCenter;
            this.btnCameraViewer.Location = new System.Drawing.Point(198, 16);
            this.btnCameraViewer.Margin = new System.Windows.Forms.Padding(6);
            this.btnCameraViewer.Name = "btnCameraViewer";
            this.btnCameraViewer.Padding = new System.Windows.Forms.Padding(0, 12, 0, 12);
            this.btnCameraViewer.Size = new System.Drawing.Size(172, 151);
            this.btnCameraViewer.TabIndex = 1;
            this.btnCameraViewer.Text = "Camera Viewer";
            this.btnCameraViewer.TextAlign = System.Drawing.ContentAlignment.TopCenter;
            this.btnCameraViewer.TextImageRelation = System.Windows.Forms.TextImageRelation.ImageAboveText;
            this.toolTip.SetToolTip(this.btnCameraViewer, "Stream a camera with a crosshair, rotate the image and save pictures");
            this.btnCameraViewer.UseVisualStyleBackColor = false;
            this.btnCameraViewer.Click += new System.EventHandler(this.BtnCameraViewer_Click);
            //
            // btnSettings
            //
            this.btnSettings.Anchor = System.Windows.Forms.AnchorStyles.Right;
            this.btnSettings.AutoSize = true;
            this.btnSettings.AutoSizeMode = System.Windows.Forms.AutoSizeMode.GrowAndShrink;
            this.btnSettings.Cursor = System.Windows.Forms.Cursors.Hand;
            this.btnSettings.FlatAppearance.BorderSize = 0;
            this.btnSettings.FlatAppearance.MouseDownBackColor = System.Drawing.Color.FromArgb(((int)(((byte)(140)))), ((int)(((byte)(214)))), ((int)(((byte)(245)))));
            this.btnSettings.FlatAppearance.MouseOverBackColor = System.Drawing.Color.FromArgb(((int)(((byte)(204)))), ((int)(((byte)(237)))), ((int)(((byte)(252)))));
            this.btnSettings.FlatStyle = System.Windows.Forms.FlatStyle.Flat;
            this.btnSettings.Font = new System.Drawing.Font("Segoe UI", 9F, System.Drawing.FontStyle.Regular, System.Drawing.GraphicsUnit.Point, ((byte)(0)));
            this.btnSettings.Image = ((System.Drawing.Image)(resources.GetObject("btnSettings.Image")));
            this.btnSettings.ImageAlign = System.Drawing.ContentAlignment.MiddleLeft;
            this.btnSettings.Location = new System.Drawing.Point(287, 180);
            this.btnSettings.Margin = new System.Windows.Forms.Padding(0, 4, 14, 8);
            this.btnSettings.Name = "btnSettings";
            this.btnSettings.Padding = new System.Windows.Forms.Padding(4, 2, 4, 2);
            this.btnSettings.Size = new System.Drawing.Size(83, 29);
            this.btnSettings.TabIndex = 2;
            this.btnSettings.Text = "Settings";
            this.btnSettings.TextImageRelation = System.Windows.Forms.TextImageRelation.ImageBeforeText;
            this.toolTip.SetToolTip(this.btnSettings, "Tool parameters, updates and documentation");
            this.btnSettings.UseVisualStyleBackColor = false;
            this.btnSettings.Click += new System.EventHandler(this.BtnSettings_Click);
            //
            // MainMenu
            //
            this.AutoScaleDimensions = new System.Drawing.SizeF(6F, 13F);
            this.AutoScaleMode = System.Windows.Forms.AutoScaleMode.Font;
            this.BackColor = System.Drawing.Color.FromArgb(((int)(((byte)(236)))), ((int)(((byte)(248)))), ((int)(((byte)(255)))));
            this.ClientSize = new System.Drawing.Size(384, 222);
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
        private System.Windows.Forms.Button btnInlinePositions;
        private System.Windows.Forms.Button btnCameraViewer;
        private System.Windows.Forms.Button btnSettings;
        private System.Windows.Forms.ToolTip toolTip;
    }
}

