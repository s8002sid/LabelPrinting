using System;
using System.Drawing;
using System.Globalization;
using System.Windows.Forms;

namespace RateCalculator
{
    internal sealed class MainForm : Form
    {
        private readonly ItemGrid items = new ItemGrid();
        private readonly TextBox[] additions = new TextBox[4];
        private readonly TextBox[] percentages = new TextBox[4];
        private readonly Label status = new Label();
        private readonly string[] rateNames = new string[] { "5", "6", "7", "MRP" };
        private bool committingEdit;

        public MainForm()
        {
            string version = typeof(MainForm).Assembly.GetName().Version.ToString(3);
            Text = "VT Rate Calculator v" + version;
            Icon = Icon.ExtractAssociatedIcon(Application.ExecutablePath);
            StartPosition = FormStartPosition.CenterScreen;
            ClientSize = new Size(800, 640);
            MinimumSize = new Size(816, 678);
            AutoScaleMode = AutoScaleMode.Font;
            Font = new Font("Microsoft Sans Serif", 10F);

            TableLayoutPanel layout = new TableLayoutPanel();
            layout.Dock = DockStyle.Fill;
            layout.Padding = new Padding(20);
            layout.ColumnCount = 1;
            layout.RowCount = 6;
            layout.RowStyles.Add(new RowStyle(SizeType.Absolute, 40F));
            layout.RowStyles.Add(new RowStyle(SizeType.Absolute, 185F));
            layout.RowStyles.Add(new RowStyle(SizeType.Percent, 100F));
            layout.RowStyles.Add(new RowStyle(SizeType.Absolute, 45F));
            layout.RowStyles.Add(new RowStyle(SizeType.Absolute, 75F));
            layout.RowStyles.Add(new RowStyle(SizeType.Absolute, 45F));
            Controls.Add(layout);

            Label heading = CreateLabel("VT Rate Calculator v" + version);
            heading.Font = new Font(Font, FontStyle.Bold);
            layout.Controls.Add(heading, 0, 0);

            TableLayoutPanel rates = new TableLayoutPanel();
            rates.Dock = DockStyle.Fill;
            rates.ColumnCount = 3;
            rates.RowCount = 5;
            rates.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 20F));
            rates.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 40F));
            rates.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 40F));
            rates.RowStyles.Add(new RowStyle(SizeType.Percent, 20F));
            rates.Controls.Add(CreateLabel("Rate"), 0, 0);
            rates.Controls.Add(CreateLabel("Addition"), 1, 0);
            rates.Controls.Add(CreateLabel("Percent (%)"), 2, 0);
            for (int i = 0; i < rateNames.Length; i++)
            {
                rates.RowStyles.Add(new RowStyle(SizeType.Percent, 20F));
                rates.Controls.Add(CreateLabel(rateNames[i]), 0, i + 1);
                additions[i] = CreateInput("Addition" + rateNames[i], "0");
                percentages[i] = CreateInput("Percentage" + rateNames[i], "");
                rates.Controls.Add(additions[i], 1, i + 1);
                rates.Controls.Add(percentages[i], 2, i + 1);
            }
            layout.Controls.Add(rates, 0, 1);

            items.Name = "Items";
            items.Dock = DockStyle.Fill;
            items.AutoSizeColumnsMode = DataGridViewAutoSizeColumnsMode.Fill;
            items.AllowUserToAddRows = true;
            items.AllowUserToDeleteRows = true;
            items.AllowUserToOrderColumns = false;
            items.RowHeadersWidth = 30;
            items.BackgroundColor = SystemColors.Window;
            items.ClipboardCopyMode = DataGridViewClipboardCopyMode.EnableWithoutHeaderText;
            string[] columnNames = new string[] { "Item", "CostPrice", "Result5", "Result6", "Result7", "ResultMRP", "Stock" };
            string[] headings = new string[] { "Sno.", "Cost price", "5", "6", "7", "MRP", "Stock" };
            for (int i = 0; i < columnNames.Length; i++)
            {
                DataGridViewTextBoxColumn column = new DataGridViewTextBoxColumn();
                column.Name = columnNames[i];
                column.HeaderText = headings[i];
                column.ReadOnly = i != 1 && i != 6;
                column.SortMode = DataGridViewColumnSortMode.NotSortable;
                if (i == 0)
                {
                    column.AutoSizeMode = DataGridViewAutoSizeColumnMode.None;
                    column.Width = 55;
                    column.Resizable = DataGridViewTriState.False;
                }
                column.DefaultCellStyle.Alignment = DataGridViewContentAlignment.MiddleRight;
                if (column.ReadOnly)
                    column.DefaultCellStyle.BackColor = SystemColors.Control;
                items.Columns.Add(column);
            }
            items.CellValueChanged += CostPriceChanged;
            items.CellEndEdit += CostPriceEditFinished;
            items.RowsAdded += ItemRowsChanged;
            items.RowsRemoved += ItemRowsChanged;
            items.EnterPressed += NextItem;
            items.BackwardRequested += PreviousItem;
            items.CalculateRequested += CalculateClicked;
            layout.Controls.Add(items, 0, 2);

            Button calculate = new Button();
            calculate.Name = "Calculate";
            calculate.Text = "Calculate all items (F2)";
            calculate.AutoSize = true;
            calculate.Click += CalculateClicked;
            Button clear = new Button();
            clear.Name = "Clear";
            clear.Text = "Clear";
            clear.AutoSize = true;
            clear.Click += ClearClicked;
            Button copyForBusy = new Button();
            copyForBusy.Name = "CopyForBusy";
            copyForBusy.Text = "Copy for Busy";
            copyForBusy.AutoSize = true;
            copyForBusy.Click += CopyForBusyClicked;
            FlowLayoutPanel actions = new FlowLayoutPanel();
            actions.Dock = DockStyle.Fill;
            actions.FlowDirection = FlowDirection.RightToLeft;
            actions.Controls.Add(calculate);
            actions.Controls.Add(clear);
            actions.Controls.Add(copyForBusy);
            layout.Controls.Add(actions, 0, 3);

            Label formula = CreateLabel("Enter / Tab: 5% -> 6% -> 7% -> MRP% -> Cost price -> Stock -> next Cost price.\r\nShift+Tab: Backward. Leave cost price: Calculate this row. F2: Calculate all. Stock is optional.\r\nAll rates: whole hundreds -> previous 99. 7/MRP only: 00-09 -> previous 99 (>100); 10-24 -> 25.");
            formula.Dock = DockStyle.Fill;
            layout.Controls.Add(formula, 0, 4);
            status.Name = "Status";
            status.Dock = DockStyle.Fill;
            status.Text = "Enter each cost price and press Enter to calculate automatically.";
            layout.Controls.Add(status, 0, 5);
        }

        protected override void OnShown(EventArgs e)
        {
            base.OnShown(e);
            percentages[0].Focus();
        }

        protected override bool ProcessCmdKey(ref Message msg, Keys keyData)
        {
            if (keyData == Keys.F2)
            {
                CalculateClicked(this, EventArgs.Empty);
                return true;
            }
            if (keyData == Keys.Enter || keyData == Keys.Tab || keyData == (Keys.Shift | Keys.Tab))
            {
                for (int i = 0; i < percentages.Length; i++)
                {
                    if (!percentages[i].Focused)
                        continue;
                    if (keyData == (Keys.Shift | Keys.Tab))
                    {
                        if (i == 0)
                            return base.ProcessCmdKey(ref msg, keyData);
                        percentages[i - 1].Focus();
                        return true;
                    }
                    if (i < percentages.Length - 1)
                        percentages[i + 1].Focus();
                    else
                        FocusCostPrice(0);
                    return true;
                }
            }
            return base.ProcessCmdKey(ref msg, keyData);
        }

        private void FocusCostPrice(int rowIndex)
        {
            FocusItemCell(rowIndex, "CostPrice");
        }

        private void FocusItemCell(int rowIndex, string columnName)
        {
            items.CurrentCell = items.Rows[rowIndex].Cells[columnName];
            items.Focus();
            items.BeginEdit(true);
        }

        private void NextItem(object sender, EventArgs e)
        {
            int rowIndex = items.CurrentCell == null ? 0 : items.CurrentCell.RowIndex;
            bool fromStock = items.CurrentCell != null && items.CurrentCell.ColumnIndex == 6;
            if (!CommitCostPrice())
            {
                status.ForeColor = Color.Firebrick;
                status.Text = "Finish editing the cost price before moving to the next row.";
                return;
            }
            if (rowIndex == items.NewRowIndex)
                items.Rows.Add();
            if (!fromStock && !CalculateRows(rowIndex, 1))
                return;
            if (fromStock)
                FocusCostPrice(rowIndex + 1);
            else
                FocusItemCell(rowIndex, "Stock");
        }

        private void PreviousItem(object sender, EventArgs e)
        {
            int rowIndex = items.CurrentCell == null ? 0 : items.CurrentCell.RowIndex;
            bool fromStock = items.CurrentCell != null && items.CurrentCell.ColumnIndex == 6;
            if (!CommitCostPrice())
            {
                status.ForeColor = Color.Firebrick;
                status.Text = "Finish editing the cell before moving backward.";
                return;
            }
            if (!fromStock && !items.Rows[rowIndex].IsNewRow && !CalculateRows(rowIndex, 1))
                return;
            if (fromStock)
                FocusCostPrice(rowIndex);
            else if (rowIndex > 0)
                FocusItemCell(rowIndex - 1, "Stock");
            else
                percentages[3].Focus();
        }

        private static Label CreateLabel(string text)
        {
            Label label = new Label();
            label.Text = text;
            label.AutoSize = true;
            label.Margin = new Padding(3, 7, 3, 3);
            return label;
        }

        private TextBox CreateInput(string name, string initialValue)
        {
            TextBox input = new TextBox();
            input.Name = name;
            input.Text = initialValue;
            input.TextAlign = HorizontalAlignment.Right;
            input.Dock = DockStyle.Fill;
            input.TextChanged += InputChanged;
            return input;
        }

        private void InputChanged(object sender, EventArgs e)
        {
            ClearResults();
            status.ForeColor = SystemColors.ControlText;
            status.Text = "Inputs changed. Press Enter in cost price or F2 to update all rates.";
        }

        private void ClearClicked(object sender, EventArgs e)
        {
            committingEdit = true;
            try { items.CancelEdit(); }
            finally { committingEdit = false; }
            items.Rows.Clear();
            for (int i = 0; i < rateNames.Length; i++)
            {
                additions[i].Text = "0";
                percentages[i].Clear();
            }
            status.ForeColor = SystemColors.ControlText;
            status.Text = "";
            percentages[0].Focus();
        }

        private void CopyForBusyClicked(object sender, EventArgs e)
        {
            int rowIndex = -1;
            foreach (DataGridViewCell cell in items.SelectedCells)
            {
                if (rowIndex >= 0 && rowIndex != cell.RowIndex)
                {
                    status.ForeColor = Color.Firebrick;
                    status.Text = "Copy for Busy: select rates from only one item row.";
                    return;
                }
                rowIndex = cell.RowIndex;
            }
            if (rowIndex < 0 || items.Rows[rowIndex].IsNewRow)
            {
                status.ForeColor = Color.Firebrick;
                status.Text = "Copy for Busy: select calculated rates from one item row.";
                return;
            }
            System.Text.StringBuilder text = new System.Text.StringBuilder();
            for (int column = 2; column < 6; column++)
            {
                DataGridViewCell cell = items.Rows[rowIndex].Cells[column];
                if (!cell.Selected)
                    continue;
                string value = Convert.ToString(cell.Value, CultureInfo.CurrentCulture);
                if (value.Length == 0)
                {
                    status.ForeColor = Color.Firebrick;
                    status.Text = "Copy for Busy: calculate the selected row before copying.";
                    return;
                }
                if (text.Length > 0)
                    text.Append("\r\n");
                text.Append(value);
            }
            if (text.Length == 0)
            {
                status.ForeColor = Color.Firebrick;
                status.Text = "Copy for Busy: select rate cells (5 / 6 / 7 / MRP), not just cost price, Sno., or Stock.";
                return;
            }
            try
            {
                Clipboard.SetText(text.ToString(), TextDataFormat.UnicodeText);
            }
            catch (System.Runtime.InteropServices.ExternalException)
            {
                status.ForeColor = Color.Firebrick;
                status.Text = "The clipboard is busy. Try Copy for Busy again.";
                return;
            }
            status.ForeColor = Color.DarkGreen;
            status.Text = "Selected rates copied vertically for Busy (without headers).";
        }

        private void ClearResults()
        {
            foreach (DataGridViewRow row in items.Rows)
            {
                if (row.IsNewRow)
                    continue;
                ClearRowResults(row);
            }
        }

        private void ClearRowResults(DataGridViewRow row)
        {
            row.ErrorText = "";
            for (int i = 2; i < 6; i++)
                row.Cells[i].Value = null;
        }

        private void CostPriceChanged(object sender, DataGridViewCellEventArgs e)
        {
            if (e.ColumnIndex == 1 && e.RowIndex >= 0)
            {
                ClearRowResults(items.Rows[e.RowIndex]);
                status.ForeColor = SystemColors.ControlText;
                status.Text = "Cost price changed. Leave the cell to calculate this row.";
            }
        }

        private bool CommitCostPrice()
        {
            committingEdit = true;
            try { return items.EndEdit(); }
            finally { committingEdit = false; }
        }

        private void CostPriceEditFinished(object sender, DataGridViewCellEventArgs e)
        {
            if (!committingEdit && e.ColumnIndex == 1 && e.RowIndex >= 0
                && !items.Rows[e.RowIndex].IsNewRow)
                CalculateRows(e.RowIndex, 1, false);
        }

        private void ItemRowsChanged(object sender, EventArgs e)
        {
            foreach (DataGridViewRow row in items.Rows)
            {
                if (!row.IsNewRow)
                    row.Cells[0].Value = row.Index + 1;
            }
        }

        private bool ReadNumber(string text, string fieldName, out decimal value)
        {
            if (!Decimal.TryParse(text, NumberStyles.Number, CultureInfo.CurrentCulture, out value)
                || value < 0m)
            {
                status.ForeColor = Color.Firebrick;
                status.Text = fieldName + ": enter a non-negative number (0 is allowed).";
                return false;
            }
            return true;
        }

        private bool ReadInput(TextBox input, string fieldName, bool focusErrors, out decimal value)
        {
            if (!ReadNumber(input.Text, fieldName, out value))
            {
                if (focusErrors)
                {
                    input.Focus();
                    input.SelectAll();
                }
                return false;
            }
            return true;
        }

        private void CalculateClicked(object sender, EventArgs e)
        {
            if (!CommitCostPrice())
            {
                status.ForeColor = Color.Firebrick;
                status.Text = "Finish editing the cost price before calculating.";
                return;
            }
            ClearResults();
            int itemCount = items.Rows.Count - (items.AllowUserToAddRows ? 1 : 0);
            if (itemCount == 0)
            {
                status.ForeColor = Color.Firebrick;
                status.Text = "Enter at least one item's cost price.";
                return;
            }
            CalculateRows(0, itemCount);
        }

        private bool CalculateRows(int firstRow, int itemCount)
        {
            return CalculateRows(firstRow, itemCount, true);
        }

        private bool CalculateRows(int firstRow, int itemCount, bool focusErrors)
        {
            for (int i = firstRow; i < firstRow + itemCount; i++)
                ClearRowResults(items.Rows[i]);
            decimal[] additionValues = new decimal[4];
            decimal[] percentageValues = new decimal[4];
            for (int i = 0; i < rateNames.Length; i++)
            {
                if (!ReadInput(additions[i], "Rate " + rateNames[i] + " addition", focusErrors, out additionValues[i])
                    || !ReadInput(percentages[i], "Rate " + rateNames[i] + " percentage", focusErrors, out percentageValues[i]))
                    return false;
            }

            decimal[,] calculated = new decimal[itemCount, 4];
            for (int rowIndex = 0; rowIndex < itemCount; rowIndex++)
            {
                DataGridViewRow row = items.Rows[firstRow + rowIndex];
                decimal cost;
                if (!ReadNumber(Convert.ToString(row.Cells[1].Value, CultureInfo.CurrentCulture),
                    "Item " + (firstRow + rowIndex + 1) + " cost price", out cost))
                {
                    row.ErrorText = status.Text;
                    if (focusErrors)
                    {
                        items.CurrentCell = row.Cells[1];
                        items.Focus();
                    }
                    return false;
                }
                try
                {
                    for (int i = 0; i < 3; i++)
                        calculated[rowIndex, i] = RateCalculation.Calculate(cost, additionValues[i], percentageValues[i], i == 2);
                    calculated[rowIndex, 3] = RateCalculation.Calculate(calculated[rowIndex, 2], additionValues[3], percentageValues[3], true);
                }
                catch (OverflowException)
                {
                    status.ForeColor = Color.Firebrick;
                    status.Text = "Item " + (firstRow + rowIndex + 1) + ": calculation too large. Reduce cost price, addition or percentage.";
                    row.ErrorText = status.Text;
                    return false;
                }
            }

            for (int rowIndex = 0; rowIndex < itemCount; rowIndex++)
            {
                for (int i = 0; i < rateNames.Length; i++)
                    items.Rows[firstRow + rowIndex].Cells[i + 2].Value = calculated[rowIndex, i].ToString("0", CultureInfo.CurrentCulture);
            }
            status.ForeColor = Color.DarkGreen;
            status.Text = "Calculated " + itemCount + " item(s). Results are read-only.";
            return true;
        }
    }

    internal sealed class ItemGrid : DataGridView
    {
        public event EventHandler EnterPressed;
        public event EventHandler CalculateRequested;
        public event EventHandler BackwardRequested;

        private bool HandleShortcut(Keys keyData)
        {
            EventHandler handler;
            if (keyData == Keys.Enter || keyData == Keys.Tab)
                handler = EnterPressed;
            else if (keyData == (Keys.Shift | Keys.Tab))
                handler = BackwardRequested;
            else if (keyData == Keys.F2)
                handler = CalculateRequested;
            else
                return false;
            if (handler == null)
                return false;
            handler(this, EventArgs.Empty);
            return true;
        }

        protected override bool ProcessCmdKey(ref Message msg, Keys keyData)
        {
            return HandleShortcut(keyData) || base.ProcessCmdKey(ref msg, keyData);
        }

        protected override bool ProcessDialogKey(Keys keyData)
        {
            return HandleShortcut(keyData) || base.ProcessDialogKey(keyData);
        }

        protected override bool ProcessDataGridViewKey(KeyEventArgs e)
        {
            return HandleShortcut(e.KeyData) || base.ProcessDataGridViewKey(e);
        }
    }
}
