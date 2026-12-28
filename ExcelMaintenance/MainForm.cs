using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Globalization;
using System.IO;
using System.Threading;
using System.Windows.Forms;

namespace ExcelMaintenance
{
    internal partial class MainForm : Form
    {
        private delegate OperationResult Operation();
        private WorkbookSnapshot snapshot;
        private bool busy;

        private sealed class OperationResult
        {
            internal readonly WorkbookSnapshot Snapshot;
            internal readonly string Message;

            internal OperationResult(WorkbookSnapshot snapshot, string message)
            {
                Snapshot = snapshot;
                Message = message;
            }
        }

        internal MainForm()
        {
            InitializeComponent();
            UpdateDestination();
        }

        private void BrowseClick(object sender, EventArgs e)
        {
            using (OpenFileDialog dialog = new OpenFileDialog())
            {
                dialog.Title = "Select the saved Busy entry workbook (close it in Excel first)";
                dialog.Filter = "Busy entry workbook (*.xlsx)|*.xlsx";
                dialog.CheckFileExists = true;
                if (snapshot != null)
                    dialog.InitialDirectory = Path.GetDirectoryName(snapshot.Path);
                if (dialog.ShowDialog(this) != DialogResult.OK)
                    return;
                string path = dialog.FileName;
                RunOperation(delegate
                {
                    WorkbookSnapshot inspected = new WorkbookService().Inspect(path);
                    return new OperationResult(inspected, null);
                });
            }
        }

        private void ModeChanged(object sender, EventArgs e)
        {
            if (!((RadioButton)sender).Checked)
                return;
            PopulateCounts();
            UpdateDestination();
        }

        private void PopulateCounts()
        {
            grid.Rows.Clear();
            if (snapshot == null)
                return;
            foreach (ItemTypeInfo type in snapshot.Data.Types)
            {
                string available = type.FirstAvailable > WorkbookLayout.MaximumSerial ? "Limit reached" :
                    type.FirstAvailable.ToString(CultureInfo.CurrentCulture);
                grid.Rows.Add(type.Name, type.Allocated, type.Occupied, type.Empty, type.TrailingEmpty,
                    available, newRadio.Checked ? type.Allocated : 0);
            }
            grid.Columns[6].HeaderText = newRadio.Checked ? "Slots in new file" : "Slots to add";
            summaryLabel.Text = snapshot.Data.Types.Count.ToString(CultureInfo.CurrentCulture) + " item types; " +
                snapshot.Data.Allocated.ToString("N0", CultureInfo.CurrentCulture) + " allocated slots. " +
                "Only the last column is editable.";
        }

        private void UpdateDestination()
        {
            repairButton.Enabled = snapshot != null && !busy;
            if (snapshot == null)
            {
                destinationLabel.Text = "Select a workbook to inspect its allocations.";
                runButton.Enabled = false;
                return;
            }
            try
            {
                destinationLabel.Text = "Output: " + (newRadio.Checked ? VersionedPath.Next(snapshot.Path) : snapshot.Path);
                runButton.Enabled = !busy;
            }
            catch (InvalidOperationException error)
            {
                destinationLabel.Text = error.Message;
                runButton.Enabled = false;
            }
            runButton.Text = newRadio.Checked ? "Generate new workbook" : "Extend workbook";
        }

        private void RunClick(object sender, EventArgs e)
        {
            try
            {
                if (!grid.EndEdit())
                    throw new InvalidOperationException("Finish editing the requested slot count before continuing.");
                List<int> counts = new List<int>();
                foreach (DataGridViewRow row in grid.Rows)
                {
                    int count;
                    if (!Int32.TryParse(Convert.ToString(row.Cells[6].Value, CultureInfo.CurrentCulture),
                        NumberStyles.Integer, CultureInfo.CurrentCulture, out count) || count < 0 || count > 99999)
                        throw new InvalidOperationException("Enter a whole slot count from 0 to 99,999 for " + row.Cells[0].Value + ".");
                    counts.Add(count);
                }
                bool continuation = newRadio.Checked;
                ChangePlan plan = new ChangePlan(snapshot.Data, counts, continuation);
                string output = continuation ? VersionedPath.Next(snapshot.Path) : snapshot.Path;
                if (continuation && File.Exists(output))
                    throw new IOException("The next version already exists. Select the current workbook instead:\r\n" + output);
                string confirmation = continuation ?
                    "Create " + plan.FinalCount.ToString("N0", CultureInfo.CurrentCulture) + " empty slots in:\r\n" + output +
                    "\r\n\r\nNumbering starts after each type's last occupied entry. Earlier gaps are never reused." +
                    "\r\n\r\nAfter generation, stop adding entries to the old workbook. Both files otherwise share unused numbers." :
                    "Add " + plan.RequestedCount.ToString("N0", CultureInfo.CurrentCulture) + " empty slots to:\r\n" + output +
                    "\r\n\r\nA backup of the current workbook will be retained.";
                confirmation += "\r\n\r\nSave and close this workbook in Excel before continuing.";
                if (MessageBox.Show(this, confirmation, "Confirm maintenance", MessageBoxButtons.OKCancel,
                    MessageBoxIcon.Warning, MessageBoxDefaultButton.Button2) != DialogResult.OK)
                    return;
                WorkbookSnapshot selected = snapshot;
                RunOperation(delegate
                {
                    MaintenanceResult result = new WorkbookService().Apply(selected, counts, continuation);
                    string message = "Workbook saved and verified:\r\n" + result.Snapshot.Path;
                    if (result.BackupPath != null)
                        message += "\r\n\r\nOriginal backup:\r\n" + result.BackupPath;
                    if (continuation)
                        message += "\r\n\r\nUse this new workbook for future entries; retire the previous workbook.";
                    return new OperationResult(result.Snapshot, message);
                });
            }
            catch (Exception error)
            {
                ShowError(error);
            }
        }

        private void RepairClick(object sender, EventArgs e)
        {
            string confirmation = "Repair Barcode and PasteInBusy formulas in:\r\n" + snapshot.Path +
                "\r\n\r\nItem entries, serial numbers, and allocated slots will not be changed." +
                "\r\nA backup of the current workbook will be retained." +
                "\r\n\r\nSave and close this workbook in Excel before continuing.";
            if (MessageBox.Show(this, confirmation, "Confirm Excel repair", MessageBoxButtons.OKCancel,
                MessageBoxIcon.Warning, MessageBoxDefaultButton.Button2) != DialogResult.OK)
                return;
            WorkbookSnapshot selected = snapshot;
            RunOperation(delegate
            {
                MaintenanceResult result = new WorkbookService().Repair(selected);
                return new OperationResult(result.Snapshot, "Workbook repaired, saved, and verified:\r\n" +
                    result.Snapshot.Path + "\r\n\r\nOriginal backup:\r\n" + result.BackupPath);
            });
        }

        private void RunOperation(Operation operation)
        {
            busy = true;
            browseButton.Enabled = false;
            extendRadio.Enabled = false;
            newRadio.Enabled = false;
            grid.Enabled = false;
            runButton.Enabled = false;
            repairButton.Enabled = false;
            UseWaitCursor = true;
            statusLabel.Text = "Working on a temporary copy. Please wait...";
            Thread worker = new Thread(new ThreadStart(delegate
            {
                OperationResult result = null;
                Exception failure = null;
                try
                {
                    result = operation();
                }
                catch (Exception error)
                {
                    failure = error;
                }
                BeginInvoke(new MethodInvoker(delegate
                {
                    busy = false;
                    browseButton.Enabled = true;
                    extendRadio.Enabled = true;
                    newRadio.Enabled = true;
                    grid.Enabled = true;
                    UseWaitCursor = false;
                    if (failure != null)
                    {
                        statusLabel.Text = "Operation failed. Review the error before retrying.";
                        ShowError(failure);
                    }
                    else
                    {
                        snapshot = result.Snapshot;
                        pathBox.Text = snapshot.Path;
                        PopulateCounts();
                        statusLabel.Text = "Workbook verified. " + snapshot.LastWriteUtc.ToLocalTime().ToString(CultureInfo.CurrentCulture);
                        if (result.Message != null)
                            MessageBox.Show(this, result.Message, "Maintenance complete",
                                MessageBoxButtons.OK, MessageBoxIcon.Information);
                    }
                    UpdateDestination();
                }));
            }));
            worker.SetApartmentState(ApartmentState.STA);
            worker.IsBackground = true;
            worker.Start();
        }

        private void GridDataError(object sender, DataGridViewDataErrorEventArgs e)
        {
            e.ThrowException = false;
            MessageBox.Show(this, "Enter a whole slot count from 0 to 99,999.", "Invalid slot count",
                MessageBoxButtons.OK, MessageBoxIcon.Warning);
        }

        private void ClosingForm(object sender, FormClosingEventArgs e)
        {
            if (busy)
            {
                e.Cancel = true;
                MessageBox.Show(this, "Wait for workbook maintenance to finish before closing.", "Maintenance in progress",
                    MessageBoxButtons.OK, MessageBoxIcon.Information);
            }
        }

        private void ShowError(Exception error)
        {
            Trace.TraceError(error.ToString());
            MessageBox.Show(this, error.Message + "\r\n\r\nNo success has been reported. Check the selected file and retry.",
                "Workbook maintenance failed", MessageBoxButtons.OK, MessageBoxIcon.Error);
        }
    }
}
