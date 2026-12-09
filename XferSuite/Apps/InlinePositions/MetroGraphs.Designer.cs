
namespace XferSuite.Apps.InlinePositions
{
    partial class MetroGraphs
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
            System.ComponentModel.ComponentResourceManager resources = new System.ComponentModel.ComponentResourceManager(typeof(MetroGraphs));
            this.tabControl = new System.Windows.Forms.TabControl();
            this.tabPage1 = new System.Windows.Forms.TabPage();
            this.tableLayoutPanel1 = new System.Windows.Forms.TableLayoutPanel();
            this.scatterPlot = new OxyPlot.WindowsForms.PlotView();
            this.errorScatterPlot = new OxyPlot.WindowsForms.PlotView();
            this.webBrowser1 = new System.Windows.Forms.WebBrowser();
            this.tabPage2 = new System.Windows.Forms.TabPage();
            this.tableLayoutPanel2 = new System.Windows.Forms.TableLayoutPanel();
            this.histogramPlotX = new OxyPlot.WindowsForms.PlotView();
            this.histogramPlotY = new OxyPlot.WindowsForms.PlotView();
            this.tabPage3 = new System.Windows.Forms.TabPage();
            this.tableLayoutPanel3 = new System.Windows.Forms.TableLayoutPanel();
            this.errorBoxplotX = new OxyPlot.WindowsForms.PlotView();
            this.errorBoxplotY = new OxyPlot.WindowsForms.PlotView();
            this.tabPage4 = new System.Windows.Forms.TabPage();
            this.tableLayoutPanel4 = new System.Windows.Forms.TableLayoutPanel();
            this.sigmaPlotX = new OxyPlot.WindowsForms.PlotView();
            this.sigmaPlotY = new OxyPlot.WindowsForms.PlotView();
            this.tabPage5 = new System.Windows.Forms.TabPage();
            this.yieldPlot = new OxyPlot.WindowsForms.PlotView();
            this.tabPageQuality = new System.Windows.Forms.TabPage();
            this.tableLayoutPanelQuality = new System.Windows.Forms.TableLayoutPanel();
            this.comboPlotType = new System.Windows.Forms.ComboBox();
            this.printPlot = new OxyPlot.WindowsForms.PlotView();
            this.chkEntropy = new System.Windows.Forms.CheckBox();
            this.chkRemoveFit = new System.Windows.Forms.CheckBox();
            this.PrintList = new System.Windows.Forms.ListBox();
            this.btnSavePlot = new System.Windows.Forms.Button();
            this.btnCopyStats = new System.Windows.Forms.Button();
            this.tabPage6 = new System.Windows.Forms.TabPage();
            this.tableLayoutPanelTools = new System.Windows.Forms.TableLayoutPanel();
            this.btnSaveSummary = new System.Windows.Forms.Button();
            this.dataGridView = new System.Windows.Forms.DataGridView();
            this.Field = new System.Windows.Forms.DataGridViewComboBoxColumn();
            this.Operator = new System.Windows.Forms.DataGridViewComboBoxColumn();
            this.Value = new System.Windows.Forms.DataGridViewTextBoxColumn();
            this.btnApplyDataFilters = new System.Windows.Forms.Button();
            this.tabControl.SuspendLayout();
            this.tabPage1.SuspendLayout();
            this.tableLayoutPanel1.SuspendLayout();
            this.tabPage2.SuspendLayout();
            this.tableLayoutPanel2.SuspendLayout();
            this.tabPage3.SuspendLayout();
            this.tableLayoutPanel3.SuspendLayout();
            this.tabPage4.SuspendLayout();
            this.tableLayoutPanel4.SuspendLayout();
            this.tabPage5.SuspendLayout();
            this.tabPageQuality.SuspendLayout();
            this.tableLayoutPanelQuality.SuspendLayout();
            this.tabPage6.SuspendLayout();
            this.tableLayoutPanelTools.SuspendLayout();
            ((System.ComponentModel.ISupportInitialize)(this.dataGridView)).BeginInit();
            this.SuspendLayout();
            // 
            // tabControl
            // 
            this.tabControl.Controls.Add(this.tabPage1);
            this.tabControl.Controls.Add(this.tabPage2);
            this.tabControl.Controls.Add(this.tabPage3);
            this.tabControl.Controls.Add(this.tabPage4);
            this.tabControl.Controls.Add(this.tabPage5);
            this.tabControl.Controls.Add(this.tabPageQuality);
            this.tabControl.Controls.Add(this.tabPage6);
            this.tabControl.Dock = System.Windows.Forms.DockStyle.Fill;
            this.tabControl.Location = new System.Drawing.Point(0, 0);
            this.tabControl.Name = "tabControl";
            this.tabControl.SelectedIndex = 0;
            this.tabControl.Size = new System.Drawing.Size(894, 381);
            this.tabControl.TabIndex = 0;
            // 
            // tabPage1
            // 
            this.tabPage1.Controls.Add(this.tableLayoutPanel1);
            this.tabPage1.Controls.Add(this.webBrowser1);
            this.tabPage1.Location = new System.Drawing.Point(4, 22);
            this.tabPage1.Name = "tabPage1";
            this.tabPage1.Padding = new System.Windows.Forms.Padding(3);
            this.tabPage1.Size = new System.Drawing.Size(886, 355);
            this.tabPage1.TabIndex = 0;
            this.tabPage1.Text = "Scatter";
            this.tabPage1.UseVisualStyleBackColor = true;
            // 
            // tableLayoutPanel1
            // 
            this.tableLayoutPanel1.ColumnCount = 2;
            this.tableLayoutPanel1.ColumnStyles.Add(new System.Windows.Forms.ColumnStyle(System.Windows.Forms.SizeType.Percent, 50F));
            this.tableLayoutPanel1.ColumnStyles.Add(new System.Windows.Forms.ColumnStyle(System.Windows.Forms.SizeType.Percent, 50F));
            this.tableLayoutPanel1.Controls.Add(this.scatterPlot, 0, 0);
            this.tableLayoutPanel1.Controls.Add(this.errorScatterPlot, 1, 0);
            this.tableLayoutPanel1.Dock = System.Windows.Forms.DockStyle.Fill;
            this.tableLayoutPanel1.Location = new System.Drawing.Point(3, 3);
            this.tableLayoutPanel1.Name = "tableLayoutPanel1";
            this.tableLayoutPanel1.RowCount = 1;
            this.tableLayoutPanel1.RowStyles.Add(new System.Windows.Forms.RowStyle(System.Windows.Forms.SizeType.Percent, 100F));
            this.tableLayoutPanel1.RowStyles.Add(new System.Windows.Forms.RowStyle(System.Windows.Forms.SizeType.Absolute, 349F));
            this.tableLayoutPanel1.Size = new System.Drawing.Size(880, 349);
            this.tableLayoutPanel1.TabIndex = 2;
            // 
            // scatterPlot
            // 
            this.scatterPlot.Dock = System.Windows.Forms.DockStyle.Fill;
            this.scatterPlot.Location = new System.Drawing.Point(3, 3);
            this.scatterPlot.Name = "scatterPlot";
            this.scatterPlot.PanCursor = System.Windows.Forms.Cursors.Hand;
            this.scatterPlot.Size = new System.Drawing.Size(434, 343);
            this.scatterPlot.TabIndex = 1;
            this.scatterPlot.Text = "Position Scatter Plot";
            this.scatterPlot.ZoomHorizontalCursor = System.Windows.Forms.Cursors.SizeWE;
            this.scatterPlot.ZoomRectangleCursor = System.Windows.Forms.Cursors.SizeNWSE;
            this.scatterPlot.ZoomVerticalCursor = System.Windows.Forms.Cursors.SizeNS;
            // 
            // errorScatterPlot
            // 
            this.errorScatterPlot.Dock = System.Windows.Forms.DockStyle.Fill;
            this.errorScatterPlot.Location = new System.Drawing.Point(443, 3);
            this.errorScatterPlot.Name = "errorScatterPlot";
            this.errorScatterPlot.PanCursor = System.Windows.Forms.Cursors.Hand;
            this.errorScatterPlot.Size = new System.Drawing.Size(434, 343);
            this.errorScatterPlot.TabIndex = 2;
            this.errorScatterPlot.Text = "Error Scatter Plot";
            this.errorScatterPlot.ZoomHorizontalCursor = System.Windows.Forms.Cursors.SizeWE;
            this.errorScatterPlot.ZoomRectangleCursor = System.Windows.Forms.Cursors.SizeNWSE;
            this.errorScatterPlot.ZoomVerticalCursor = System.Windows.Forms.Cursors.SizeNS;
            // 
            // webBrowser1
            // 
            this.webBrowser1.Location = new System.Drawing.Point(0, 0);
            this.webBrowser1.Name = "webBrowser1";
            this.webBrowser1.Size = new System.Drawing.Size(250, 250);
            this.webBrowser1.TabIndex = 3;
            // 
            // tabPage2
            // 
            this.tabPage2.Controls.Add(this.tableLayoutPanel2);
            this.tabPage2.Location = new System.Drawing.Point(4, 22);
            this.tabPage2.Name = "tabPage2";
            this.tabPage2.Padding = new System.Windows.Forms.Padding(3);
            this.tabPage2.Size = new System.Drawing.Size(851, 355);
            this.tabPage2.TabIndex = 1;
            this.tabPage2.Text = "Histogram";
            this.tabPage2.UseVisualStyleBackColor = true;
            // 
            // tableLayoutPanel2
            // 
            this.tableLayoutPanel2.ColumnCount = 2;
            this.tableLayoutPanel2.ColumnStyles.Add(new System.Windows.Forms.ColumnStyle(System.Windows.Forms.SizeType.Percent, 50F));
            this.tableLayoutPanel2.ColumnStyles.Add(new System.Windows.Forms.ColumnStyle(System.Windows.Forms.SizeType.Percent, 50F));
            this.tableLayoutPanel2.Controls.Add(this.histogramPlotX, 0, 0);
            this.tableLayoutPanel2.Controls.Add(this.histogramPlotY, 1, 0);
            this.tableLayoutPanel2.Dock = System.Windows.Forms.DockStyle.Fill;
            this.tableLayoutPanel2.Location = new System.Drawing.Point(3, 3);
            this.tableLayoutPanel2.Name = "tableLayoutPanel2";
            this.tableLayoutPanel2.RowCount = 1;
            this.tableLayoutPanel2.RowStyles.Add(new System.Windows.Forms.RowStyle(System.Windows.Forms.SizeType.Percent, 100F));
            this.tableLayoutPanel2.RowStyles.Add(new System.Windows.Forms.RowStyle(System.Windows.Forms.SizeType.Absolute, 349F));
            this.tableLayoutPanel2.Size = new System.Drawing.Size(845, 349);
            this.tableLayoutPanel2.TabIndex = 1;
            // 
            // histogramPlotX
            // 
            this.histogramPlotX.Dock = System.Windows.Forms.DockStyle.Fill;
            this.histogramPlotX.Location = new System.Drawing.Point(3, 3);
            this.histogramPlotX.Name = "histogramPlotX";
            this.histogramPlotX.PanCursor = System.Windows.Forms.Cursors.Hand;
            this.histogramPlotX.Size = new System.Drawing.Size(416, 343);
            this.histogramPlotX.TabIndex = 0;
            this.histogramPlotX.Text = "X Error Histogram";
            this.histogramPlotX.ZoomHorizontalCursor = System.Windows.Forms.Cursors.SizeWE;
            this.histogramPlotX.ZoomRectangleCursor = System.Windows.Forms.Cursors.SizeNWSE;
            this.histogramPlotX.ZoomVerticalCursor = System.Windows.Forms.Cursors.SizeNS;
            // 
            // histogramPlotY
            // 
            this.histogramPlotY.Dock = System.Windows.Forms.DockStyle.Fill;
            this.histogramPlotY.Location = new System.Drawing.Point(425, 3);
            this.histogramPlotY.Name = "histogramPlotY";
            this.histogramPlotY.PanCursor = System.Windows.Forms.Cursors.Hand;
            this.histogramPlotY.Size = new System.Drawing.Size(417, 343);
            this.histogramPlotY.TabIndex = 1;
            this.histogramPlotY.Text = "Y Error Histogram";
            this.histogramPlotY.ZoomHorizontalCursor = System.Windows.Forms.Cursors.SizeWE;
            this.histogramPlotY.ZoomRectangleCursor = System.Windows.Forms.Cursors.SizeNWSE;
            this.histogramPlotY.ZoomVerticalCursor = System.Windows.Forms.Cursors.SizeNS;
            // 
            // tabPage3
            // 
            this.tabPage3.Controls.Add(this.tableLayoutPanel3);
            this.tabPage3.Location = new System.Drawing.Point(4, 22);
            this.tabPage3.Name = "tabPage3";
            this.tabPage3.Size = new System.Drawing.Size(851, 355);
            this.tabPage3.TabIndex = 2;
            this.tabPage3.Text = "Boxplot";
            this.tabPage3.UseVisualStyleBackColor = true;
            // 
            // tableLayoutPanel3
            // 
            this.tableLayoutPanel3.ColumnCount = 2;
            this.tableLayoutPanel3.ColumnStyles.Add(new System.Windows.Forms.ColumnStyle(System.Windows.Forms.SizeType.Percent, 50F));
            this.tableLayoutPanel3.ColumnStyles.Add(new System.Windows.Forms.ColumnStyle(System.Windows.Forms.SizeType.Percent, 50F));
            this.tableLayoutPanel3.Controls.Add(this.errorBoxplotX, 0, 0);
            this.tableLayoutPanel3.Controls.Add(this.errorBoxplotY, 1, 0);
            this.tableLayoutPanel3.Dock = System.Windows.Forms.DockStyle.Fill;
            this.tableLayoutPanel3.Location = new System.Drawing.Point(0, 0);
            this.tableLayoutPanel3.Name = "tableLayoutPanel3";
            this.tableLayoutPanel3.RowCount = 1;
            this.tableLayoutPanel3.RowStyles.Add(new System.Windows.Forms.RowStyle(System.Windows.Forms.SizeType.Percent, 100F));
            this.tableLayoutPanel3.RowStyles.Add(new System.Windows.Forms.RowStyle(System.Windows.Forms.SizeType.Absolute, 355F));
            this.tableLayoutPanel3.Size = new System.Drawing.Size(851, 355);
            this.tableLayoutPanel3.TabIndex = 1;
            // 
            // errorBoxplotX
            // 
            this.errorBoxplotX.Dock = System.Windows.Forms.DockStyle.Fill;
            this.errorBoxplotX.Location = new System.Drawing.Point(3, 3);
            this.errorBoxplotX.Name = "errorBoxplotX";
            this.errorBoxplotX.PanCursor = System.Windows.Forms.Cursors.Hand;
            this.errorBoxplotX.Size = new System.Drawing.Size(419, 349);
            this.errorBoxplotX.TabIndex = 0;
            this.errorBoxplotX.Text = "X Error Boxplot";
            this.errorBoxplotX.ZoomHorizontalCursor = System.Windows.Forms.Cursors.SizeWE;
            this.errorBoxplotX.ZoomRectangleCursor = System.Windows.Forms.Cursors.SizeNWSE;
            this.errorBoxplotX.ZoomVerticalCursor = System.Windows.Forms.Cursors.SizeNS;
            // 
            // errorBoxplotY
            // 
            this.errorBoxplotY.Dock = System.Windows.Forms.DockStyle.Fill;
            this.errorBoxplotY.Location = new System.Drawing.Point(428, 3);
            this.errorBoxplotY.Name = "errorBoxplotY";
            this.errorBoxplotY.PanCursor = System.Windows.Forms.Cursors.Hand;
            this.errorBoxplotY.Size = new System.Drawing.Size(420, 349);
            this.errorBoxplotY.TabIndex = 1;
            this.errorBoxplotY.Text = "Y Error Boxplot";
            this.errorBoxplotY.ZoomHorizontalCursor = System.Windows.Forms.Cursors.SizeWE;
            this.errorBoxplotY.ZoomRectangleCursor = System.Windows.Forms.Cursors.SizeNWSE;
            this.errorBoxplotY.ZoomVerticalCursor = System.Windows.Forms.Cursors.SizeNS;
            // 
            // tabPage4
            // 
            this.tabPage4.Controls.Add(this.tableLayoutPanel4);
            this.tabPage4.Location = new System.Drawing.Point(4, 22);
            this.tabPage4.Name = "tabPage4";
            this.tabPage4.Size = new System.Drawing.Size(851, 355);
            this.tabPage4.TabIndex = 3;
            this.tabPage4.Text = "3 Sigma";
            this.tabPage4.UseVisualStyleBackColor = true;
            // 
            // tableLayoutPanel4
            // 
            this.tableLayoutPanel4.ColumnCount = 2;
            this.tableLayoutPanel4.ColumnStyles.Add(new System.Windows.Forms.ColumnStyle(System.Windows.Forms.SizeType.Percent, 50F));
            this.tableLayoutPanel4.ColumnStyles.Add(new System.Windows.Forms.ColumnStyle(System.Windows.Forms.SizeType.Percent, 50F));
            this.tableLayoutPanel4.Controls.Add(this.sigmaPlotX, 0, 0);
            this.tableLayoutPanel4.Controls.Add(this.sigmaPlotY, 1, 0);
            this.tableLayoutPanel4.Dock = System.Windows.Forms.DockStyle.Fill;
            this.tableLayoutPanel4.Location = new System.Drawing.Point(0, 0);
            this.tableLayoutPanel4.Name = "tableLayoutPanel4";
            this.tableLayoutPanel4.RowCount = 1;
            this.tableLayoutPanel4.RowStyles.Add(new System.Windows.Forms.RowStyle(System.Windows.Forms.SizeType.Percent, 100F));
            this.tableLayoutPanel4.RowStyles.Add(new System.Windows.Forms.RowStyle(System.Windows.Forms.SizeType.Absolute, 355F));
            this.tableLayoutPanel4.Size = new System.Drawing.Size(851, 355);
            this.tableLayoutPanel4.TabIndex = 2;
            // 
            // sigmaPlotX
            // 
            this.sigmaPlotX.Dock = System.Windows.Forms.DockStyle.Fill;
            this.sigmaPlotX.Location = new System.Drawing.Point(3, 3);
            this.sigmaPlotX.Name = "sigmaPlotX";
            this.sigmaPlotX.PanCursor = System.Windows.Forms.Cursors.Hand;
            this.sigmaPlotX.Size = new System.Drawing.Size(419, 349);
            this.sigmaPlotX.TabIndex = 0;
            this.sigmaPlotX.Text = "X 3Sigma Plot";
            this.sigmaPlotX.ZoomHorizontalCursor = System.Windows.Forms.Cursors.SizeWE;
            this.sigmaPlotX.ZoomRectangleCursor = System.Windows.Forms.Cursors.SizeNWSE;
            this.sigmaPlotX.ZoomVerticalCursor = System.Windows.Forms.Cursors.SizeNS;
            // 
            // sigmaPlotY
            // 
            this.sigmaPlotY.Dock = System.Windows.Forms.DockStyle.Fill;
            this.sigmaPlotY.Location = new System.Drawing.Point(428, 3);
            this.sigmaPlotY.Name = "sigmaPlotY";
            this.sigmaPlotY.PanCursor = System.Windows.Forms.Cursors.Hand;
            this.sigmaPlotY.Size = new System.Drawing.Size(420, 349);
            this.sigmaPlotY.TabIndex = 1;
            this.sigmaPlotY.Text = "Y 3Sigma Plot";
            this.sigmaPlotY.ZoomHorizontalCursor = System.Windows.Forms.Cursors.SizeWE;
            this.sigmaPlotY.ZoomRectangleCursor = System.Windows.Forms.Cursors.SizeNWSE;
            this.sigmaPlotY.ZoomVerticalCursor = System.Windows.Forms.Cursors.SizeNS;
            // 
            // tabPage5
            // 
            this.tabPage5.Controls.Add(this.yieldPlot);
            this.tabPage5.Location = new System.Drawing.Point(4, 22);
            this.tabPage5.Name = "tabPage5";
            this.tabPage5.Size = new System.Drawing.Size(851, 355);
            this.tabPage5.TabIndex = 4;
            this.tabPage5.Text = "Yield";
            this.tabPage5.UseVisualStyleBackColor = true;
            // 
            // yieldPlot
            // 
            this.yieldPlot.Dock = System.Windows.Forms.DockStyle.Fill;
            this.yieldPlot.Location = new System.Drawing.Point(0, 0);
            this.yieldPlot.Name = "yieldPlot";
            this.yieldPlot.PanCursor = System.Windows.Forms.Cursors.Hand;
            this.yieldPlot.Size = new System.Drawing.Size(851, 355);
            this.yieldPlot.TabIndex = 0;
            this.yieldPlot.Text = "Yield Plot";
            this.yieldPlot.ZoomHorizontalCursor = System.Windows.Forms.Cursors.SizeWE;
            this.yieldPlot.ZoomRectangleCursor = System.Windows.Forms.Cursors.SizeNWSE;
            this.yieldPlot.ZoomVerticalCursor = System.Windows.Forms.Cursors.SizeNS;
            //
            // tabPageQuality
            //
            this.tabPageQuality.Controls.Add(this.tableLayoutPanelQuality);
            this.tabPageQuality.Location = new System.Drawing.Point(4, 22);
            this.tabPageQuality.Name = "tabPageQuality";
            this.tabPageQuality.Size = new System.Drawing.Size(851, 355);
            this.tabPageQuality.TabIndex = 5;
            this.tabPageQuality.Text = "Quality";
            this.tabPageQuality.UseVisualStyleBackColor = true;
            //
            // tableLayoutPanelQuality
            //
            this.tableLayoutPanelQuality.ColumnCount = 2;
            this.tableLayoutPanelQuality.ColumnStyles.Add(new System.Windows.Forms.ColumnStyle(System.Windows.Forms.SizeType.Absolute, 240F));
            this.tableLayoutPanelQuality.ColumnStyles.Add(new System.Windows.Forms.ColumnStyle(System.Windows.Forms.SizeType.Percent, 100F));
            this.tableLayoutPanelQuality.Controls.Add(this.comboPlotType, 0, 0);
            this.tableLayoutPanelQuality.Controls.Add(this.chkEntropy, 0, 1);
            this.tableLayoutPanelQuality.Controls.Add(this.chkRemoveFit, 0, 2);
            this.tableLayoutPanelQuality.Controls.Add(this.PrintList, 0, 3);
            this.tableLayoutPanelQuality.Controls.Add(this.btnSavePlot, 0, 4);
            this.tableLayoutPanelQuality.Controls.Add(this.btnCopyStats, 0, 5);
            this.tableLayoutPanelQuality.Controls.Add(this.printPlot, 1, 0);
            this.tableLayoutPanelQuality.Dock = System.Windows.Forms.DockStyle.Fill;
            this.tableLayoutPanelQuality.Location = new System.Drawing.Point(0, 0);
            this.tableLayoutPanelQuality.Name = "tableLayoutPanelQuality";
            this.tableLayoutPanelQuality.RowCount = 6;
            this.tableLayoutPanelQuality.RowStyles.Add(new System.Windows.Forms.RowStyle());
            this.tableLayoutPanelQuality.RowStyles.Add(new System.Windows.Forms.RowStyle());
            this.tableLayoutPanelQuality.RowStyles.Add(new System.Windows.Forms.RowStyle());
            this.tableLayoutPanelQuality.RowStyles.Add(new System.Windows.Forms.RowStyle(System.Windows.Forms.SizeType.Percent, 100F));
            this.tableLayoutPanelQuality.RowStyles.Add(new System.Windows.Forms.RowStyle());
            this.tableLayoutPanelQuality.RowStyles.Add(new System.Windows.Forms.RowStyle());
            this.tableLayoutPanelQuality.Size = new System.Drawing.Size(851, 355);
            this.tableLayoutPanelQuality.TabIndex = 0;
            //
            // comboPlotType
            //
            this.comboPlotType.Dock = System.Windows.Forms.DockStyle.Fill;
            this.comboPlotType.DropDownStyle = System.Windows.Forms.ComboBoxStyle.DropDownList;
            this.comboPlotType.FormattingEnabled = true;
            this.comboPlotType.Location = new System.Drawing.Point(3, 3);
            this.comboPlotType.Name = "comboPlotType";
            this.comboPlotType.Size = new System.Drawing.Size(234, 21);
            this.comboPlotType.TabIndex = 0;
            this.comboPlotType.SelectedIndexChanged += new System.EventHandler(this.ComboPlotType_SelectedIndexChanged);
            //
            // chkEntropy
            //
            this.chkEntropy.Anchor = System.Windows.Forms.AnchorStyles.Left;
            this.chkEntropy.AutoSize = true;
            this.chkEntropy.Location = new System.Drawing.Point(3, 30);
            this.chkEntropy.Name = "chkEntropy";
            this.chkEntropy.Size = new System.Drawing.Size(130, 17);
            this.chkEntropy.TabIndex = 0;
            this.chkEntropy.Text = "Color prints by entropy";
            this.chkEntropy.UseVisualStyleBackColor = true;
            this.chkEntropy.CheckedChanged += new System.EventHandler(this.ChkEntropy_CheckedChanged);
            //
            // chkRemoveFit
            //
            this.chkRemoveFit.Anchor = System.Windows.Forms.AnchorStyles.Left;
            this.chkRemoveFit.AutoSize = true;
            this.chkRemoveFit.Location = new System.Drawing.Point(3, 53);
            this.chkRemoveFit.Name = "chkRemoveFit";
            this.chkRemoveFit.Size = new System.Drawing.Size(196, 17);
            this.chkRemoveFit.TabIndex = 1;
            this.chkRemoveFit.Text = "Remove each print's fitted transform";
            this.chkRemoveFit.UseVisualStyleBackColor = true;
            this.chkRemoveFit.CheckedChanged += new System.EventHandler(this.ChkRemoveFit_CheckedChanged);
            //
            // PrintList
            //
            this.PrintList.Dock = System.Windows.Forms.DockStyle.Fill;
            this.PrintList.DrawMode = System.Windows.Forms.DrawMode.OwnerDrawFixed;
            this.PrintList.FormattingEnabled = true;
            this.PrintList.IntegralHeight = false;
            this.PrintList.ItemHeight = 36;
            this.PrintList.Location = new System.Drawing.Point(3, 33);
            this.PrintList.Name = "PrintList";
            this.PrintList.SelectionMode = System.Windows.Forms.SelectionMode.MultiExtended;
            this.PrintList.Size = new System.Drawing.Size(234, 257);
            this.PrintList.TabIndex = 2;
            this.PrintList.SelectedIndexChanged += new System.EventHandler(this.PrintList_SelectedIndexChanged);
            this.PrintList.DoubleClick += new System.EventHandler(this.PrintList_DoubleClick);
            this.PrintList.MouseDown += new System.Windows.Forms.MouseEventHandler(this.PrintList_MouseDown);
            this.PrintList.MouseUp += new System.Windows.Forms.MouseEventHandler(this.PrintList_MouseUp);
            this.PrintList.DrawItem += new System.Windows.Forms.DrawItemEventHandler(this.PrintList_DrawItem);
            //
            // btnSavePlot
            //
            this.btnSavePlot.AutoSize = true;
            this.btnSavePlot.Dock = System.Windows.Forms.DockStyle.Fill;
            this.btnSavePlot.FlatStyle = System.Windows.Forms.FlatStyle.Flat;
            this.btnSavePlot.Location = new System.Drawing.Point(3, 296);
            this.btnSavePlot.Name = "btnSavePlot";
            this.btnSavePlot.Size = new System.Drawing.Size(234, 25);
            this.btnSavePlot.TabIndex = 4;
            this.btnSavePlot.Text = "Save Plot";
            this.btnSavePlot.UseVisualStyleBackColor = true;
            this.btnSavePlot.Click += new System.EventHandler(this.BtnSavePlot_Click);
            //
            // btnCopyStats
            //
            this.btnCopyStats.AutoSize = true;
            this.btnCopyStats.Dock = System.Windows.Forms.DockStyle.Fill;
            this.btnCopyStats.FlatStyle = System.Windows.Forms.FlatStyle.Flat;
            this.btnCopyStats.Location = new System.Drawing.Point(3, 327);
            this.btnCopyStats.Name = "btnCopyStats";
            this.btnCopyStats.Size = new System.Drawing.Size(234, 25);
            this.btnCopyStats.TabIndex = 5;
            this.btnCopyStats.Text = "Copy Stats";
            this.btnCopyStats.UseVisualStyleBackColor = true;
            this.btnCopyStats.Click += new System.EventHandler(this.BtnCopyStats_Click);
            //
            // printPlot
            //
            this.printPlot.Dock = System.Windows.Forms.DockStyle.Fill;
            this.printPlot.Location = new System.Drawing.Point(243, 33);
            this.printPlot.Name = "printPlot";
            this.printPlot.PanCursor = System.Windows.Forms.Cursors.Hand;
            this.tableLayoutPanelQuality.SetRowSpan(this.printPlot, 6);
            this.printPlot.Size = new System.Drawing.Size(605, 319);
            this.printPlot.TabIndex = 3;
            this.printPlot.Text = "Print Plot";
            this.printPlot.ZoomHorizontalCursor = System.Windows.Forms.Cursors.SizeWE;
            this.printPlot.ZoomRectangleCursor = System.Windows.Forms.Cursors.SizeNWSE;
            this.printPlot.ZoomVerticalCursor = System.Windows.Forms.Cursors.SizeNS;
            //
            // tabPage6
            //
            this.tabPage6.Controls.Add(this.tableLayoutPanelTools);
            this.tabPage6.Location = new System.Drawing.Point(4, 22);
            this.tabPage6.Name = "tabPage6";
            this.tabPage6.Size = new System.Drawing.Size(851, 355);
            this.tabPage6.TabIndex = 6;
            this.tabPage6.Text = "Tools";
            this.tabPage6.UseVisualStyleBackColor = true;
            // 
            // tableLayoutPanelTools
            // 
            this.tableLayoutPanelTools.AutoSize = true;
            this.tableLayoutPanelTools.ColumnCount = 3;
            this.tableLayoutPanelTools.ColumnStyles.Add(new System.Windows.Forms.ColumnStyle());
            this.tableLayoutPanelTools.ColumnStyles.Add(new System.Windows.Forms.ColumnStyle(System.Windows.Forms.SizeType.Percent, 100F));
            this.tableLayoutPanelTools.ColumnStyles.Add(new System.Windows.Forms.ColumnStyle());
            this.tableLayoutPanelTools.Controls.Add(this.btnSaveSummary, 0, 0);
            this.tableLayoutPanelTools.Controls.Add(this.dataGridView, 2, 1);
            this.tableLayoutPanelTools.Controls.Add(this.btnApplyDataFilters, 2, 0);
            this.tableLayoutPanelTools.Dock = System.Windows.Forms.DockStyle.Fill;
            this.tableLayoutPanelTools.Location = new System.Drawing.Point(0, 0);
            this.tableLayoutPanelTools.Name = "tableLayoutPanelTools";
            this.tableLayoutPanelTools.Padding = new System.Windows.Forms.Padding(10);
            this.tableLayoutPanelTools.RowCount = 4;
            this.tableLayoutPanelTools.RowStyles.Add(new System.Windows.Forms.RowStyle());
            this.tableLayoutPanelTools.RowStyles.Add(new System.Windows.Forms.RowStyle());
            this.tableLayoutPanelTools.RowStyles.Add(new System.Windows.Forms.RowStyle());
            this.tableLayoutPanelTools.RowStyles.Add(new System.Windows.Forms.RowStyle(System.Windows.Forms.SizeType.Percent, 100F));
            this.tableLayoutPanelTools.Size = new System.Drawing.Size(851, 355);
            this.tableLayoutPanelTools.TabIndex = 3;
            // 
            // btnSaveSummary
            // 
            this.btnSaveSummary.AutoSize = true;
            this.btnSaveSummary.Dock = System.Windows.Forms.DockStyle.Fill;
            this.btnSaveSummary.FlatStyle = System.Windows.Forms.FlatStyle.Flat;
            this.btnSaveSummary.Location = new System.Drawing.Point(13, 13);
            this.btnSaveSummary.Name = "btnSaveSummary";
            this.btnSaveSummary.Size = new System.Drawing.Size(149, 47);
            this.btnSaveSummary.TabIndex = 0;
            this.btnSaveSummary.Text = "Save Summary";
            this.btnSaveSummary.UseVisualStyleBackColor = true;
            this.btnSaveSummary.Click += new System.EventHandler(this.BtnSaveSummary_Click);
            // 
            // dataGridView
            // 
            this.dataGridView.ColumnHeadersHeightSizeMode = System.Windows.Forms.DataGridViewColumnHeadersHeightSizeMode.AutoSize;
            this.dataGridView.Columns.AddRange(new System.Windows.Forms.DataGridViewColumn[] {
            this.Field,
            this.Operator,
            this.Value});
            this.dataGridView.Dock = System.Windows.Forms.DockStyle.Fill;
            this.dataGridView.Location = new System.Drawing.Point(496, 66);
            this.dataGridView.Name = "dataGridView";
            this.tableLayoutPanelTools.SetRowSpan(this.dataGridView, 3);
            this.dataGridView.ScrollBars = System.Windows.Forms.ScrollBars.Vertical;
            this.dataGridView.Size = new System.Drawing.Size(342, 276);
            this.dataGridView.TabIndex = 3;
            // 
            // Field
            // 
            this.Field.HeaderText = "Field";
            this.Field.Items.AddRange(new object[] {
            "Num",
            "X",
            "Y",
            "RR",
            "RC",
            "R",
            "C",
            "SR",
            "SC",
            "XE",
            "YE",
            "AE"});
            this.Field.Name = "Field";
            this.Field.Resizable = System.Windows.Forms.DataGridViewTriState.True;
            this.Field.SortMode = System.Windows.Forms.DataGridViewColumnSortMode.Automatic;
            // 
            // Operator
            // 
            this.Operator.HeaderText = "Operator";
            this.Operator.Items.AddRange(new object[] {
            "<",
            ">",
            "<=",
            ">=",
            "==",
            "!="});
            this.Operator.Name = "Operator";
            // 
            // Value
            // 
            this.Value.HeaderText = "Value";
            this.Value.Name = "Value";
            // 
            // btnApplyDataFilters
            // 
            this.btnApplyDataFilters.AutoSize = true;
            this.btnApplyDataFilters.Dock = System.Windows.Forms.DockStyle.Fill;
            this.btnApplyDataFilters.FlatStyle = System.Windows.Forms.FlatStyle.Flat;
            this.btnApplyDataFilters.Location = new System.Drawing.Point(496, 13);
            this.btnApplyDataFilters.Name = "btnApplyDataFilters";
            this.btnApplyDataFilters.Size = new System.Drawing.Size(342, 47);
            this.btnApplyDataFilters.TabIndex = 4;
            this.btnApplyDataFilters.Text = "Apply Data Filters";
            this.btnApplyDataFilters.UseVisualStyleBackColor = true;
            this.btnApplyDataFilters.Click += new System.EventHandler(this.BtnApplyDataFilters_Click);
            // 
            // MetroGraphs
            // 
            this.AutoScaleDimensions = new System.Drawing.SizeF(6F, 13F);
            this.AutoScaleMode = System.Windows.Forms.AutoScaleMode.Font;
            this.ClientSize = new System.Drawing.Size(894, 381);
            this.Controls.Add(this.tabControl);
            this.Icon = ((System.Drawing.Icon)(resources.GetObject("$this.Icon")));
            this.Name = "MetroGraphs";
            this.Text = "MetroGraphs";
            this.tabControl.ResumeLayout(false);
            this.tabPage1.ResumeLayout(false);
            this.tableLayoutPanel1.ResumeLayout(false);
            this.tabPage2.ResumeLayout(false);
            this.tableLayoutPanel2.ResumeLayout(false);
            this.tabPage3.ResumeLayout(false);
            this.tableLayoutPanel3.ResumeLayout(false);
            this.tabPage4.ResumeLayout(false);
            this.tableLayoutPanel4.ResumeLayout(false);
            this.tabPage5.ResumeLayout(false);
            this.tabPageQuality.ResumeLayout(false);
            this.tableLayoutPanelQuality.ResumeLayout(false);
            this.tableLayoutPanelQuality.PerformLayout();
            this.tabPage6.ResumeLayout(false);
            this.tabPage6.PerformLayout();
            this.tableLayoutPanelTools.ResumeLayout(false);
            this.tableLayoutPanelTools.PerformLayout();
            ((System.ComponentModel.ISupportInitialize)(this.dataGridView)).EndInit();
            this.ResumeLayout(false);

        }

        #endregion

        private System.Windows.Forms.TabControl tabControl;
        private System.Windows.Forms.TabPage tabPage1;
        private System.Windows.Forms.TabPage tabPage2;
        private System.Windows.Forms.TabPage tabPage3;
        private System.Windows.Forms.TabPage tabPage4;
        private System.Windows.Forms.TabPage tabPage5;
        private System.Windows.Forms.WebBrowser webBrowser1;
        private OxyPlot.WindowsForms.PlotView scatterPlot;
        private OxyPlot.WindowsForms.PlotView histogramPlotX;
        private OxyPlot.WindowsForms.PlotView errorBoxplotX;
        private System.Windows.Forms.TableLayoutPanel tableLayoutPanel1;
        private OxyPlot.WindowsForms.PlotView errorScatterPlot;
        private System.Windows.Forms.TableLayoutPanel tableLayoutPanel2;
        private OxyPlot.WindowsForms.PlotView histogramPlotY;
        private System.Windows.Forms.TableLayoutPanel tableLayoutPanel3;
        private OxyPlot.WindowsForms.PlotView errorBoxplotY;
        private System.Windows.Forms.TableLayoutPanel tableLayoutPanel4;
        private OxyPlot.WindowsForms.PlotView sigmaPlotX;
        private OxyPlot.WindowsForms.PlotView sigmaPlotY;
        private OxyPlot.WindowsForms.PlotView yieldPlot;
        private System.Windows.Forms.TabPage tabPageQuality;
        private System.Windows.Forms.TableLayoutPanel tableLayoutPanelQuality;
        private System.Windows.Forms.ComboBox comboPlotType;
        private OxyPlot.WindowsForms.PlotView printPlot;
        private System.Windows.Forms.TabPage tabPage6;
        private System.Windows.Forms.Button btnSaveSummary;
        private System.Windows.Forms.CheckBox chkEntropy;
        private System.Windows.Forms.CheckBox chkRemoveFit;
        private System.Windows.Forms.ListBox PrintList;
        private System.Windows.Forms.Button btnSavePlot;
        private System.Windows.Forms.Button btnCopyStats;
        private System.Windows.Forms.TableLayoutPanel tableLayoutPanelTools;
        private System.Windows.Forms.DataGridView dataGridView;
        private System.Windows.Forms.Button btnApplyDataFilters;
        private System.Windows.Forms.DataGridViewComboBoxColumn Field;
        private System.Windows.Forms.DataGridViewComboBoxColumn Operator;
        private System.Windows.Forms.DataGridViewTextBoxColumn Value;
    }
}