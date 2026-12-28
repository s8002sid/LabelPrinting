using System;
using System.Globalization;
using System.Windows.Forms;

namespace RateCalculator
{
    internal static class TestRunner
    {
        private static int assertions;

        [STAThread]
        private static int Main()
        {
            try
            {
                TestWorkbookExamples();
                TestRoundingAndAdditions();
                TestInvalidModelInputs();
                TestForm();
                TestKeyboardFlow();
                TestLeavingCostPrice();
                Console.WriteLine("PASS: " + assertions + " assertions.");
                return 0;
            }
            catch (Exception exception)
            {
                Console.Error.WriteLine(exception);
                return 1;
            }
        }

        private static void Check(bool condition, string message)
        {
            assertions++;
            if (!condition)
                throw new InvalidOperationException(message);
        }

        private static void TestWorkbookExamples()
        {
            decimal[,] examples = new decimal[,] {
                {580m, 645m, 755m, 785m, 1650m},
                {410m, 455m, 535m, 555m, 1170m},
                {590m, 655m, 770m, 800m, 1680m},
                {475m, 530m, 620m, 645m, 1355m}
            };
            for (int row = 0; row < examples.GetLength(0); row++)
            {
                Check(RateCalculation.Calculate(examples[row, 0], 0m, 11m) == examples[row, 1], "Workbook rate 5");
                Check(RateCalculation.Calculate(examples[row, 0], 0m, 30m) == examples[row, 2], "Workbook rate 6");
                decimal rate7 = RateCalculation.Calculate(examples[row, 0], 0m, 35m);
                Check(rate7 == examples[row, 3], "Workbook rate 7");
                Check(RateCalculation.Calculate(rate7, 0m, 110m) == examples[row, 4], "Workbook MRP");
            }
        }

        private static void TestRoundingAndAdditions()
        {
            Check(RateCalculation.Calculate(10.49m, 0m, 0m) == 10m, "Round before ceiling");
            Check(RateCalculation.Calculate(10.5m, 0m, 0m) == 15m, "Excel midpoint rounds away from zero");
            Check(RateCalculation.Calculate(0m, 0m, 0m) == 0m, "Zero price");
            Check(RateCalculation.Calculate(100m, 10m, 10m) == 125m, "Addition before markup");
            Check(RateCalculation.Calculate(100m, 0.5m, 12.5m) == 115m, "Fractional inputs");
            Check(RateCalculation.Calculate(100m, 0m, 200m) == 300m, "Percentages over 100");
        }

        private static void TestInvalidModelInputs()
        {
            for (int i = 0; i < 3; i++)
            {
                bool rejected = false;
                try { RateCalculation.Calculate(i == 0 ? -1m : 1m, i == 1 ? -1m : 0m, i == 2 ? -1m : 0m); }
                catch (ArgumentOutOfRangeException) { rejected = true; }
                Check(rejected, "Reject negative input " + i);
            }
            bool overflow = false;
            try { RateCalculation.Calculate(Decimal.MaxValue, 1m, 0m); }
            catch (OverflowException) { overflow = true; }
            Check(overflow, "Overflow is explicit");
        }

        private static TextBox Box(MainForm form, string name)
        {
            return (TextBox)form.Controls.Find(name, true)[0];
        }

        private static void Calculate(MainForm form)
        {
            ((Button)form.Controls.Find("Calculate", true)[0]).PerformClick();
        }

        private static string Result(DataGridView grid, int row, string rate)
        {
            return Convert.ToString(grid.Rows[row].Cells["Result" + rate].Value, CultureInfo.CurrentCulture);
        }

        private static void CheckEmptyResults(DataGridView grid)
        {
            foreach (DataGridViewRow row in grid.Rows)
            {
                if (row.IsNewRow)
                    continue;
                for (int column = 2; column < grid.Columns.Count; column++)
                    Check(row.Cells[column].Value == null, "No stale or partial results");
            }
        }

        private static void TestForm()
        {
            using (MainForm form = new MainForm())
            {
                form.Show();
                string[] names = new string[] { "5", "6", "7", "MRP" };
                DataGridView grid = (DataGridView)form.Controls.Find("Items", true)[0];
                Check(!grid.Columns["CostPrice"].ReadOnly, "Cost editable");
                Check(grid.Columns["Item"].ReadOnly, "Item number read-only");
                Check(grid.Columns["Item"].HeaderText == "Sno.", "Serial-number heading");
                Check(grid.Columns["Item"].Width <= 60, "Serial-number column is narrow");
                int serialWidth = grid.Columns["Item"].Width;
                form.Width += 200;
                Check(grid.Columns["Item"].Width == serialWidth, "Serial-number column does not expand with window");
                for (int i = 0; i < names.Length; i++)
                {
                    Check(!Box(form, "Addition" + names[i]).ReadOnly, "Addition editable");
                    Check(Box(form, "Addition" + names[i]).Text == "0", "Addition defaults to zero");
                    Check(!Box(form, "Percentage" + names[i]).ReadOnly, "Percentage editable");
                    Check(Box(form, "Percentage" + names[i]).Text == "", "Percentage starts blank");
                    Check(grid.Columns["Result" + names[i]].ReadOnly, "Result read-only");
                }
                Calculate(form);
                Check(form.Controls.Find("Status", true)[0].Text.IndexOf("Enter at least one") == 0, "Empty matrix rejected");
                grid.Rows.Add(null, "580");
                grid.Rows.Add(null, "410");
                grid.Rows.Add(null, "590");
                grid.Rows.Add(null, "475");
                string[] workbookPercentages = new string[] { "11", "30", "35", "110" };
                for (int i = 0; i < names.Length; i++)
                {
                    Calculate(form);
                    Check(form.Controls.Find("Status", true)[0].Text.IndexOf("Rate " + names[i] + " percentage:") == 0,
                        "Each percentage must be supplied by the user");
                    CheckEmptyResults(grid);
                    Box(form, "Percentage" + names[i]).Text = workbookPercentages[i];
                }
                Calculate(form);
                string[,] expected = new string[,] {
                    {"645", "755", "785", "1650"},
                    {"455", "535", "555", "1170"},
                    {"655", "770", "800", "1680"},
                    {"530", "620", "645", "1355"}
                };
                for (int row = 0; row < 4; row++)
                {
                    Check(Convert.ToInt32(grid.Rows[row].Cells["Item"].Value) == row + 1, "Generated item number");
                    for (int i = 0; i < names.Length; i++)
                        Check(Result(grid, row, names[i]) == expected[row, i], "Complete workbook matrix");
                }
                Check(grid.Rows[4].IsNewRow, "Blank placeholder not calculated");
                Check(form.Controls.Find("Status", true)[0].Text.IndexOf("Calculated 4 item(s)") == 0, "Calculated item count");

                grid.ClearSelection();
                grid.Rows[0].Cells["Result5"].Selected = true;
                Check((string)grid.GetClipboardContent().GetData(DataFormats.UnicodeText) == "645",
                    "Copy single calculated value without heading");
                grid.ClearSelection();
                for (int row = 0; row < 2; row++)
                {
                    for (int column = 2; column < 6; column++)
                        grid.Rows[row].Cells[column].Selected = true;
                }
                Check((string)grid.GetClipboardContent().GetData(DataFormats.UnicodeText)
                    == "645\t755\t785\t1650\r\n455\t535\t555\t1170",
                    "Copy selected calculated matrix without column names");

                Box(form, "AdditionMRP").Text = "10";
                CheckEmptyResults(grid);
                Calculate(form);
                Check(Result(grid, 0, "MRP") == "1670", "MRP addition applies to rounded rate 7");
                Check(Result(grid, 1, "MRP") == "1190", "Shared MRP addition applies to another item");
                Box(form, "Percentage5").Text = "20";
                Calculate(form);
                Check(Result(grid, 0, "5") == "700", "User percentage applied");
                Check(Result(grid, 1, "5") == "495", "Shared percentage applied");

                grid.Rows[0].Cells["CostPrice"].Value = "100";
                Check(Result(grid, 0, "5") == "", "Edited row invalidated");
                Check(Result(grid, 1, "5") == "495", "Other row preserved on edit");
                string[] additions = new string[] { "10", "20", "30", "40" };
                string[] percentages = new string[] { "10", "20", "30", "40" };
                string[] customResults = new string[] { "125", "145", "170", "295" };
                for (int i = 0; i < names.Length; i++)
                {
                    Box(form, "Addition" + names[i]).Text = additions[i];
                    Box(form, "Percentage" + names[i]).Text = percentages[i];
                }
                Calculate(form);
                for (int i = 0; i < names.Length; i++)
                    Check(Result(grid, 0, names[i]) == customResults[i], "Each rate uses its own editable rules");

                string[] invalid = new string[] { "", "abc", "-1", "999999999999999999999999999999999" };
                foreach (string value in invalid)
                {
                    grid.Rows[3].Cells["CostPrice"].Value = value;
                    Calculate(form);
                    CheckEmptyResults(grid);
                    Check(form.Controls.Find("Status", true)[0].Text.IndexOf("Item 4 cost price:") == 0, "Affected item displayed");
                    Check(grid.Rows[3].ErrorText != "", "Row error displayed");
                }
                grid.Rows[3].Cells["CostPrice"].Value = "475";
                Box(form, "Addition6").Text = "invalid";
                Calculate(form);
                Check(form.Controls.Find("Status", true)[0].Text.IndexOf("Rate 6 addition:") == 0, "Addition error displayed");
                Box(form, "Addition6").Text = "0";
                Box(form, "Percentage7").Text = "-1";
                Calculate(form);
                Check(form.Controls.Find("Status", true)[0].Text.IndexOf("Rate 7 percentage:") == 0, "Percentage error displayed");
                Box(form, "Percentage7").Text = "35";
                grid.Rows[3].Cells["CostPrice"].Value = Decimal.MaxValue.ToString(CultureInfo.CurrentCulture);
                Calculate(form);
                Check(form.Controls.Find("Status", true)[0].Text.IndexOf("Item 4: calculation too large.") == 0, "Overflow item displayed");
                CheckEmptyResults(grid);
                grid.Rows[3].Cells["CostPrice"].Value = "475";
                Calculate(form);
                grid.Rows.RemoveAt(1);
                Check(Result(grid, 0, "5") != "" && Result(grid, 1, "5") != "", "Delete preserves other results");
                Check(Convert.ToInt32(grid.Rows[1].Cells["Item"].Value) == 2, "Renumber after delete");
                Calculate(form);
                Check(form.Controls.Find("Status", true)[0].Text.IndexOf("Calculated 3 item(s)") == 0, "Delete updates item count");
                grid.Rows.Add(null, "580");
                Check(Result(grid, 0, "5") != "" && Result(grid, 3, "5") == "", "Add preserves existing results");
                Calculate(form);
                Check(form.Controls.Find("Status", true)[0].Text.IndexOf("Calculated 4 item(s)") == 0, "Add updates item count");

                CultureInfo original = System.Threading.Thread.CurrentThread.CurrentCulture;
                try
                {
                    System.Threading.Thread.CurrentThread.CurrentCulture = new CultureInfo("fr-FR");
                    grid.Rows[0].Cells["CostPrice"].Value = "10,5";
                    grid.Rows[1].Cells["CostPrice"].Value = "0";
                    for (int i = 0; i < names.Length; i++)
                    {
                        Box(form, "Addition" + names[i]).Text = "0";
                        Box(form, "Percentage" + names[i]).Text = "0";
                    }
                    Calculate(form);
                    Check(Result(grid, 0, "5") == "15", "Current culture decimal separator");
                    Check(Result(grid, 0, "MRP") == "15", "MRP recalculates with edited inputs");
                    Check(Result(grid, 1, "5") == "0", "Zero cost item allowed");
                    grid.CurrentCell = grid.Rows[0].Cells["CostPrice"];
                    Check(grid.BeginEdit(true), "Start cost-price edit");
                    ((TextBox)grid.EditingControl).Text = "20,5";
                    Calculate(form);
                    Check(Result(grid, 0, "5") == "25", "Calculate commits active cell edit");
                    Check(Result(grid, 0, "MRP") == "25", "Committed cost feeds MRP");
                    grid.CurrentCell = grid.Rows[0].Cells["Result5"];
                    Check(!grid.BeginEdit(true), "Calculated cell cannot enter edit mode");
                    grid.CurrentCell = grid.Rows[grid.NewRowIndex].Cells["CostPrice"];
                    Check(grid.BeginEdit(true), "Enter cost price in placeholder row");
                    ((TextBox)grid.EditingControl).Text = "30,5";
                    Calculate(form);
                    Check(Result(grid, 4, "5") == "35", "Newly typed item calculated");
                    Check(Result(grid, 4, "MRP") == "35", "Newly typed item's MRP calculated");
                    Check(Convert.ToInt32(grid.Rows[4].Cells["Item"].Value) == 5, "Typed item numbered");
                    Check(grid.Rows[5].IsNewRow, "New placeholder retained");
                }
                finally { System.Threading.Thread.CurrentThread.CurrentCulture = original; }
                ClearAndCheck(form, grid, names);
                ClearAndCheck(form, grid, names);
                for (int i = 0; i < names.Length; i++)
                {
                    Box(form, "Addition" + names[i]).Text = "0";
                    Box(form, "Percentage" + names[i]).Text = "0";
                }
                grid.Rows.Add(null, "10");
                Calculate(form);
                Check(Result(grid, 0, "MRP") == "10", "Calculator reusable after clear");
                grid.CurrentCell = grid.Rows[0].Cells["CostPrice"];
                Check(grid.BeginEdit(true), "Begin pending edit before clear");
                ((TextBox)grid.EditingControl).Text = "20";
                ClearAndCheck(form, grid, names);
                Check(!grid.IsCurrentCellInEditMode, "Clear cancels pending cell edit");
                grid.Rows.Add(null, "invalid");
                Calculate(form);
                Check(form.Controls.Find("Status", true)[0].Text != "", "Validation shown before clear");
                ClearAndCheck(form, grid, names);
                form.Close();
            }
        }

        private static void ClearAndCheck(MainForm form, DataGridView grid, string[] names)
        {
            ((Button)form.Controls.Find("Clear", true)[0]).PerformClick();
            for (int i = 0; i < names.Length; i++)
            {
                Check(Box(form, "Addition" + names[i]).Text == "0", "Clear restores addition to zero");
                Check(Box(form, "Percentage" + names[i]).Text == "", "Clear blanks percentage");
            }
            Check(grid.Rows.Count == 1 && grid.Rows[0].IsNewRow, "Clear removes all items");
            foreach (DataGridViewCell cell in grid.Rows[0].Cells)
                Check(cell.Value == null, "Cleared matrix is completely blank");
            Check(form.Controls.Find("Status", true)[0].Text == "", "Clear removes status and validation errors");
        }

        private static void PressCommand(Control control, Keys key)
        {
            System.Reflection.MethodInfo method = control.GetType().GetMethod("ProcessCmdKey",
                System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic);
            object[] arguments = new object[] { Message.Create(control.Handle, 0x100, (IntPtr)(int)key, IntPtr.Zero), key };
            Check((bool)method.Invoke(control, arguments), "Shortcut handled: " + key);
        }

        private static void TestLeavingCostPrice()
        {
            using (MainForm form = new MainForm())
            {
                form.Show();
                form.Activate();
                Application.DoEvents();
                string[] names = new string[] { "5", "6", "7", "MRP" };
                string[] percentages = new string[] { "11", "30", "35", "110" };
                for (int i = 0; i < names.Length; i++)
                    Box(form, "Percentage" + names[i]).Text = percentages[i];
                DataGridView grid = (DataGridView)form.Controls.Find("Items", true)[0];
                grid.Rows.Add(null, "580");
                grid.Rows.Add(null, "410");
                Calculate(form);
                int otherChanges = 0;
                grid.CellValueChanged += delegate(object sender, DataGridViewCellEventArgs e)
                {
                    if (e.RowIndex == 1 && e.ColumnIndex >= 2)
                        otherChanges++;
                };
                grid.CurrentCell = grid.Rows[0].Cells["CostPrice"];
                grid.BeginEdit(true);
                ((TextBox)grid.EditingControl).Text = "590";
                grid.CurrentCell = grid.Rows[1].Cells["CostPrice"];
                Check(Result(grid, 0, "MRP") == "1680", "Changing cells commits and recalculates edited row");
                grid.CurrentCell = grid.Rows[0].Cells["CostPrice"];
                grid.BeginEdit(true);
                ((TextBox)grid.EditingControl).Text = "475";
                System.Reflection.MethodInfo dialogKey = grid.GetType().GetMethod("ProcessDialogKey",
                    System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic);
                dialogKey.Invoke(grid, new object[] { Keys.Tab });
                Check(Result(grid, 0, "MRP") == "1355", "Tab recalculates edited row");
                grid.CurrentCell = grid.Rows[0].Cells["CostPrice"];
                grid.BeginEdit(true);
                ((TextBox)grid.EditingControl).Text = "580";
                Box(form, "Percentage5").Focus();
                Check(Result(grid, 0, "MRP") == "1650", "Leaving grid for another control recalculates");
                Check(otherChanges == 0, "Mouse and Tab edit completion never rewrite other rows");
                grid.CurrentCell = grid.Rows[0].Cells["CostPrice"];
                grid.BeginEdit(true);
                ((TextBox)grid.EditingControl).Text = "invalid";
                grid.CurrentCell = grid.Rows[1].Cells["CostPrice"];
                Check(Result(grid, 0, "MRP") == "", "Invalid leave clears only edited row");
                Check(Result(grid, 1, "MRP") == "1170", "Invalid leave preserves other rows");
                Check(grid.CurrentCell.RowIndex == 1, "Validation does not steal cell navigation");
                Check(grid.Rows[0].ErrorText != "", "Invalid leave reports row error");
            }
        }

        private static void TestKeyboardFlow()
        {
            using (MainForm form = new MainForm())
            {
                form.Show();
                form.Activate();
                Application.DoEvents();
                Check(Box(form, "Percentage5").Focused, "Startup focus on 5%");
                string[] names = new string[] { "5", "6", "7", "MRP" };
                string[] values = new string[] { "11", "30", "35", "110" };
                for (int i = 0; i < names.Length; i++)
                {
                    Check(Box(form, "Percentage" + names[i]).Focused, "Percentage focus order");
                    Box(form, "Percentage" + names[i]).Text = values[i];
                    PressCommand(Box(form, "Percentage" + names[i]), Keys.Enter);
                }

                DataGridView grid = (DataGridView)form.Controls.Find("Items", true)[0];
                Check(grid.ContainsFocus && grid.CurrentCell.RowIndex == 0
                    && grid.CurrentCell.ColumnIndex == 1, "MRP Enter focuses first cost price");
                Check(grid.IsCurrentCellInEditMode, "First cost price ready for typing");
                ((TextBox)grid.EditingControl).Text = "580";
                PressCommand(grid.EditingControl, Keys.Enter);
                Check(grid.CurrentCell.RowIndex == 1 && grid.CurrentCell.ColumnIndex == 1, "Enter advances row");
                Check(Convert.ToString(grid.Rows[0].Cells["CostPrice"].Value) == "580", "Enter commits cost");
                Check(Result(grid, 0, "5") == "645" && Result(grid, 0, "MRP") == "1650",
                    "Enter calculates added item without F2 or button");
                ((TextBox)grid.EditingControl).Text = "410";
                PressCommand(grid.EditingControl, Keys.F2);
                Check(Result(grid, 0, "MRP") == "1650", "F2 calculates first item");
                Check(Result(grid, 1, "MRP") == "1170", "F2 commits active edit and calculates second item");
                Box(form, "Percentage5").Focus();
                PressCommand(form, Keys.F2);
                Check(Result(grid, 0, "5") == "645", "F2 calculates from percentage field");
                Box(form, "Addition5").Focus();
                PressCommand(form, Keys.F2);
                Check(Result(grid, 0, "5") == "645", "F2 calculates from addition field");
                grid.CurrentCell = grid.Rows[1].Cells["CostPrice"];
                grid.Focus();
                System.Reflection.MethodInfo dialogKey = grid.GetType().GetMethod("ProcessDialogKey",
                    System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic);
                Check((bool)dialogKey.Invoke(grid, new object[] { Keys.Enter }), "Non-editing Enter handled");
                Check(grid.CurrentCell.RowIndex == 2, "Non-editing Enter advances to new row");
                ((TextBox)grid.EditingControl).Text = "590";
                System.Reflection.MethodInfo gridKey = grid.GetType().GetMethod("ProcessDataGridViewKey",
                    System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic);
                Check((bool)gridKey.Invoke(grid, new object[] { new KeyEventArgs(Keys.Enter) }), "Grid Enter handled");
                Check(grid.CurrentCell.RowIndex == 3, "Repeated Enter advances another row");
                Check(Result(grid, 2, "MRP") == "1680", "Enter calculates subsequent added item");
                ((TextBox)grid.EditingControl).Text = "475";
                PressCommand(grid, Keys.F2);
                Check(Result(grid, 2, "MRP") == "1680" && Result(grid, 3, "MRP") == "1355", "Keyboard-entered matrix");
                int otherResultChanges = 0;
                DataGridViewCellEventHandler observeOtherResults = delegate(object sender, DataGridViewCellEventArgs e)
                {
                    if (e.RowIndex > 0 && e.ColumnIndex >= 2)
                        otherResultChanges++;
                };
                grid.CellValueChanged += observeOtherResults;
                grid.CurrentCell = grid.Rows[0].Cells["CostPrice"];
                grid.BeginEdit(true);
                ((TextBox)grid.EditingControl).Text = "590";
                PressCommand(grid.EditingControl, Keys.Enter);
                Check(Result(grid, 0, "5") == "655" && Result(grid, 0, "MRP") == "1680",
                    "Enter recalculates modified item");
                Check(Result(grid, 1, "MRP") == "1170" && Result(grid, 3, "MRP") == "1355",
                    "Other item results remain calculated after advancing");
                Check(otherResultChanges == 0, "Editing and calculating one row never writes other result cells");
                grid.CellValueChanged -= observeOtherResults;
                ((TextBox)grid.EditingControl).Text = "invalid";
                PressCommand(grid.EditingControl, Keys.Enter);
                Check(grid.CurrentCell.RowIndex == 1, "Invalid Enter does not advance");
                Check(form.Controls.Find("Status", true)[0].Text.IndexOf("Item 2 cost price:") == 0,
                    "Automatic calculation reports invalid cost");
                Check(Result(grid, 1, "5") == "", "Invalid edited row remains blank");
                Check(Result(grid, 0, "MRP") == "1680" && Result(grid, 3, "MRP") == "1355",
                    "Invalid edited row preserves other results");
                grid.CurrentCell = grid.Rows[0].Cells["CostPrice"];
                grid.BeginEdit(true);
                ((TextBox)grid.EditingControl).Text = "580";
                PressCommand(grid.EditingControl, Keys.Enter);
                Check(Result(grid, 0, "MRP") == "1650", "Valid row calculates despite invalid cost in another row");
                ClearAndCheck(form, grid, names);
                Check(Box(form, "Percentage5").Focused, "Clear restores keyboard flow");
                Box(form, "Percentage5").Text = "11";
                Box(form, "Percentage5").Focus();
                PressCommand(form, Keys.F2);
                Check(form.Controls.Find("Status", true)[0].Text.IndexOf("Enter at least one") == 0,
                    "F2 preserves empty matrix validation");
            }
        }
    }
}
