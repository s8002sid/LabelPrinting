namespace ExcelMaintenance
{
    partial class MainForm
    {
        private System.Windows.Forms.TextBox pathBox;
        private System.Windows.Forms.Button browseButton;
        private System.Windows.Forms.RadioButton extendRadio;
        private System.Windows.Forms.RadioButton newRadio;
        private System.Windows.Forms.DataGridView grid;
        private System.Windows.Forms.Label summaryLabel;
        private System.Windows.Forms.Label destinationLabel;
        private System.Windows.Forms.Label statusLabel;
        private System.Windows.Forms.Button runButton;
        private System.Windows.Forms.Button repairButton;
        private System.Windows.Forms.PictureBox brandingLogo;

        protected override void Dispose(bool disposing)
        {
            if (disposing)
            {
                if (this.brandingLogo != null && this.brandingLogo.Image != null)
                    this.brandingLogo.Image.Dispose();
                if (this.Icon != null)
                    this.Icon.Dispose();
            }
            base.Dispose(disposing);
        }

        private void InitializeComponent()
        {
            System.Windows.Forms.TableLayoutPanel layout = new System.Windows.Forms.TableLayoutPanel();
            System.Windows.Forms.Label instructions = new System.Windows.Forms.Label();
            System.Windows.Forms.TableLayoutPanel header = new System.Windows.Forms.TableLayoutPanel();
            System.Windows.Forms.TableLayoutPanel filePanel = new System.Windows.Forms.TableLayoutPanel();
            System.Windows.Forms.FlowLayoutPanel modePanel = new System.Windows.Forms.FlowLayoutPanel();
            System.Windows.Forms.TableLayoutPanel footer = new System.Windows.Forms.TableLayoutPanel();
            System.Windows.Forms.DataGridViewTextBoxColumn typeColumn = new System.Windows.Forms.DataGridViewTextBoxColumn();
            System.Windows.Forms.DataGridViewTextBoxColumn allocatedColumn = new System.Windows.Forms.DataGridViewTextBoxColumn();
            System.Windows.Forms.DataGridViewTextBoxColumn occupiedColumn = new System.Windows.Forms.DataGridViewTextBoxColumn();
            System.Windows.Forms.DataGridViewTextBoxColumn emptyColumn = new System.Windows.Forms.DataGridViewTextBoxColumn();
            System.Windows.Forms.DataGridViewTextBoxColumn trailingColumn = new System.Windows.Forms.DataGridViewTextBoxColumn();
            System.Windows.Forms.DataGridViewTextBoxColumn nextColumn = new System.Windows.Forms.DataGridViewTextBoxColumn();
            System.Windows.Forms.DataGridViewTextBoxColumn requestedColumn = new System.Windows.Forms.DataGridViewTextBoxColumn();
            this.pathBox = new System.Windows.Forms.TextBox();
            this.browseButton = new System.Windows.Forms.Button();
            this.extendRadio = new System.Windows.Forms.RadioButton();
            this.newRadio = new System.Windows.Forms.RadioButton();
            this.grid = new System.Windows.Forms.DataGridView();
            this.summaryLabel = new System.Windows.Forms.Label();
            this.destinationLabel = new System.Windows.Forms.Label();
            this.statusLabel = new System.Windows.Forms.Label();
            this.runButton = new System.Windows.Forms.Button();
            this.repairButton = new System.Windows.Forms.Button();
            this.brandingLogo = new System.Windows.Forms.PictureBox();
            ((System.ComponentModel.ISupportInitialize)(this.grid)).BeginInit();
            this.SuspendLayout();
            layout.Dock = System.Windows.Forms.DockStyle.Fill;
            layout.Padding = new System.Windows.Forms.Padding(10);
            layout.ColumnCount = 1;
            layout.RowCount = 7;
            layout.ColumnStyles.Add(new System.Windows.Forms.ColumnStyle(System.Windows.Forms.SizeType.Percent, 100F));
            layout.RowStyles.Add(new System.Windows.Forms.RowStyle(System.Windows.Forms.SizeType.Absolute, 48F));
            layout.RowStyles.Add(new System.Windows.Forms.RowStyle(System.Windows.Forms.SizeType.Absolute, 34F));
            layout.RowStyles.Add(new System.Windows.Forms.RowStyle(System.Windows.Forms.SizeType.Absolute, 34F));
            layout.RowStyles.Add(new System.Windows.Forms.RowStyle(System.Windows.Forms.SizeType.Percent, 100F));
            layout.RowStyles.Add(new System.Windows.Forms.RowStyle(System.Windows.Forms.SizeType.Absolute, 30F));
            layout.RowStyles.Add(new System.Windows.Forms.RowStyle(System.Windows.Forms.SizeType.Absolute, 46F));
            layout.RowStyles.Add(new System.Windows.Forms.RowStyle(System.Windows.Forms.SizeType.Absolute, 42F));
            instructions.Text = "Save and close the workbook in Excel before browsing or running maintenance.\r\nNew files start after the last occupied entry of each type. Earlier empty gaps are never reused.";
            instructions.Dock = System.Windows.Forms.DockStyle.Fill;
            instructions.AutoSize = true;
            header.Dock = System.Windows.Forms.DockStyle.Fill;
            header.ColumnCount = 2;
            header.ColumnStyles.Add(new System.Windows.Forms.ColumnStyle(System.Windows.Forms.SizeType.Absolute, 48F));
            header.ColumnStyles.Add(new System.Windows.Forms.ColumnStyle(System.Windows.Forms.SizeType.Percent, 100F));
            this.brandingLogo.Name = "brandingLogo";
            this.brandingLogo.Image = new System.Drawing.Bitmap(typeof(MainForm), "VTExcelMaintenance.png");
            this.brandingLogo.SizeMode = System.Windows.Forms.PictureBoxSizeMode.Zoom;
            this.brandingLogo.Dock = System.Windows.Forms.DockStyle.Fill;
            this.brandingLogo.TabStop = false;
            this.brandingLogo.AccessibleName = "VTExcelMaintainance logo";
            header.Controls.Add(this.brandingLogo, 0, 0);
            header.Controls.Add(instructions, 1, 0);
            filePanel.Dock = System.Windows.Forms.DockStyle.Fill;
            filePanel.ColumnCount = 2;
            filePanel.ColumnStyles.Add(new System.Windows.Forms.ColumnStyle(System.Windows.Forms.SizeType.Percent, 100F));
            filePanel.ColumnStyles.Add(new System.Windows.Forms.ColumnStyle(System.Windows.Forms.SizeType.Absolute, 100F));
            this.pathBox.ReadOnly = true;
            this.pathBox.Dock = System.Windows.Forms.DockStyle.Fill;
            this.pathBox.Name = "pathBox";
            this.browseButton.Text = "Browse...";
            this.browseButton.Dock = System.Windows.Forms.DockStyle.Fill;
            this.browseButton.Click += new System.EventHandler(this.BrowseClick);
            filePanel.Controls.Add(this.pathBox, 0, 0);
            filePanel.Controls.Add(this.browseButton, 1, 0);
            modePanel.Dock = System.Windows.Forms.DockStyle.Fill;
            this.extendRadio.Text = "Extend existing workbook";
            this.extendRadio.AutoSize = true;
            this.extendRadio.Checked = true;
            this.extendRadio.CheckedChanged += new System.EventHandler(this.ModeChanged);
            this.newRadio.Text = "Generate new workbook";
            this.newRadio.AutoSize = true;
            this.newRadio.CheckedChanged += new System.EventHandler(this.ModeChanged);
            modePanel.Controls.Add(this.extendRadio);
            modePanel.Controls.Add(this.newRadio);
            this.grid.Name = "allocationGrid";
            this.grid.Dock = System.Windows.Forms.DockStyle.Fill;
            this.grid.AllowUserToAddRows = false;
            this.grid.AllowUserToDeleteRows = false;
            this.grid.AllowUserToOrderColumns = false;
            this.grid.RowHeadersVisible = false;
            this.grid.AutoSizeColumnsMode = System.Windows.Forms.DataGridViewAutoSizeColumnsMode.Fill;
            this.grid.SelectionMode = System.Windows.Forms.DataGridViewSelectionMode.CellSelect;
            this.grid.MultiSelect = false;
            this.grid.EditMode = System.Windows.Forms.DataGridViewEditMode.EditOnEnter;
            this.grid.DataError += new System.Windows.Forms.DataGridViewDataErrorEventHandler(this.GridDataError);
            typeColumn.HeaderText = "Item type";
            typeColumn.Name = "itemType";
            typeColumn.ReadOnly = true;
            typeColumn.FillWeight = 130F;
            typeColumn.SortMode = System.Windows.Forms.DataGridViewColumnSortMode.NotSortable;
            allocatedColumn.HeaderText = "Allocated";
            allocatedColumn.ReadOnly = true;
            allocatedColumn.SortMode = System.Windows.Forms.DataGridViewColumnSortMode.NotSortable;
            occupiedColumn.HeaderText = "Occupied";
            occupiedColumn.ReadOnly = true;
            occupiedColumn.SortMode = System.Windows.Forms.DataGridViewColumnSortMode.NotSortable;
            emptyColumn.HeaderText = "Empty (all)";
            emptyColumn.ReadOnly = true;
            emptyColumn.SortMode = System.Windows.Forms.DataGridViewColumnSortMode.NotSortable;
            trailingColumn.HeaderText = "Trailing free";
            trailingColumn.ReadOnly = true;
            trailingColumn.SortMode = System.Windows.Forms.DataGridViewColumnSortMode.NotSortable;
            nextColumn.HeaderText = "New file starts at";
            nextColumn.ReadOnly = true;
            nextColumn.FillWeight = 120F;
            nextColumn.SortMode = System.Windows.Forms.DataGridViewColumnSortMode.NotSortable;
            requestedColumn.HeaderText = "Slots to add";
            requestedColumn.Name = "requestedSlots";
            requestedColumn.ValueType = typeof(int);
            requestedColumn.FillWeight = 120F;
            requestedColumn.SortMode = System.Windows.Forms.DataGridViewColumnSortMode.NotSortable;
            this.grid.Columns.AddRange(new System.Windows.Forms.DataGridViewColumn[] {
                typeColumn, allocatedColumn, occupiedColumn, emptyColumn, trailingColumn, nextColumn, requestedColumn });
            this.summaryLabel.Dock = System.Windows.Forms.DockStyle.Fill;
            this.summaryLabel.TextAlign = System.Drawing.ContentAlignment.MiddleLeft;
            this.summaryLabel.Text = "Browse a workbook to display allocated entries of every item type.";
            this.destinationLabel.Dock = System.Windows.Forms.DockStyle.Fill;
            this.destinationLabel.AutoEllipsis = true;
            this.destinationLabel.TextAlign = System.Drawing.ContentAlignment.MiddleLeft;
            footer.Dock = System.Windows.Forms.DockStyle.Fill;
            footer.ColumnCount = 3;
            footer.ColumnStyles.Add(new System.Windows.Forms.ColumnStyle(System.Windows.Forms.SizeType.Percent, 100F));
            footer.ColumnStyles.Add(new System.Windows.Forms.ColumnStyle(System.Windows.Forms.SizeType.Absolute, 130F));
            footer.ColumnStyles.Add(new System.Windows.Forms.ColumnStyle(System.Windows.Forms.SizeType.Absolute, 210F));
            this.statusLabel.Dock = System.Windows.Forms.DockStyle.Fill;
            this.statusLabel.TextAlign = System.Drawing.ContentAlignment.MiddleLeft;
            this.statusLabel.Text = "Ready.";
            this.runButton.Dock = System.Windows.Forms.DockStyle.Fill;
            this.runButton.Text = "Extend workbook";
            this.runButton.Enabled = false;
            this.runButton.Click += new System.EventHandler(this.RunClick);
            this.repairButton.Name = "repairButton";
            this.repairButton.Text = "Excel Repair";
            this.repairButton.Dock = System.Windows.Forms.DockStyle.Fill;
            this.repairButton.Enabled = false;
            this.repairButton.Click += new System.EventHandler(this.RepairClick);
            footer.Controls.Add(this.statusLabel, 0, 0);
            footer.Controls.Add(this.repairButton, 1, 0);
            footer.Controls.Add(this.runButton, 2, 0);
            layout.Controls.Add(header, 0, 0);
            layout.Controls.Add(filePanel, 0, 1);
            layout.Controls.Add(modePanel, 0, 2);
            layout.Controls.Add(this.grid, 0, 3);
            layout.Controls.Add(this.summaryLabel, 0, 4);
            layout.Controls.Add(this.destinationLabel, 0, 5);
            layout.Controls.Add(footer, 0, 6);
            this.AutoScaleDimensions = new System.Drawing.SizeF(6F, 13F);
            this.AutoScaleMode = System.Windows.Forms.AutoScaleMode.Font;
            this.ClientSize = new System.Drawing.Size(980, 600);
            this.MinimumSize = new System.Drawing.Size(850, 500);
            this.Controls.Add(layout);
            this.StartPosition = System.Windows.Forms.FormStartPosition.CenterScreen;
            this.Icon = new System.Drawing.Icon(typeof(MainForm), "VTExcelMaintenance.ico");
            this.Text = "VTExcelMaintainance - Busy Entry";
            this.FormClosing += new System.Windows.Forms.FormClosingEventHandler(this.ClosingForm);
            ((System.ComponentModel.ISupportInitialize)(this.grid)).EndInit();
            this.ResumeLayout(false);
        }
    }
}
