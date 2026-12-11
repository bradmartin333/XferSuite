namespace XferSuite.Apps.PrintSim
{
    partial class PrintSimulator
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
            System.ComponentModel.ComponentResourceManager resources = new System.ComponentModel.ComponentResourceManager(typeof(PrintSimulator));
            this.toolStrip = new System.Windows.Forms.ToolStrip();
            this.btnOpenRecipe = new System.Windows.Forms.ToolStripButton();
            this.btnOpenMap = new System.Windows.Forms.ToolStripButton();
            this.btnOpenTool = new System.Windows.Forms.ToolStripButton();
            this.btnOpenDemo = new System.Windows.Forms.ToolStripButton();
            this.sepFiles = new System.Windows.Forms.ToolStripSeparator();
            this.btnFirst = new System.Windows.Forms.ToolStripButton();
            this.btnBack = new System.Windows.Forms.ToolStripButton();
            this.btnPlay = new System.Windows.Forms.ToolStripButton();
            this.btnNext = new System.Windows.Forms.ToolStripButton();
            this.btnLast = new System.Windows.Forms.ToolStripButton();
            this.sepPlay = new System.Windows.Forms.ToolStripSeparator();
            this.btnSaveImage = new System.Windows.Forms.ToolStripButton();
            this.trackBar = new System.Windows.Forms.TrackBar();
            this.splitContainer = new System.Windows.Forms.SplitContainer();
            this.plotView = new OxyPlot.WindowsForms.PlotView();
            this.listView = new System.Windows.Forms.ListView();
            this.colNumber = ((System.Windows.Forms.ColumnHeader)(new System.Windows.Forms.ColumnHeader()));
            this.colId = ((System.Windows.Forms.ColumnHeader)(new System.Windows.Forms.ColumnHeader()));
            this.colPick = ((System.Windows.Forms.ColumnHeader)(new System.Windows.Forms.ColumnHeader()));
            this.colPrint = ((System.Windows.Forms.ColumnHeader)(new System.Windows.Forms.ColumnHeader()));
            this.colClean = ((System.Windows.Forms.ColumnHeader)(new System.Windows.Forms.ColumnHeader()));
            this.statusStrip = new System.Windows.Forms.StatusStrip();
            this.lblProgress = new System.Windows.Forms.ToolStripStatusLabel();
            this.lblFiles = new System.Windows.Forms.ToolStripStatusLabel();
            this.lblWarnings = new System.Windows.Forms.ToolStripStatusLabel();
            this.playTimer = new System.Windows.Forms.Timer(this.components);
            this.detailTimer = new System.Windows.Forms.Timer(this.components);
            this.toolStrip.SuspendLayout();
            ((System.ComponentModel.ISupportInitialize)(this.trackBar)).BeginInit();
            ((System.ComponentModel.ISupportInitialize)(this.splitContainer)).BeginInit();
            this.splitContainer.Panel1.SuspendLayout();
            this.splitContainer.Panel2.SuspendLayout();
            this.splitContainer.SuspendLayout();
            this.statusStrip.SuspendLayout();
            this.SuspendLayout();
            //
            // toolStrip
            //
            this.toolStrip.GripStyle = System.Windows.Forms.ToolStripGripStyle.Hidden;
            this.toolStrip.Items.AddRange(new System.Windows.Forms.ToolStripItem[] {
            this.btnOpenRecipe,
            this.btnOpenMap,
            this.btnOpenTool,
            this.btnOpenDemo,
            this.sepFiles,
            this.btnFirst,
            this.btnBack,
            this.btnPlay,
            this.btnNext,
            this.btnLast,
            this.sepPlay,
            this.btnSaveImage});
            this.toolStrip.Location = new System.Drawing.Point(0, 0);
            this.toolStrip.Name = "toolStrip";
            this.toolStrip.Padding = new System.Windows.Forms.Padding(4, 2, 4, 2);
            this.toolStrip.Size = new System.Drawing.Size(1184, 27);
            this.toolStrip.TabIndex = 0;
            //
            // btnOpenRecipe
            //
            this.btnOpenRecipe.DisplayStyle = System.Windows.Forms.ToolStripItemDisplayStyle.Text;
            this.btnOpenRecipe.Name = "btnOpenRecipe";
            this.btnOpenRecipe.Size = new System.Drawing.Size(80, 20);
            this.btnOpenRecipe.Text = "Open Recipe";
            this.btnOpenRecipe.ToolTipText = "Open an XferPrint recipe (.xrec)";
            this.btnOpenRecipe.Click += new System.EventHandler(this.BtnOpenRecipe_Click);
            //
            // btnOpenMap
            //
            this.btnOpenMap.DisplayStyle = System.Windows.Forms.ToolStripItemDisplayStyle.Text;
            this.btnOpenMap.Name = "btnOpenMap";
            this.btnOpenMap.Size = new System.Drawing.Size(66, 20);
            this.btnOpenMap.Text = "Open Map";
            this.btnOpenMap.ToolTipText = "Open a transfer map (.xmap) or cycle file (.csv, .txt)";
            this.btnOpenMap.Click += new System.EventHandler(this.BtnOpenMap_Click);
            //
            // btnOpenTool
            //
            this.btnOpenTool.DisplayStyle = System.Windows.Forms.ToolStripItemDisplayStyle.Text;
            this.btnOpenTool.Name = "btnOpenTool";
            this.btnOpenTool.Size = new System.Drawing.Size(76, 20);
            this.btnOpenTool.Text = "Open Config";
            this.btnOpenTool.ToolTipText = "Open the tool\'s XferPrintConfig.xml for the wafers, stage and cleaning tape";
            this.btnOpenTool.Click += new System.EventHandler(this.BtnOpenTool_Click);
            //
            // btnOpenDemo
            //
            this.btnOpenDemo.DisplayStyle = System.Windows.Forms.ToolStripItemDisplayStyle.Text;
            this.btnOpenDemo.Name = "btnOpenDemo";
            this.btnOpenDemo.Size = new System.Drawing.Size(40, 20);
            this.btnOpenDemo.Text = "Demo";
            this.btnOpenDemo.ToolTipText = "Go back to the demo recipe, map and tool";
            this.btnOpenDemo.Click += new System.EventHandler(this.BtnOpenDemo_Click);
            //
            // sepFiles
            //
            this.sepFiles.Name = "sepFiles";
            this.sepFiles.Size = new System.Drawing.Size(6, 23);
            //
            // btnFirst
            //
            this.btnFirst.DisplayStyle = System.Windows.Forms.ToolStripItemDisplayStyle.Text;
            this.btnFirst.Name = "btnFirst";
            this.btnFirst.Size = new System.Drawing.Size(27, 20);
            this.btnFirst.Text = "|◀";
            this.btnFirst.ToolTipText = "Back to the start (Home)";
            this.btnFirst.Click += new System.EventHandler(this.BtnFirst_Click);
            //
            // btnBack
            //
            this.btnBack.DisplayStyle = System.Windows.Forms.ToolStripItemDisplayStyle.Text;
            this.btnBack.Name = "btnBack";
            this.btnBack.Size = new System.Drawing.Size(23, 20);
            this.btnBack.Text = "◀";
            this.btnBack.ToolTipText = "Previous print (Left)";
            this.btnBack.Click += new System.EventHandler(this.BtnBack_Click);
            //
            // btnPlay
            //
            this.btnPlay.DisplayStyle = System.Windows.Forms.ToolStripItemDisplayStyle.Text;
            this.btnPlay.Name = "btnPlay";
            this.btnPlay.Size = new System.Drawing.Size(33, 20);
            this.btnPlay.Text = "Play";
            this.btnPlay.ToolTipText = "Play or pause the prints (Space)";
            this.btnPlay.Click += new System.EventHandler(this.BtnPlay_Click);
            //
            // btnNext
            //
            this.btnNext.DisplayStyle = System.Windows.Forms.ToolStripItemDisplayStyle.Text;
            this.btnNext.Name = "btnNext";
            this.btnNext.Size = new System.Drawing.Size(23, 20);
            this.btnNext.Text = "▶";
            this.btnNext.ToolTipText = "Next print (Right)";
            this.btnNext.Click += new System.EventHandler(this.BtnNext_Click);
            //
            // btnLast
            //
            this.btnLast.DisplayStyle = System.Windows.Forms.ToolStripItemDisplayStyle.Text;
            this.btnLast.Name = "btnLast";
            this.btnLast.Size = new System.Drawing.Size(27, 20);
            this.btnLast.Text = "▶|";
            this.btnLast.ToolTipText = "Jump to the end (End)";
            this.btnLast.Click += new System.EventHandler(this.BtnLast_Click);
            //
            // sepPlay
            //
            this.sepPlay.Name = "sepPlay";
            this.sepPlay.Size = new System.Drawing.Size(6, 23);
            //
            // btnSaveImage
            //
            this.btnSaveImage.DisplayStyle = System.Windows.Forms.ToolStripItemDisplayStyle.Text;
            this.btnSaveImage.Name = "btnSaveImage";
            this.btnSaveImage.Size = new System.Drawing.Size(72, 20);
            this.btnSaveImage.Text = "Save Image";
            this.btnSaveImage.ToolTipText = "Save the plot as a PNG";
            this.btnSaveImage.Click += new System.EventHandler(this.BtnSaveImage_Click);
            //
            // trackBar
            //
            this.trackBar.AutoSize = false;
            this.trackBar.Dock = System.Windows.Forms.DockStyle.Top;
            this.trackBar.Location = new System.Drawing.Point(0, 27);
            this.trackBar.Maximum = 0;
            this.trackBar.Name = "trackBar";
            this.trackBar.Size = new System.Drawing.Size(1184, 28);
            this.trackBar.TabIndex = 1;
            this.trackBar.TabStop = false;
            this.trackBar.TickStyle = System.Windows.Forms.TickStyle.None;
            this.trackBar.Scroll += new System.EventHandler(this.TrackBar_Scroll);
            //
            // splitContainer
            //
            this.splitContainer.Dock = System.Windows.Forms.DockStyle.Fill;
            this.splitContainer.FixedPanel = System.Windows.Forms.FixedPanel.Panel2;
            this.splitContainer.Location = new System.Drawing.Point(0, 55);
            this.splitContainer.Name = "splitContainer";
            //
            // splitContainer.Panel1
            //
            this.splitContainer.Panel1.Controls.Add(this.plotView);
            //
            // splitContainer.Panel2
            //
            this.splitContainer.Panel2.Controls.Add(this.listView);
            this.splitContainer.Size = new System.Drawing.Size(1184, 634);
            this.splitContainer.SplitterDistance = 820;
            this.splitContainer.TabIndex = 2;
            //
            // plotView
            //
            this.plotView.BackColor = System.Drawing.Color.White;
            this.plotView.Dock = System.Windows.Forms.DockStyle.Fill;
            this.plotView.Location = new System.Drawing.Point(0, 0);
            this.plotView.Name = "plotView";
            this.plotView.PanCursor = System.Windows.Forms.Cursors.Hand;
            this.plotView.Size = new System.Drawing.Size(820, 634);
            this.plotView.TabIndex = 0;
            this.plotView.ZoomHorizontalCursor = System.Windows.Forms.Cursors.SizeWE;
            this.plotView.ZoomRectangleCursor = System.Windows.Forms.Cursors.SizeNWSE;
            this.plotView.ZoomVerticalCursor = System.Windows.Forms.Cursors.SizeNS;
            //
            // listView
            //
            this.listView.Columns.AddRange(new System.Windows.Forms.ColumnHeader[] {
            this.colNumber,
            this.colId,
            this.colPick,
            this.colPrint,
            this.colClean});
            this.listView.Dock = System.Windows.Forms.DockStyle.Fill;
            this.listView.FullRowSelect = true;
            this.listView.HideSelection = false;
            this.listView.Location = new System.Drawing.Point(0, 0);
            this.listView.MultiSelect = false;
            this.listView.Name = "listView";
            this.listView.ShowItemToolTips = true;
            this.listView.Size = new System.Drawing.Size(360, 634);
            this.listView.TabIndex = 1;
            this.listView.UseCompatibleStateImageBehavior = false;
            this.listView.View = System.Windows.Forms.View.Details;
            this.listView.VirtualMode = true;
            this.listView.RetrieveVirtualItem += new System.Windows.Forms.RetrieveVirtualItemEventHandler(this.ListView_RetrieveVirtualItem);
            this.listView.SelectedIndexChanged += new System.EventHandler(this.ListView_SelectedIndexChanged);
            //
            // colNumber
            //
            this.colNumber.Text = "Print";
            this.colNumber.TextAlign = System.Windows.Forms.HorizontalAlignment.Right;
            //
            // colId
            //
            this.colId.Text = "ID";
            this.colId.TextAlign = System.Windows.Forms.HorizontalAlignment.Right;
            //
            // colPick
            //
            this.colPick.Text = "Pick RR,RC,R,C:I";
            //
            // colPrint
            //
            this.colPrint.Text = "Print RR,RC,R,C";
            //
            // colClean
            //
            this.colClean.Text = "Clean R,C:I";
            //
            // statusStrip
            //
            this.statusStrip.Items.AddRange(new System.Windows.Forms.ToolStripItem[] {
            this.lblProgress,
            this.lblFiles,
            this.lblWarnings});
            this.statusStrip.Location = new System.Drawing.Point(0, 689);
            this.statusStrip.Name = "statusStrip";
            this.statusStrip.ShowItemToolTips = true;
            this.statusStrip.Size = new System.Drawing.Size(1184, 22);
            this.statusStrip.TabIndex = 3;
            //
            // lblProgress
            //
            this.lblProgress.Name = "lblProgress";
            this.lblProgress.Size = new System.Drawing.Size(48, 17);
            this.lblProgress.Text = "0 prints";
            //
            // lblFiles
            //
            this.lblFiles.Name = "lblFiles";
            this.lblFiles.Size = new System.Drawing.Size(1068, 17);
            this.lblFiles.Spring = true;
            this.lblFiles.Text = "";
            this.lblFiles.TextAlign = System.Drawing.ContentAlignment.MiddleLeft;
            //
            // lblWarnings
            //
            this.lblWarnings.IsLink = true;
            this.lblWarnings.LinkColor = System.Drawing.Color.Firebrick;
            this.lblWarnings.Name = "lblWarnings";
            this.lblWarnings.Size = new System.Drawing.Size(0, 17);
            this.lblWarnings.ToolTipText = "Click to go to the next print with warnings";
            this.lblWarnings.Click += new System.EventHandler(this.LblWarnings_Click);
            //
            // playTimer
            //
            this.playTimer.Tick += new System.EventHandler(this.PlayTimer_Tick);
            //
            // detailTimer
            //
            this.detailTimer.Interval = 150;
            this.detailTimer.Tick += new System.EventHandler(this.DetailTimer_Tick);
            //
            // PrintSimulator
            //
            this.AutoScaleDimensions = new System.Drawing.SizeF(6F, 13F);
            this.AutoScaleMode = System.Windows.Forms.AutoScaleMode.Font;
            this.ClientSize = new System.Drawing.Size(1184, 711);
            this.Controls.Add(this.splitContainer);
            this.Controls.Add(this.trackBar);
            this.Controls.Add(this.toolStrip);
            this.Controls.Add(this.statusStrip);
            this.Icon = ((System.Drawing.Icon)(resources.GetObject("$this.Icon")));
            this.KeyPreview = true;
            this.MinimumSize = new System.Drawing.Size(700, 450);
            this.Name = "PrintSimulator";
            this.Text = "Print Cycle Simulation";
            this.FormClosing += new System.Windows.Forms.FormClosingEventHandler(this.PrintSimulator_FormClosing);
            this.KeyDown += new System.Windows.Forms.KeyEventHandler(this.PrintSimulator_KeyDown);
            this.toolStrip.ResumeLayout(false);
            this.toolStrip.PerformLayout();
            ((System.ComponentModel.ISupportInitialize)(this.trackBar)).EndInit();
            this.splitContainer.Panel1.ResumeLayout(false);
            this.splitContainer.Panel2.ResumeLayout(false);
            ((System.ComponentModel.ISupportInitialize)(this.splitContainer)).EndInit();
            this.splitContainer.ResumeLayout(false);
            this.statusStrip.ResumeLayout(false);
            this.statusStrip.PerformLayout();
            this.ResumeLayout(false);
            this.PerformLayout();

        }

        #endregion

        private System.Windows.Forms.ToolStrip toolStrip;
        private System.Windows.Forms.ToolStripButton btnOpenRecipe;
        private System.Windows.Forms.ToolStripButton btnOpenMap;
        private System.Windows.Forms.ToolStripButton btnOpenTool;
        private System.Windows.Forms.ToolStripButton btnOpenDemo;
        private System.Windows.Forms.ToolStripSeparator sepFiles;
        private System.Windows.Forms.ToolStripButton btnFirst;
        private System.Windows.Forms.ToolStripButton btnBack;
        private System.Windows.Forms.ToolStripButton btnPlay;
        private System.Windows.Forms.ToolStripButton btnNext;
        private System.Windows.Forms.ToolStripButton btnLast;
        private System.Windows.Forms.ToolStripSeparator sepPlay;
        private System.Windows.Forms.ToolStripButton btnSaveImage;
        private System.Windows.Forms.TrackBar trackBar;
        private System.Windows.Forms.SplitContainer splitContainer;
        private OxyPlot.WindowsForms.PlotView plotView;
        private System.Windows.Forms.ListView listView;
        private System.Windows.Forms.ColumnHeader colNumber;
        private System.Windows.Forms.ColumnHeader colId;
        private System.Windows.Forms.ColumnHeader colPick;
        private System.Windows.Forms.ColumnHeader colPrint;
        private System.Windows.Forms.ColumnHeader colClean;
        private System.Windows.Forms.StatusStrip statusStrip;
        private System.Windows.Forms.ToolStripStatusLabel lblProgress;
        private System.Windows.Forms.ToolStripStatusLabel lblFiles;
        private System.Windows.Forms.ToolStripStatusLabel lblWarnings;
        private System.Windows.Forms.Timer playTimer;
        private System.Windows.Forms.Timer detailTimer;
    }
}
