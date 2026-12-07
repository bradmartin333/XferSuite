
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
            this.headerLayout = new System.Windows.Forms.TableLayoutPanel();
            this.lblTitle = new System.Windows.Forms.Label();
            this.lblVersion = new System.Windows.Forms.Label();
            this.btnSettings = new System.Windows.Forms.Button();
            this.toolsLayout = new System.Windows.Forms.TableLayoutPanel();
            this.btnInlinePositions = new System.Windows.Forms.Button();
            this.btnCameraViewer = new System.Windows.Forms.Button();
            this.toolTip = new System.Windows.Forms.ToolTip(this.components);
            this.rootLayout.SuspendLayout();
            this.headerLayout.SuspendLayout();
            this.toolsLayout.SuspendLayout();
            this.SuspendLayout();
            //
            // rootLayout
            //
            this.rootLayout.ColumnCount = 1;
            this.rootLayout.ColumnStyles.Add(new System.Windows.Forms.ColumnStyle(System.Windows.Forms.SizeType.Percent, 100F));
            this.rootLayout.Controls.Add(this.headerLayout, 0, 0);
            this.rootLayout.Controls.Add(this.toolsLayout, 0, 1);
            this.rootLayout.Dock = System.Windows.Forms.DockStyle.Fill;
            this.rootLayout.Location = new System.Drawing.Point(0, 0);
            this.rootLayout.Margin = new System.Windows.Forms.Padding(0);
            this.rootLayout.Name = "rootLayout";
            this.rootLayout.RowCount = 2;
            this.rootLayout.RowStyles.Add(new System.Windows.Forms.RowStyle(System.Windows.Forms.SizeType.AutoSize));
            this.rootLayout.RowStyles.Add(new System.Windows.Forms.RowStyle(System.Windows.Forms.SizeType.Percent, 100F));
            this.rootLayout.Size = new System.Drawing.Size(384, 241);
            this.rootLayout.TabIndex = 0;
            //
            // headerLayout
            //
            this.headerLayout.AutoSize = true;
            this.headerLayout.AutoSizeMode = System.Windows.Forms.AutoSizeMode.GrowAndShrink;
            this.headerLayout.BackColor = System.Drawing.Color.White;
            this.headerLayout.ColumnCount = 2;
            this.headerLayout.ColumnStyles.Add(new System.Windows.Forms.ColumnStyle(System.Windows.Forms.SizeType.Percent, 100F));
            this.headerLayout.ColumnStyles.Add(new System.Windows.Forms.ColumnStyle());
            this.headerLayout.Controls.Add(this.lblTitle, 0, 0);
            this.headerLayout.Controls.Add(this.lblVersion, 0, 1);
            this.headerLayout.Controls.Add(this.btnSettings, 1, 0);
            this.headerLayout.Dock = System.Windows.Forms.DockStyle.Fill;
            this.headerLayout.Location = new System.Drawing.Point(0, 0);
            this.headerLayout.Margin = new System.Windows.Forms.Padding(0);
            this.headerLayout.Name = "headerLayout";
            this.headerLayout.Padding = new System.Windows.Forms.Padding(14, 10, 14, 10);
            this.headerLayout.RowCount = 2;
            this.headerLayout.RowStyles.Add(new System.Windows.Forms.RowStyle());
            this.headerLayout.RowStyles.Add(new System.Windows.Forms.RowStyle());
            this.headerLayout.Size = new System.Drawing.Size(384, 69);
            this.headerLayout.TabIndex = 0;
            //
            // lblTitle
            //
            this.lblTitle.AutoSize = true;
            this.lblTitle.Font = new System.Drawing.Font("Segoe UI Semibold", 16F, System.Drawing.FontStyle.Bold, System.Drawing.GraphicsUnit.Point, ((byte)(0)));
            this.lblTitle.ForeColor = System.Drawing.Color.FromArgb(((int)(((byte)(32)))), ((int)(((byte)(32)))), ((int)(((byte)(32)))));
            this.lblTitle.Location = new System.Drawing.Point(14, 10);
            this.lblTitle.Margin = new System.Windows.Forms.Padding(0);
            this.lblTitle.Name = "lblTitle";
            this.lblTitle.Size = new System.Drawing.Size(96, 30);
            this.lblTitle.TabIndex = 0;
            this.lblTitle.Text = "XferSuite";
            //
            // lblVersion
            //
            this.lblVersion.AutoSize = true;
            this.lblVersion.Font = new System.Drawing.Font("Segoe UI", 9F, System.Drawing.FontStyle.Regular, System.Drawing.GraphicsUnit.Point, ((byte)(0)));
            this.lblVersion.ForeColor = System.Drawing.Color.DimGray;
            this.lblVersion.Location = new System.Drawing.Point(16, 40);
            this.lblVersion.Margin = new System.Windows.Forms.Padding(2, 0, 0, 0);
            this.lblVersion.Name = "lblVersion";
            this.lblVersion.Size = new System.Drawing.Size(73, 15);
            this.lblVersion.TabIndex = 1;
            this.lblVersion.Text = "Version 0.0";
            //
            // btnSettings
            //
            this.btnSettings.Anchor = System.Windows.Forms.AnchorStyles.Right;
            this.btnSettings.AutoSize = true;
            this.btnSettings.AutoSizeMode = System.Windows.Forms.AutoSizeMode.GrowAndShrink;
            this.btnSettings.Cursor = System.Windows.Forms.Cursors.Hand;
            this.btnSettings.FlatAppearance.BorderSize = 0;
            this.btnSettings.FlatAppearance.MouseDownBackColor = System.Drawing.Color.LightSeaGreen;
            this.btnSettings.FlatAppearance.MouseOverBackColor = System.Drawing.Color.PowderBlue;
            this.btnSettings.FlatStyle = System.Windows.Forms.FlatStyle.Flat;
            this.btnSettings.Font = new System.Drawing.Font("Segoe UI", 9F, System.Drawing.FontStyle.Regular, System.Drawing.GraphicsUnit.Point, ((byte)(0)));
            this.btnSettings.Image = ((System.Drawing.Image)(resources.GetObject("btnSettings.Image")));
            this.btnSettings.ImageAlign = System.Drawing.ContentAlignment.MiddleLeft;
            this.btnSettings.Location = new System.Drawing.Point(287, 18);
            this.btnSettings.Margin = new System.Windows.Forms.Padding(0);
            this.btnSettings.Name = "btnSettings";
            this.btnSettings.Padding = new System.Windows.Forms.Padding(4);
            this.headerLayout.SetRowSpan(this.btnSettings, 2);
            this.btnSettings.Size = new System.Drawing.Size(83, 33);
            this.btnSettings.TabIndex = 2;
            this.btnSettings.Text = "Settings";
            this.btnSettings.TextImageRelation = System.Windows.Forms.TextImageRelation.ImageBeforeText;
            this.toolTip.SetToolTip(this.btnSettings, "Tool parameters, updates and documentation");
            this.btnSettings.UseVisualStyleBackColor = false;
            this.btnSettings.Click += new System.EventHandler(this.BtnSettings_Click);
            //
            // toolsLayout
            //
            this.toolsLayout.ColumnCount = 2;
            this.toolsLayout.ColumnStyles.Add(new System.Windows.Forms.ColumnStyle(System.Windows.Forms.SizeType.Percent, 50F));
            this.toolsLayout.ColumnStyles.Add(new System.Windows.Forms.ColumnStyle(System.Windows.Forms.SizeType.Percent, 50F));
            this.toolsLayout.Controls.Add(this.btnInlinePositions, 0, 0);
            this.toolsLayout.Controls.Add(this.btnCameraViewer, 1, 0);
            this.toolsLayout.Dock = System.Windows.Forms.DockStyle.Fill;
            this.toolsLayout.Location = new System.Drawing.Point(0, 69);
            this.toolsLayout.Margin = new System.Windows.Forms.Padding(0);
            this.toolsLayout.Name = "toolsLayout";
            this.toolsLayout.Padding = new System.Windows.Forms.Padding(8);
            this.toolsLayout.RowCount = 1;
            this.toolsLayout.RowStyles.Add(new System.Windows.Forms.RowStyle(System.Windows.Forms.SizeType.Percent, 100F));
            this.toolsLayout.Size = new System.Drawing.Size(384, 172);
            this.toolsLayout.TabIndex = 1;
            //
            // btnInlinePositions
            //
            this.btnInlinePositions.BackColor = System.Drawing.Color.White;
            this.btnInlinePositions.Cursor = System.Windows.Forms.Cursors.Hand;
            this.btnInlinePositions.Dock = System.Windows.Forms.DockStyle.Fill;
            this.btnInlinePositions.FlatAppearance.BorderColor = System.Drawing.Color.Gainsboro;
            this.btnInlinePositions.FlatAppearance.MouseDownBackColor = System.Drawing.Color.LawnGreen;
            this.btnInlinePositions.FlatAppearance.MouseOverBackColor = System.Drawing.Color.PaleGreen;
            this.btnInlinePositions.FlatStyle = System.Windows.Forms.FlatStyle.Flat;
            this.btnInlinePositions.Font = new System.Drawing.Font("Segoe UI", 10F, System.Drawing.FontStyle.Regular, System.Drawing.GraphicsUnit.Point, ((byte)(0)));
            this.btnInlinePositions.Image = ((System.Drawing.Image)(resources.GetObject("btnInlinePositions.Image")));
            this.btnInlinePositions.ImageAlign = System.Drawing.ContentAlignment.BottomCenter;
            this.btnInlinePositions.Location = new System.Drawing.Point(14, 14);
            this.btnInlinePositions.Margin = new System.Windows.Forms.Padding(6);
            this.btnInlinePositions.Name = "btnInlinePositions";
            this.btnInlinePositions.Padding = new System.Windows.Forms.Padding(0, 12, 0, 12);
            this.btnInlinePositions.Size = new System.Drawing.Size(172, 144);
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
            this.btnCameraViewer.FlatAppearance.BorderColor = System.Drawing.Color.Gainsboro;
            this.btnCameraViewer.FlatAppearance.MouseDownBackColor = System.Drawing.Color.LawnGreen;
            this.btnCameraViewer.FlatAppearance.MouseOverBackColor = System.Drawing.Color.PaleGreen;
            this.btnCameraViewer.FlatStyle = System.Windows.Forms.FlatStyle.Flat;
            this.btnCameraViewer.Font = new System.Drawing.Font("Segoe UI", 10F, System.Drawing.FontStyle.Regular, System.Drawing.GraphicsUnit.Point, ((byte)(0)));
            this.btnCameraViewer.Image = ((System.Drawing.Image)(resources.GetObject("btnCameraViewer.Image")));
            this.btnCameraViewer.ImageAlign = System.Drawing.ContentAlignment.BottomCenter;
            this.btnCameraViewer.Location = new System.Drawing.Point(198, 14);
            this.btnCameraViewer.Margin = new System.Windows.Forms.Padding(6);
            this.btnCameraViewer.Name = "btnCameraViewer";
            this.btnCameraViewer.Padding = new System.Windows.Forms.Padding(0, 12, 0, 12);
            this.btnCameraViewer.Size = new System.Drawing.Size(172, 144);
            this.btnCameraViewer.TabIndex = 1;
            this.btnCameraViewer.Text = "Camera Viewer";
            this.btnCameraViewer.TextAlign = System.Drawing.ContentAlignment.TopCenter;
            this.btnCameraViewer.TextImageRelation = System.Windows.Forms.TextImageRelation.ImageAboveText;
            this.toolTip.SetToolTip(this.btnCameraViewer, "Stream a camera with a crosshair, rotate the image and save pictures");
            this.btnCameraViewer.UseVisualStyleBackColor = false;
            this.btnCameraViewer.Click += new System.EventHandler(this.BtnCameraViewer_Click);
            //
            // MainMenu
            //
            this.AutoScaleDimensions = new System.Drawing.SizeF(6F, 13F);
            this.AutoScaleMode = System.Windows.Forms.AutoScaleMode.Font;
            this.BackColor = System.Drawing.Color.WhiteSmoke;
            this.ClientSize = new System.Drawing.Size(384, 241);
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
            this.headerLayout.ResumeLayout(false);
            this.headerLayout.PerformLayout();
            this.toolsLayout.ResumeLayout(false);
            this.ResumeLayout(false);

        }

        #endregion
        private System.Windows.Forms.TableLayoutPanel rootLayout;
        private System.Windows.Forms.TableLayoutPanel headerLayout;
        private System.Windows.Forms.Label lblTitle;
        private System.Windows.Forms.Label lblVersion;
        private System.Windows.Forms.Button btnSettings;
        private System.Windows.Forms.TableLayoutPanel toolsLayout;
        private System.Windows.Forms.Button btnInlinePositions;
        private System.Windows.Forms.Button btnCameraViewer;
        private System.Windows.Forms.ToolTip toolTip;
    }
}

