using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Reflection;
using System.Threading;
using System.Windows.Forms;

namespace ExcelMaintenance.Tests
{
    internal static class TestRunner
    {
        private delegate void Test();
        private static int passed;

        [STAThread]
        private static int Main(string[] args)
        {
            try
            {
                Run("Capacity and trailing-only allocation", Capacity);
                Run("Input occupancy including zero and formulas", Occupancy);
                Run("Serial limits and invalid requests", Limits);
                Run("Version naming", Naming);
                Run("Fixed password configuration", FixedPasswordConfiguration);
                Run("Standard WinForms construction and mode defaults", FormSmoke);
                if (args.Length != 0 && args[0] == "--integration")
                {
                    Run("Excel maintenance and safe-save integration", Integration);
                    if (args.Length > 1)
                        Sample(args[1]);
                }
                Console.WriteLine("PASS: " + passed.ToString(CultureInfo.InvariantCulture) + " test groups.");
                return 0;
            }
            catch (Exception error)
            {
                Console.Error.WriteLine(error);
                return 1;
            }
        }

        private static void Run(string name, Test test)
        {
            test();
            passed++;
            Console.WriteLine("PASS: " + name);
        }

        private static void Equal(object expected, object actual, string message)
        {
            if (!Object.Equals(expected, actual))
                throw new Exception(message + ": expected " + expected + ", got " + actual);
        }

        private static void Assert(bool condition, string message)
        {
            if (!condition)
                throw new Exception(message);
        }

        private static void Throws<T>(Test test) where T : Exception
        {
            try
            {
                test();
            }
            catch (Exception error)
            {
                if (error is T)
                    return;
                throw new Exception("Expected " + typeof(T).Name + ", got " + error.GetType().Name, error);
            }
            throw new Exception("Expected " + typeof(T).Name + " but the operation succeeded.");
        }

        private static ItemRow Row(long serial, object value)
        {
            object[] values = new object[7];
            object[] formulas = new object[7];
            values[0] = value;
            formulas[0] = value;
            return new ItemRow(serial, values, formulas);
        }

        private static void Capacity()
        {
            ItemTypeInfo type = new ItemTypeInfo("TEST", 2);
            type.Rows.Add(Row(10, "used"));
            type.Rows.Add(Row(11, null));
            type.Rows.Add(Row(12, "later used"));
            type.Rows.Add(Row(13, null));
            type.Rows.Add(Row(14, null));
            Equal(5, type.Allocated, "Allocated");
            Equal(2, type.Occupied, "Occupied");
            Equal(3, type.Empty, "Total empty");
            Equal(2, type.TrailingEmpty, "Trailing empty");
            Equal(13L, type.FirstAvailable, "Do not reuse the intermediate gap");
            long[] continuation = type.Allocate(5, true);
            long[] extension = type.Allocate(2, false);
            for (int i = 0; i < continuation.Length; i++)
                Equal(13L + i, continuation[i], "Consecutive continuation serial");
            Equal(15L, extension[0], "Extension is after the allocated range");
            Equal(16L, extension[1], "Second extension serial");
            type.Rows[4] = Row(14, "last is occupied");
            Equal(15L, type.FirstAvailable, "No reuse of any earlier hole");
            Equal(0, type.TrailingEmpty, "Full tail");
            ItemTypeInfo empty = new ItemTypeInfo("EMPTY", 7);
            empty.Rows.Add(Row(25, null));
            empty.Rows.Add(Row(26, null));
            Equal(25L, empty.Allocate(1, true)[0], "All-empty type retains its start");
            WorkbookData data = new WorkbookData();
            data.Types.Add(type);
            data.Types.Add(empty);
            ChangePlan plan = new ChangePlan(data, new int[] { 0, 3 }, true);
            Equal(3, plan.FinalCount, "Omit a type in continuation");
        }

        private static void Occupancy()
        {
            Assert(!Row(1, null).IsOccupied, "Null is empty");
            Assert(!Row(1, " \t ").IsOccupied, "Whitespace is empty");
            Assert(Row(1, 0.0).IsOccupied, "Zero is occupied");
            ItemRow formula = Row(1, "");
            formula.Formulas[0] = "=\"\"";
            Assert(formula.IsOccupied, "A formula returning blank is occupied");
            ItemRow partial = Row(1, null);
            partial.Values[6] = 3.0;
            Assert(partial.IsOccupied, "Partial rows are occupied");
        }

        private static void Limits()
        {
            ItemTypeInfo last = new ItemTypeInfo("LAST", 2);
            last.Rows.Add(Row(99999, null));
            Equal(99999L, last.Allocate(1, true)[0], "Five-digit available serial");
            Equal(100000L, last.Allocate(2, true)[1], "Continuation crosses to six digits");
            Equal(100000L, last.Allocate(1, false)[0], "Extension crosses to six digits");
            Throws<InvalidOperationException>(delegate { last.Allocate(-1, true); });
            Throws<InvalidOperationException>(delegate { last.Allocate(100000, true); });
            ItemTypeInfo maximum = new ItemTypeInfo("MAXIMUM", 2);
            maximum.Rows.Add(Row(WorkbookLayout.MaximumSerial, null));
            Equal(WorkbookLayout.MaximumSerial, maximum.Allocate(1, true)[0], "Last precisely supported Excel serial");
            Throws<InvalidOperationException>(delegate { maximum.Allocate(2, true); });
            Throws<InvalidOperationException>(delegate { maximum.Allocate(1, false); });
            maximum.Rows[0] = Row(WorkbookLayout.MaximumSerial, "used");
            Equal(WorkbookLayout.MaximumSerial + 1, maximum.FirstAvailable, "Exhaustion does not overflow");
            WorkbookData data = new WorkbookData();
            data.Types.Add(last);
            Throws<InvalidOperationException>(delegate { new ChangePlan(data, new int[] { 0 }, true); });
            Throws<InvalidOperationException>(delegate { new ChangePlan(data, new int[0], false); });
            CultureInfo old = Thread.CurrentThread.CurrentCulture;
            try
            {
                Thread.CurrentThread.CurrentCulture = CultureInfo.GetCultureInfo("ar-SA");
                Equal("name.v10.xlsx", Path.GetFileName(VersionedPath.Next(Path.Combine(Path.GetTempPath(), "name.v9.xlsx"))),
                    "Version digits are invariant");
            }
            finally
            {
                Thread.CurrentThread.CurrentCulture = old;
            }
        }

        private static void Naming()
        {
            Equal("old sheet.v1.xlsx", Path.GetFileName(VersionedPath.Next("old sheet.xlsx")), "First version");
            Equal("old sheet.v3.xlsx", Path.GetFileName(VersionedPath.Next("old sheet.v2.xlsx")), "Dot version");
            Equal("old sheet v10.xlsx", Path.GetFileName(VersionedPath.Next("old sheet v9.xlsx")), "Space version");
            Equal("old.V2.xlsx", Path.GetFileName(VersionedPath.Next("old.V1.xlsx")), "Preserve case");
            Throws<InvalidOperationException>(delegate { VersionedPath.Next("old.v2147483647.xlsx"); });
        }

        private static void FormSmoke()
        {
            using (MainForm form = new MainForm())
            {
                form.CreateControl();
                Equal("VTExcelMaintainance", typeof(MainForm).Assembly.GetName().Name, "Renamed executable assembly");
                Equal("VTExcelMaintainance - Busy Entry", form.Text, "Renamed application window");
                PictureBox logo = (PictureBox)form.Controls.Find("brandingLogo", true)[0];
                Assert(logo.Image != null && logo.Image.Width == 256 && logo.Image.Height == 256,
                    "VT logo loads from the executable's embedded resources");
                using (System.Drawing.Icon executableIcon = System.Drawing.Icon.ExtractAssociatedIcon(typeof(MainForm).Assembly.Location))
                using (System.Drawing.Bitmap expectedIcon = new System.Drawing.Bitmap(form.Icon.ToBitmap(), 32, 32))
                using (System.Drawing.Bitmap actualIcon = new System.Drawing.Bitmap(executableIcon.ToBitmap(), 32, 32))
                {
                    for (int y = 0; y < 32; y++)
                        for (int x = 0; x < 32; x++)
                            Equal(expectedIcon.GetPixel(x, y), actualIcon.GetPixel(x, y),
                                "Window and executable use the same VT icon");
                }
                Button repair = (Button)form.Controls.Find("repairButton", true)[0];
                Assert(!repair.Enabled, "Repair requires an inspected workbook");
                FieldInfo snapshotField = typeof(MainForm).GetField("snapshot", BindingFlags.Instance | BindingFlags.NonPublic);
                WorkbookData data = new WorkbookData();
                ItemTypeInfo type = new ItemTypeInfo("TEST", 2);
                type.Rows.Add(Row(1, "used"));
                type.Rows.Add(Row(2, null));
                data.Types.Add(type);
                string path = Path.GetTempFileName();
                try
                {
                    snapshotField.SetValue(form, new WorkbookSnapshot(path, data));
                    typeof(MainForm).GetMethod("PopulateCounts", BindingFlags.Instance | BindingFlags.NonPublic).Invoke(form, null);
                    typeof(MainForm).GetMethod("UpdateDestination", BindingFlags.Instance | BindingFlags.NonPublic).Invoke(form, null);
                    Assert(repair.Enabled, "Repair enabled after inspection without any slot request");
                    DataGridView grid = (DataGridView)form.Controls.Find("allocationGrid", true)[0];
                    Equal(2, grid.Rows[0].Cells[1].Value, "UI allocated count");
                    Equal(0, grid.Rows[0].Cells[6].Value, "Extension default");
                    RadioButton radio = (RadioButton)typeof(MainForm).GetField("newRadio",
                        BindingFlags.Instance | BindingFlags.NonPublic).GetValue(form);
                    radio.Checked = true;
                    Assert(repair.Enabled, "Repair remains available in new-workbook mode");
                    Equal(2, grid.Rows[0].Cells[6].Value, "Continuation defaults to allocated count");
                    Equal(0, form.Controls.Find("passwordBox", true).Length, "No password entry control");
                    Equal(DataGridViewColumnSortMode.NotSortable, grid.Columns[0].SortMode, "Counts cannot detach from type order");
                    type.Rows[1] = Row(100000, "used");
                    typeof(MainForm).GetMethod("PopulateCounts", BindingFlags.Instance | BindingFlags.NonPublic).Invoke(form, null);
                    Equal(100001L.ToString(CultureInfo.CurrentCulture), grid.Rows[0].Cells[5].Value,
                        "UI displays the next serial beyond five digits");
                }
                finally
                {
                    File.Delete(path);
                }
            }
        }

        private static void Integration()
        {
            string directory = Path.Combine(Path.GetTempPath(), "ExcelMaintenanceTests-" + Guid.NewGuid().ToString("N"));
            Directory.CreateDirectory(directory);
            try
            {
                string path = Path.Combine(directory, "Fixture.xlsx");
                string password = Guid.NewGuid().ToString("N");
                CreateFixture(path, password);
                byte[] original = File.ReadAllBytes(path);
                WorkbookService service = new WorkbookService();
                VerifyRepair(service, directory);
                VerifyFixedPassword(service, directory);
                VerifyRollback(service, path, directory, password);
                VerifyContinuationRepair(service, path, directory, password);
                VerifySerialGrowth(service, directory, password);
                WorkbookSnapshot snapshot = service.Inspect(path);
                Equal(7, snapshot.Data.Allocated, "Fixture total");
                Equal(2, snapshot.Data.Types[0].Occupied, "Blank-returning formula counts as occupied");
                Equal(13L, snapshot.Data.Types[0].FirstAvailable, "Ignore earlier unused serial 11");
                Equal(1, snapshot.Data.Types[0].TrailingEmpty, "Fixture trailing availability");
                Equal(1, snapshot.Data.Types[1].Occupied, "Zero stock reserves the slot");
                SameBytes(original, File.ReadAllBytes(path), "Inspection never changes the source");
                using (FileStream held = new FileStream(path, FileMode.Open, FileAccess.ReadWrite, FileShare.None))
                    Throws<IOException>(delegate { service.Inspect(path); });
                File.SetLastWriteTimeUtc(path, snapshot.LastWriteUtc.AddSeconds(5));
                Throws<IOException>(delegate { service.Apply(snapshot, new int[] { 1, 0, 0 }, false, password); });
                File.SetLastWriteTimeUtc(path, snapshot.LastWriteUtc);
                Throws<InvalidOperationException>(delegate { service.Apply(snapshot, new int[] { 1, 0, 0 }, false, password + "wrong"); });
                SameBytes(original, File.ReadAllBytes(path), "Wrong password leaves source intact");
                Equal(0, Directory.GetFiles(directory, ".maintenance-*.xlsx").Length, "Failure temporary copies removed");
                MaintenanceResult extended = service.Apply(snapshot, new int[] { 2, 1, 1 }, false, password);
                Equal(11, extended.Snapshot.Data.Allocated, "Extended total");
                Equal(6, extended.Snapshot.Data.Types[0].Allocated, "First type extended");
                Equal(14L, extended.Snapshot.Data.Types[0].Rows[4].Serial, "Extension starts beyond existing allocation");
                Equal(30L, extended.Snapshot.Data.Types[1].Rows[0].Serial, "Later type identifier retained");
                Equal(50L, extended.Snapshot.Data.Types[2].Rows[0].Serial, "Last type identifier retained");
                Assert(File.Exists(extended.BackupPath), "Backup exists");
                SameBytes(original, File.ReadAllBytes(extended.BackupPath), "Backup exactly matches the old file");
                using (ExcelSession excel = new ExcelSession())
                {
                    excel.Open(path);
                    object items = excel.Sheet(0);
                    Equal(excel.Get(excel.Range(items, "A5:I5"), "RowHeight"),
                        excel.Get(excel.Range(items, "A6:I7"), "RowHeight"), "Inserted row height matches its template");
                    Equal("0.00", excel.Get(excel.Range(items, "D6"), "NumberFormat"), "Inserted price format");
                    Equal(false, excel.Get(items, "ProtectContents"), "ITEMS stays editable");
                    Equal(true, excel.Get(excel.Sheet(1), "ProtectContents"), "Barcode protected");
                    Equal(true, excel.Get(excel.Get(excel.Sheet(1), "Protection"), "AllowFiltering"), "Protection permissions preserved");
                    Equal("ALPHA00014", excel.Get(excel.Range(excel.Sheet(1), "G6"), "Value2"), "New barcode result");
                    Equal("BETA00030", excel.Get(excel.Range(excel.Sheet(1), "G8"), "Value2"), "Shifted barcode reference");
                    Equal("Item Name", excel.Get(excel.Range(excel.Sheet(1), "A1"), "Value2"), "Barcode header repaired");
                    Equal("Item Name", excel.Get(excel.Range(excel.Sheet(2), "A1"), "Value2"), "Busy header repaired");
                    Equal("ALPHA00011", excel.Get(excel.Range(excel.Sheet(1), "G3"), "Value2"), "Incorrect existing alias repaired");
                    Equal("ALPHA00011", excel.Get(excel.Range(excel.Sheet(1), "A3"), "Value2"), "Existing cross-row formula repaired");
                    Equal("ALPHA00012", excel.Get(excel.Range(excel.Sheet(1), "A4"), "Value2"), "Existing formula error repaired");
                    Equal("GAMMA00051", excel.Get(excel.Range(excel.Sheet(2), "A12"), "Value2"), "Missing Busy formula regenerated");
                    Equal(null, excel.Get(excel.Range(excel.Sheet(1), "A16"), "Value2"), "Stale Barcode row removed");
                    Equal(null, excel.Get(excel.Range(excel.Sheet(2), "D24"), "Value2"), "Stale Busy error removed");
                }
                byte[] beforeNew = File.ReadAllBytes(path);
                MaintenanceResult generated = service.Apply(extended.Snapshot, new int[] { 3, 0, 2 }, true, password);
                Equal("Fixture.v1.xlsx", Path.GetFileName(generated.Snapshot.Path), "Continuation filename");
                Equal(2, generated.Snapshot.Data.Types.Count, "Zero-count type omitted");
                Equal(5, generated.Snapshot.Data.Allocated, "Continuation count");
                Equal(13L, generated.Snapshot.Data.Types[0].Rows[0].Serial, "Continuation ignores earlier hole");
                Equal(15L, generated.Snapshot.Data.Types[0].Rows[2].Serial, "Continuation consecutive numbering");
                Equal(51L, generated.Snapshot.Data.Types[1].Rows[0].Serial, "Full type starts after last used");
                foreach (ItemTypeInfo type in generated.Snapshot.Data.Types)
                    Equal(0, type.Occupied, "Continuation contains no old data");
                using (ExcelSession excel = new ExcelSession())
                {
                    excel.Open(generated.Snapshot.Path);
                    Equal(-4105, Convert.ToInt32(excel.Get(excel.Application, "Calculation"), CultureInfo.InvariantCulture),
                        "Generated workbook retains automatic calculation");
                    excel.Set(excel.Range(excel.Sheet(0), "B2"), "Value2", "Calculation probe");
                    Equal("Calculation probe", excel.Get(excel.Range(excel.Sheet(1), "H2"), "Value2"),
                        "Excel output updates immediately when the user enters an item");
                    Equal("ALPHA00013 CALCULATION PROBE", excel.Get(excel.Range(excel.Sheet(2), "A2"), "Value2"),
                        "Rebuilt Busy formula follows the corrected Barcode sheet");
                }
                SameBytes(beforeNew, File.ReadAllBytes(path), "Continuation leaves source unchanged");
                Throws<IOException>(delegate { service.Apply(extended.Snapshot, new int[] { 3, 0, 2 }, true, password); });
                MaintenanceResult next = service.Apply(generated.Snapshot, new int[] { 1, 1 }, true, password);
                Equal("Fixture.v2.xlsx", Path.GetFileName(next.Snapshot.Path), "Second version increments");
                Equal(13L, next.Snapshot.Data.Types[0].Rows[0].Serial, "All-empty continuation retains start");
                using (ExcelSession excel = new ExcelSession())
                {
                    excel.Open(next.Snapshot.Path);
                    excel.Call(excel.Sheet(0), "Protect", password);
                    excel.Call(excel.Workbook, "Save");
                }
                WorkbookSnapshot locked = service.Inspect(next.Snapshot.Path);
                MaintenanceResult lockedExtended = service.Apply(locked, new int[] { 1, 0 }, false, password);
                using (ExcelSession excel = new ExcelSession())
                {
                    excel.Open(lockedExtended.Snapshot.Path);
                    Equal(true, excel.Get(excel.Sheet(0), "ProtectContents"), "Protected ITEMS stays protected");
                }
                Equal(0, Directory.GetFiles(directory, ".maintenance-*.xlsx").Length, "Success temporary copies removed");
                Console.WriteLine("  Verified derived-sheet repair, real Excel saves, protection, backups, locks, and version collision.");
            }
            finally
            {
                foreach (string file in Directory.GetFiles(directory))
                    File.Delete(file);
                string backups = Path.Combine(directory, "ExcelMaintenanceBackups");
                if (Directory.Exists(backups))
                {
                    foreach (string file in Directory.GetFiles(backups))
                        File.Delete(file);
                    Directory.Delete(backups);
                }
                Directory.Delete(directory);
            }
        }
        private static void CreateFixture(string path, string password)
        {
            CreateFixture(path, password, new long[] { 10, 11, 12, 13, 30, 31, 50 }, "GAMMA");
        }

        private static void VerifyRepair(WorkbookService service, string directory)
        {
            string path = Path.Combine(directory, "Repair.xlsx");
            string password = MaintenanceSettings.ReadPassword();
            CreateFixture(path, password, new long[] { 10, 11, 12, 13, 30, 31, 100000 }, "SAREE");
            Array originalInputs;
            using (ExcelSession excel = new ExcelSession())
            {
                excel.Open(path);
                excel.Call(excel.Sheet(0), "Protect", Guid.NewGuid().ToString("N"));
                excel.Call(excel.Workbook, "Save");
                originalInputs = (Array)excel.Get(excel.Range(excel.Sheet(0), "A2:I8"), "FormulaR1C1");
            }
            WorkbookSnapshot snapshot = service.Inspect(path);
            byte[] original = File.ReadAllBytes(path);
            using (FileStream held = new FileStream(path, FileMode.Open, FileAccess.ReadWrite, FileShare.None))
                Throws<IOException>(delegate { service.Repair(snapshot); });
            File.SetLastWriteTimeUtc(path, snapshot.LastWriteUtc.AddSeconds(5));
            Throws<IOException>(delegate { service.Repair(snapshot); });
            File.SetLastWriteTimeUtc(path, snapshot.LastWriteUtc);
            File.SetAttributes(path, File.GetAttributes(path) | FileAttributes.ReadOnly);
            try
            {
                Throws<IOException>(delegate { service.Repair(snapshot); });
            }
            finally
            {
                File.SetAttributes(path, File.GetAttributes(path) & ~FileAttributes.ReadOnly);
            }
            SameBytes(original, File.ReadAllBytes(path), "Rejected repair leaves the workbook unchanged");
            MaintenanceResult repaired = service.Repair(snapshot);
            Equal(snapshot.Path, repaired.Snapshot.Path, "Repair updates the selected workbook, not a new version");
            Equal(7, repaired.Snapshot.Data.Allocated, "Repair does not add or remove slots");
            SameBytes(original, File.ReadAllBytes(repaired.BackupPath), "Repair retains an exact original backup");
            for (int i = 0; i < snapshot.Data.Types.Count; i++)
            {
                Equal(snapshot.Data.Types[i].Allocated, repaired.Snapshot.Data.Types[i].Allocated, "Repair preserves per-type allocations");
                Equal(snapshot.Data.Types[i].FirstAvailable, repaired.Snapshot.Data.Types[i].FirstAvailable, "Repair preserves continuation numbering");
            }
            using (ExcelSession excel = new ExcelSession())
            {
                excel.Open(path);
                Array repairedInputs = (Array)excel.Get(excel.Range(excel.Sheet(0), "A2:I8"), "FormulaR1C1");
                for (int row = 1; row <= 7; row++)
                    for (int column = 1; column <= 9; column++)
                        Equal(originalInputs.GetValue(row, column), repairedInputs.GetValue(row, column), "Repair leaves ITEMS untouched");
                Equal(true, excel.Get(excel.Sheet(0), "ProtectContents"), "ITEMS stays protected without unlocking it");
                Equal(true, excel.Get(excel.Sheet(1), "ProtectContents"), "Repaired Barcode is protected");
                Equal(true, excel.Get(excel.Sheet(2), "ProtectContents"), "Repaired Busy sheet is protected");
                Equal(true, excel.Get(excel.Get(excel.Sheet(1), "Protection"), "AllowFiltering"), "Repair preserves protection permissions");
                Equal("ALPHA00012", excel.Get(excel.Range(excel.Sheet(1), "A4"), "Value2"), "Repair fixes existing formula errors");
                Equal("SAREE100000", excel.Get(excel.Range(excel.Sheet(1), "G8"), "Value2"), "Repair supports expanded SAREE numbering");
                Equal("SAREE100000", excel.Get(excel.Range(excel.Sheet(2), "B8"), "Value2"), "Repair updates Busy aliases");
                Equal("Item Name", excel.Get(excel.Range(excel.Sheet(1), "A1"), "Value2"), "Repair restores output headers");
                Equal("Item Name", excel.Get(excel.Range(excel.Sheet(2), "A1"), "Value2"), "Repair restores Busy headers");
                Equal(null, excel.Get(excel.Range(excel.Sheet(1), "A12"), "Value2"), "Repair removes stale output rows");
                Equal(null, excel.Get(excel.Range(excel.Sheet(2), "D20"), "Value2"), "Repair removes stale output errors");
            }
            string wrong = Path.Combine(directory, "RepairWrongPassword.xlsx");
            CreateFixture(wrong, Guid.NewGuid().ToString("N"));
            WorkbookSnapshot wrongSnapshot = service.Inspect(wrong);
            byte[] wrongOriginal = File.ReadAllBytes(wrong);
            Throws<InvalidOperationException>(delegate { service.Repair(wrongSnapshot); });
            SameBytes(wrongOriginal, File.ReadAllBytes(wrong), "Failed repair preserves the original");
            Equal(0, Directory.GetFiles(directory, ".maintenance-*.xlsx").Length, "Repair cleans up temporary copies");
            Console.WriteLine("  Verified standalone Excel repair, unchanged ITEMS/allocations, fixed password, protection, backup, and failure safety.");
        }

        private static void FixedPasswordConfiguration()
        {
            string path = Path.Combine(Path.GetTempPath(), "ExcelMaintenanceConfig-" + Guid.NewGuid().ToString("N") + ".config");
            try
            {
                Throws<FileNotFoundException>(delegate { MaintenanceSettings.ReadPassword(path); });
                File.WriteAllText(path, "<configuration><appSettings /></configuration>");
                Throws<System.Configuration.ConfigurationErrorsException>(delegate { MaintenanceSettings.ReadPassword(path); });
                File.WriteAllText(path, "<configuration><appSettings><add key=\"SheetPassword\" value=\"\" /></appSettings></configuration>");
                Throws<System.Configuration.ConfigurationErrorsException>(delegate { MaintenanceSettings.ReadPassword(path); });
                string password = Guid.NewGuid().ToString("N");
                File.WriteAllText(path, "<configuration><appSettings><add key=\"SheetPassword\" value=\"" +
                    password + "\" /></appSettings></configuration>");
                Equal(password, MaintenanceSettings.ReadPassword(path), "Configured fixed password is used unchanged");
            }
            finally
            {
                if (File.Exists(path))
                    File.Delete(path);
            }
        }

        private static void VerifyFixedPassword(WorkbookService service, string directory)
        {
            string path = Path.Combine(directory, "FixedPassword.xlsx");
            string password = MaintenanceSettings.ReadPassword();
            CreateFixture(path, password);
            WorkbookSnapshot snapshot = service.Inspect(path);
            MaintenanceResult extended = service.Apply(snapshot, new int[] { 1, 0, 0 }, false);
            Equal(8, extended.Snapshot.Data.Allocated, "Extension uses the configured password without an argument");
            MaintenanceResult generated = service.Apply(extended.Snapshot, new int[] { 1, 1, 1 }, true);
            using (ExcelSession excel = new ExcelSession())
            {
                excel.Open(generated.Snapshot.Path);
                for (int i = 1; i < 3; i++)
                {
                    object sheet = excel.Sheet(i);
                    Equal(true, excel.Get(sheet, "ProtectContents"), "Output remains protected with fixed password");
                    excel.Call(sheet, "Unprotect", password);
                    Equal(false, excel.Get(sheet, "ProtectContents"), "Configured password restores access through Excel");
                }
            }
        }

        private static void CreateFixture(string path, string password, long[] serials, string lastType)
        {
            using (ExcelSession excel = new ExcelSession())
            {
                excel.Set(excel.Application, "SheetsInNewWorkbook", 3);
                object book = excel.Call(excel.Get(excel.Application, "Workbooks"), "Add");
                object sheets = excel.Get(book, "Worksheets");
                for (int s = 0; s < 3; s++)
                {
                    object sheet = excel.Get(sheets, "Item", s + 1);
                    excel.Set(sheet, "Name", WorkbookLayout.SheetNames[s]);
                    string[] names = WorkbookLayout.Headers[s];
                    object[,] headers = new object[1, names.Length];
                    for (int c = 0; c < names.Length; c++)
                        headers[0, c] = names[c];
                    excel.Set(excel.Range(sheet, WorkbookLayout.Address(1, 1, names.Length)), "Value2", headers);
                    excel.Set(excel.Range(sheet, WorkbookLayout.Address(2, 8, names.Length)), "RowHeight", 22.0);
                    if (s == 0)
                    {
                        object[,] values = new object[7, 9];
                        for (int r = 0; r < 7; r++)
                        {
                            values[r, 0] = (double)serials[r];
                            values[r, 8] = r < 4 ? "ALPHA" : (r < 6 ? "BETA" : lastType);
                        }
                        values[0, 1] = "First item";
                        values[0, 2] = "Company";
                        values[0, 3] = 12.5;
                        values[0, 4] = 15.0;
                        values[0, 5] = 18.0;
                        values[0, 6] = 20.0;
                        values[0, 7] = 2.0;
                        values[4, 7] = 0.0;
                        values[6, 1] = "Last item";
                        excel.Set(excel.Range(sheet, "A2:I8"), "Value2", values);
                        excel.Set(excel.Range(sheet, "H4"), "FormulaR1C1", "=\"\"");
                        excel.Set(excel.Range(sheet, "D2:G8"), "NumberFormat", "0.00");
                    }
                    else
                    {
                        string[] template = WorkbookLayout.OutputFormulas[s - 1];
                        object[,] formulas = new object[7, template.Length];
                        for (int r = 0; r < 7; r++)
                            for (int c = 0; c < template.Length; c++)
                                formulas[r, c] = template[c];
                        excel.Set(excel.Range(sheet, WorkbookLayout.Address(2, 8, template.Length)), "FormulaR1C1", formulas);
                        excel.Call(sheet, "Protect", password, true, true, true, false,
                            false, false, false, false, false, false, false, false, false, true, false);
                    }
                }
                object barcode = excel.Get(sheets, "Item", 2);
                excel.Call(barcode, "Unprotect", password);
                excel.Set(excel.Range(barcode, "A1"), "Value2", "Incorrect header");
                excel.Set(excel.Range(barcode, "A3"), "FormulaR1C1", "=ITEMS!R[1]C[2]");
                excel.Set(excel.Range(barcode, "A4"), "FormulaR1C1", "=#REF!");
                excel.Set(excel.Range(barcode, "G3"), "Value2", "Incorrect alias");
                excel.Set(excel.Range(barcode, "A12"), "Value2", "Stale output");
                excel.Call(barcode, "Protect", password, true, true, true, false,
                    false, false, false, false, false, false, false, false, false, true, false);
                object busy = excel.Get(sheets, "Item", 3);
                excel.Call(busy, "Unprotect", password);
                excel.Call(excel.Range(busy, "A1"), "ClearContents");
                excel.Call(excel.Range(busy, "A8"), "ClearContents");
                excel.Set(excel.Range(busy, "D20"), "FormulaR1C1", "=#REF!");
                excel.Call(busy, "Protect", password);
                excel.Call(excel.Application, "CalculateFull");
                excel.Call(book, "SaveAs", path, 51);
                excel.Call(book, "Close", false);
            }
        }

        private static void VerifyRollback(WorkbookService service, string fixture, string directory, string password)
        {
            string path = Path.Combine(directory, "ReferenceChange.xlsx");
            File.Copy(fixture, path);
            using (ExcelSession excel = new ExcelSession())
            {
                excel.Open(path);
                excel.Set(excel.Range(excel.Sheet(0), "B2"), "FormulaR1C1", "=R[4]C");
                excel.Call(excel.Application, "CalculateFull");
                excel.Call(excel.Workbook, "Save");
            }
            WorkbookSnapshot snapshot = service.Inspect(path);
            byte[] original = File.ReadAllBytes(path);
            Throws<InvalidOperationException>(delegate { service.Apply(snapshot, new int[] { 1, 0, 0 }, false, password); });
            SameBytes(original, File.ReadAllBytes(path), "Post-edit validation failure leaves source intact");
            Equal(0, Directory.GetFiles(directory, ".maintenance-*.xlsx").Length, "Post-edit failure copy removed");
        }

        private static void VerifyContinuationRepair(WorkbookService service, string fixture, string directory, string password)
        {
            string path = Path.Combine(directory, "DamagedContinuation.xlsx");
            File.Copy(fixture, path);
            byte[] original = File.ReadAllBytes(path);
            WorkbookSnapshot snapshot = service.Inspect(path);
            MaintenanceResult generated = service.Apply(snapshot, new int[] { 1, 1, 1 }, true, password);
            Equal(3, generated.Snapshot.Data.Allocated, "Continuation directly from damaged outputs");
            Equal(13L, generated.Snapshot.Data.Types[0].Rows[0].Serial, "Damaged outputs do not affect numbering");
            using (ExcelSession excel = new ExcelSession())
            {
                excel.Open(generated.Snapshot.Path);
                Equal("Item Name", excel.Get(excel.Range(excel.Sheet(1), "A1"), "Value2"), "New Barcode header repaired");
                Equal("Item Name", excel.Get(excel.Range(excel.Sheet(2), "A1"), "Value2"), "New Busy header repaired");
                Equal("ALPHA00013", excel.Get(excel.Range(excel.Sheet(1), "A2"), "Value2"), "New Barcode formula repaired");
                Equal("GAMMA00051", excel.Get(excel.Range(excel.Sheet(2), "A4"), "Value2"), "New Busy formula repaired");
                Equal(null, excel.Get(excel.Range(excel.Sheet(1), "A8"), "Value2"), "New Barcode stale row removed");
                Equal(null, excel.Get(excel.Range(excel.Sheet(2), "D16"), "Value2"), "New Busy stale error removed");
            }
            SameBytes(original, File.ReadAllBytes(path), "Generating from damaged outputs leaves the source untouched");
        }

        private static void VerifySerialGrowth(WorkbookService service, string directory, string password)
        {
            string path = Path.Combine(directory, "SerialGrowth.xlsx");
            CreateFixture(path, password,
                new long[] { 9998, 9999, 10000, 10001, 99998, 99999, WorkbookLayout.MaximumSerial - 1 }, "SAREE");
            WorkbookSnapshot snapshot = service.Inspect(path);
            MaintenanceResult extended = service.Apply(snapshot, new int[] { 1, 1, 1 }, false, password);
            using (ExcelSession excel = new ExcelSession())
            {
                excel.Open(path);
                object barcode = excel.Sheet(1);
                Equal("ALPHA09998", excel.Get(excel.Range(barcode, "G2"), "Value2"), "Existing four-digit serial keeps its padding");
                Equal("ALPHA10000", excel.Get(excel.Range(barcode, "G4"), "Value2"), "Four-to-five digit transition");
                Equal("BETA100000", excel.Get(excel.Range(barcode, "G9"), "Value2"), "Non-SAREE expands to six digits");
                Equal("SAREE999999999999999", excel.Get(excel.Range(barcode, "G11"), "Value2"), "SAREE expands without scientific notation or truncation");
                Equal("SAREE999999999999999", excel.Get(excel.Range(excel.Sheet(2), "B11"), "Value2"), "Busy receives the expanded alias");
            }
            byte[] original = File.ReadAllBytes(path);
            Throws<InvalidOperationException>(delegate { service.Apply(extended.Snapshot, new int[] { 0, 0, 1 }, false, password); });
            SameBytes(original, File.ReadAllBytes(path), "Excel precision overflow is rejected before modification");
            MaintenanceResult generated = service.Apply(extended.Snapshot, new int[] { 4, 3, 1 }, true, password);
            using (ExcelSession excel = new ExcelSession())
            {
                excel.Open(generated.Snapshot.Path);
                Equal("BETA99999", excel.Get(excel.Range(excel.Sheet(1), "G6"), "Value2"), "Continuation retains five-digit alias");
                Equal("BETA100000", excel.Get(excel.Range(excel.Sheet(1), "G7"), "Value2"), "Continuation expands the next alias automatically");
                Equal("BETA100001", excel.Get(excel.Range(excel.Sheet(1), "G8"), "Value2"), "Expanded serial remains consecutive");
                Equal("SAREE999999999999999", excel.Get(excel.Range(excel.Sheet(1), "G9"), "Value2"), "Fifteen-digit continuation round-trips exactly");
            }
            Equal(WorkbookLayout.MaximumSerial, generated.Snapshot.Data.Types[2].Rows[0].Serial, "Large serial round-trips through Excel");
            string invalid = Path.Combine(directory, "ImpreciseSerial.xlsx");
            File.Copy(path, invalid);
            using (ExcelSession excel = new ExcelSession())
            {
                excel.Open(invalid);
                excel.Set(excel.Range(excel.Sheet(0), "A11"), "Value2", (double)(WorkbookLayout.MaximumSerial + 1));
                excel.Call(excel.Workbook, "Save");
            }
            Throws<InvalidOperationException>(delegate { service.Inspect(invalid); });
            Console.WriteLine("  Verified digit growth for SAREE and other types, five-digit padding, and Excel's 15-digit precision boundary.");
        }

        private static void SameBytes(byte[] expected, byte[] actual, string message)
        {
            Equal(expected.Length, actual.Length, message + " length");
            for (int i = 0; i < expected.Length; i++)
                if (expected[i] != actual[i])
                    throw new Exception(message + ": bytes differ at " + i.ToString(CultureInfo.InvariantCulture));
        }

        private static void Sample(string path)
        {
            byte[] original = File.ReadAllBytes(path);
            WorkbookSnapshot sample = new WorkbookService().Inspect(path);
            Equal(48, sample.Data.Types.Count, "Supplied workbook type count");
            Equal(13600, sample.Data.Allocated, "Supplied workbook allocated count");
            ItemTypeInfo saree = sample.Data.Types.Find(delegate(ItemTypeInfo type) { return type.Name == "SAREE"; });
            Assert(saree != null, "SAREE exists");
            Assert(saree.TrailingEmpty < saree.Empty, "Supplied workbook has earlier gaps that must not be reused");
            Equal(5000, saree.Allocated, "SAREE allocated count");
            Console.WriteLine("PASS: Supplied workbook inspected read-only: 48 types, 13,600 slots; SAREE starts new files at " +
                saree.FirstAvailable.ToString(CultureInfo.InvariantCulture) + "; derived-sheet contents ignored.");
            passed++;
            string password = Environment.GetEnvironmentVariable("EXCEL_MAINTENANCE_TEST_PASSWORD");
            if (!String.IsNullOrEmpty(password))
            {
                string directory = Path.Combine(Path.GetTempPath(), "ExcelMaintenanceSample-" + Guid.NewGuid().ToString("N"));
                Directory.CreateDirectory(directory);
                try
                {
                    string copy = Path.Combine(directory, "ShopWorkbook.xlsx");
                    File.Copy(path, copy);
                    WorkbookService service = new WorkbookService();
                    WorkbookSnapshot selected = service.Inspect(copy);
                    Array oldAliases;
                    using (ExcelSession excel = new ExcelSession())
                    {
                        excel.Open(copy);
                        oldAliases = (Array)excel.Get(excel.Range(excel.Sheet(1), "G2:G13601"), "Value2");
                    }
                    int[] counts = new int[selected.Data.Types.Count];
                    counts[0] = 2;
                    counts[25] = 2;
                    counts[counts.Length - 1] = 3;
                    MaintenanceResult extended = service.Apply(selected, counts, false, password);
                    Equal(13607, extended.Snapshot.Data.Allocated, "Full-size workbook extension");
                    using (ExcelSession excel = new ExcelSession())
                    {
                        excel.Open(copy);
                        Array aliases = (Array)excel.Get(excel.Range(excel.Sheet(1), "G2:G13608"), "Value2");
                        for (int i = 0; i < selected.Data.Types.Count; i++)
                            for (int r = 0; r < selected.Data.Types[i].Allocated; r++)
                                Equal(oldAliases.GetValue(selected.Data.Types[i].FirstRow + r - 1, 1),
                                    aliases.GetValue(extended.Snapshot.Data.Types[i].FirstRow + r - 1, 1),
                                    "Existing barcode identity preserved");
                        Equal(WorkbookLayout.OutputFormulas[0][0],
                            excel.Get(excel.Range(excel.Sheet(1), "A2518"), "FormulaR1C1"), "Existing full-size cross-row formula repaired");
                        Equal(WorkbookLayout.OutputFormulas[0][0],
                            excel.Get(excel.Range(excel.Sheet(1), "A2520"), "FormulaR1C1"), "Existing full-size reference error repaired");
                        Assert(excel.Get(excel.Range(excel.Sheet(2), "A2520"), "Value2") is string,
                            "Dependent full-size Busy result repaired");
                    }
                    for (int i = 0; i < counts.Length; i++)
                        counts[i] = extended.Snapshot.Data.Types[i].Allocated;
                    MaintenanceResult generated = service.Apply(extended.Snapshot, counts, true, password);
                    Equal(13607, generated.Snapshot.Data.Allocated, "Full-size continuation");
                    foreach (ItemTypeInfo type in generated.Snapshot.Data.Types)
                        Equal(0, type.Occupied, "Full-size continuation is empty");
                    SameBytes(original, File.ReadAllBytes(path), "Supplied original remains byte-for-byte unchanged");
                    Console.WriteLine("PASS: Full-size supplied-workbook COPY extended and continued: 48 types, 13,607 slots, original unchanged.");
                    passed++;
                }
                finally
                {
                    foreach (string file in Directory.GetFiles(directory))
                        File.Delete(file);
                    string backups = Path.Combine(directory, "ExcelMaintenanceBackups");
                    if (Directory.Exists(backups))
                    {
                        foreach (string file in Directory.GetFiles(backups))
                            File.Delete(file);
                        Directory.Delete(backups);
                    }
                    Directory.Delete(directory);
                }
            }
            SameBytes(original, File.ReadAllBytes(path), "Sample inspection leaves supplied original unchanged");
        }
    }
}
