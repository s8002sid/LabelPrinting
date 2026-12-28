using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Runtime.InteropServices;

namespace ExcelMaintenance
{
    internal sealed class MaintenanceResult
    {
        internal readonly WorkbookSnapshot Snapshot;
        internal readonly string BackupPath;

        internal MaintenanceResult(WorkbookSnapshot snapshot, string backupPath)
        {
            Snapshot = snapshot;
            BackupPath = backupPath;
        }
    }

    internal sealed class WorkbookService
    {
        internal WorkbookSnapshot Inspect(string path)
        {
            path = ValidatePath(path);
            string temporary = TemporaryPath(path);
            try
            {
                using (FileStream source = Guard(path))
                {
                    CopyTo(source, temporary);
                    using (ExcelSession excel = new ExcelSession())
                    {
                        excel.Open(temporary);
                        excel.Call(excel.Application, "CalculateFull");
                        return new WorkbookSnapshot(path, Read(excel));
                    }
                }
            }
            finally
            {
                DeleteTemporary(temporary);
            }
        }

        internal MaintenanceResult Apply(WorkbookSnapshot snapshot, IList<int> requested, bool continuation)
        {
            return Apply(snapshot, requested, continuation, MaintenanceSettings.ReadPassword());
        }

        internal MaintenanceResult Apply(WorkbookSnapshot snapshot, IList<int> requested,
            bool continuation, string password)
        {
            return Execute(snapshot, new ChangePlan(snapshot.Data, requested, continuation), password);
        }

        internal MaintenanceResult Repair(WorkbookSnapshot snapshot)
        {
            return Execute(snapshot, new ChangePlan(snapshot.Data), MaintenanceSettings.ReadPassword());
        }

        private static MaintenanceResult Execute(WorkbookSnapshot snapshot, ChangePlan plan, string password)
        {
            bool continuation = plan.Continuation;
            string output = continuation ? VersionedPath.Next(snapshot.Path) : snapshot.Path;
            if (continuation && File.Exists(output))
                throw new IOException("The next version already exists: " + output + ". Select the current workbook instead.");
            if (!continuation && (File.GetAttributes(snapshot.Path) & FileAttributes.ReadOnly) != 0)
                throw new IOException("The selected workbook is marked read-only. Remove that attribute before modifying it.");
            string temporary = TemporaryPath(snapshot.Path);
            string backup = null;
            try
            {
                using (FileStream source = Guard(snapshot.Path))
                {
                    snapshot.CheckUnchanged();
                    CopyTo(source, temporary);
                    SheetProtection[] protections = new SheetProtection[3];
                    using (ExcelSession excel = new ExcelSession())
                    {
                        excel.Open(temporary);
                        excel.Call(excel.Application, "CalculateFull");
                        CompareData(snapshot.Data, Read(excel));
                        for (int i = 0; i < 3; i++)
                        {
                            object sheet = excel.Sheet(i);
                            protections[i] = new SheetProtection(excel, sheet);
                            if (i != 0 || plan.RequestedCount != 0)
                                protections[i].Unlock(excel, sheet, password);
                        }
                        excel.Set(excel.Application, "Calculation", -4135);
                        if (plan.RequestedCount != 0)
                            Resize(excel, plan);
                        RebuildOutputs(excel, plan.FinalCount);
                        for (int i = 0; i < 3; i++)
                            if (i != 0 || plan.RequestedCount != 0)
                                protections[i].Restore(excel, excel.Sheet(i), password);
                        excel.Set(excel.Application, "Calculation", -4105);
                        excel.Call(excel.Application, "CalculateFull");
                        excel.Call(excel.Workbook, "Save");
                    }
                    WorkbookData verified;
                    using (ExcelSession excel = new ExcelSession())
                    {
                        excel.Open(temporary);
                        if (Convert.ToInt32(excel.Get(excel.Application, "Calculation"), CultureInfo.InvariantCulture) != -4105)
                            throw new InvalidOperationException("The saved workbook does not have automatic formula calculation enabled.");
                        verified = Read(excel, true);
                        ValidateResult(plan, verified);
                        for (int i = 0; i < 3; i++)
                            if (!protections[i].Matches(new SheetProtection(excel, excel.Sheet(i))))
                                throw new InvalidOperationException("Sheet protection changed during maintenance. The original workbook was not replaced.");
                    }
                    snapshot.CheckUnchanged();
                    if (continuation)
                    {
                        File.Move(temporary, output);
                    }
                    else
                    {
                        string directory = Path.Combine(Path.GetDirectoryName(output), "ExcelMaintenanceBackups");
                        Directory.CreateDirectory(directory);
                        backup = Path.Combine(directory, Path.GetFileNameWithoutExtension(output) + "." +
                            DateTime.Now.ToString("yyyyMMdd-HHmmss", CultureInfo.InvariantCulture) + "." +
                            Guid.NewGuid().ToString("N") + ".xlsx");
                        File.Replace(temporary, output, backup);
                    }
                    return new MaintenanceResult(new WorkbookSnapshot(output, verified), backup);
                }
            }
            finally
            {
                DeleteTemporary(temporary);
            }
        }

        private static string ValidatePath(string path)
        {
            path = Path.GetFullPath(path);
            if (!String.Equals(Path.GetExtension(path), ".xlsx", StringComparison.OrdinalIgnoreCase))
                throw new InvalidOperationException("Select an XLSX workbook. Other Excel file formats are not supported.");
            if (!File.Exists(path))
                throw new FileNotFoundException("The selected workbook does not exist.", path);
            return path;
        }

        private static FileStream Guard(string path)
        {
            try
            {
                // Allow the final atomic replacement, but no concurrent readers/writers.
                return new FileStream(path, FileMode.Open, FileAccess.Read, FileShare.Delete);
            }
            catch (IOException error)
            {
                throw new IOException("Save and close this workbook in Excel, and close other programs using it, then retry.", error);
            }
        }

        private static string TemporaryPath(string source)
        {
            return Path.Combine(Path.GetDirectoryName(source), ".maintenance-" + Guid.NewGuid().ToString("N") + ".xlsx");
        }

        private static void CopyTo(FileStream source, string destination)
        {
            using (FileStream copy = new FileStream(destination, FileMode.CreateNew, FileAccess.Write, FileShare.None))
            {
                byte[] buffer = new byte[65536];
                int count;
                while ((count = source.Read(buffer, 0, buffer.Length)) != 0)
                    copy.Write(buffer, 0, count);
                copy.Flush();
            }
        }

        private static void DeleteTemporary(string path)
        {
            if (File.Exists(path))
                File.Delete(path);
        }

        private static Array Matrix(ExcelSession excel, object sheet, string address, string property)
        {
            Array matrix = excel.Get(excel.Range(sheet, address), property) as Array;
            if (matrix == null || matrix.Rank != 2)
                throw new InvalidOperationException("Excel returned an unexpected cell range at " + address + ".");
            return matrix;
        }

        private static int LastRow(ExcelSession excel, object sheet, string column)
        {
            int rows = Convert.ToInt32(excel.Get(excel.Get(sheet, "Rows"), "Count"), CultureInfo.InvariantCulture);
            object bottom = excel.Range(sheet, column + rows.ToString(CultureInfo.InvariantCulture));
            return Convert.ToInt32(excel.Get(excel.Get(bottom, "End", -4162), "Row"), CultureInfo.InvariantCulture);
        }

        internal static WorkbookData Read(ExcelSession excel)
        {
            return Read(excel, false);
        }

        private static WorkbookData Read(ExcelSession excel, bool validateOutputs)
        {
            int sheetCount = Convert.ToInt32(excel.Get(excel.Get(excel.Workbook, "Worksheets"), "Count"), CultureInfo.InvariantCulture);
            if (sheetCount != 3)
                throw new InvalidOperationException("Expected exactly three worksheets: ITEMS, Barcode, and PasteInBusy.");
            object[] sheets = new object[3];
            for (int i = 0; i < 3; i++)
            {
                sheets[i] = excel.Sheet(i);
                if (!String.Equals(Convert.ToString(excel.Get(sheets[i], "Name"), CultureInfo.InvariantCulture),
                    WorkbookLayout.SheetNames[i], StringComparison.Ordinal))
                    throw new InvalidOperationException("Expected sheet " + (i + 1).ToString(CultureInfo.InvariantCulture) +
                        " to be named " + WorkbookLayout.SheetNames[i] + ".");
                if (i == 0 || validateOutputs)
                {
                    Array headers = Matrix(excel, sheets[i], WorkbookLayout.Address(1, 1, WorkbookLayout.Headers[i].Length), "Value2");
                    for (int c = 0; c < WorkbookLayout.Headers[i].Length; c++)
                    {
                        string actual = Convert.ToString(headers.GetValue(1, c + 1), CultureInfo.InvariantCulture).Trim();
                        if (!String.Equals(actual, WorkbookLayout.Headers[i][c], StringComparison.Ordinal))
                            throw new InvalidOperationException("Unexpected column " + (c + 1).ToString(CultureInfo.InvariantCulture) +
                                " on " + WorkbookLayout.SheetNames[i] + ". Use the supported Busy entry workbook layout.");
                    }
                }
            }
            int last = LastRow(excel, sheets[0], "I");
            if (last < 2)
                throw new InvalidOperationException("The workbook must contain at least one allocated item slot.");
            Array values = Matrix(excel, sheets[0], WorkbookLayout.Address(2, last, 9), "Value2");
            Array formulas = Matrix(excel, sheets[0], WorkbookLayout.Address(2, last, 9), "FormulaR1C1");
            WorkbookData data = new WorkbookData();
            Dictionary<string, bool> names = new Dictionary<string, bool>(StringComparer.OrdinalIgnoreCase);
            ItemTypeInfo current = null;
            for (int row = 1; row < last; row++)
            {
                string group = Convert.ToString(values.GetValue(row, 9), CultureInfo.InvariantCulture);
                if (group.Trim().Length == 0 || ItemRow.IsFormula(formulas.GetValue(row, 9)))
                    throw new InvalidOperationException("Each ITEMS slot must have a literal Item Group. Check row " +
                        (row + 1).ToString(CultureInfo.InvariantCulture) + ".");
                if (current == null || !String.Equals(current.Name, group, StringComparison.Ordinal))
                {
                    if (names.ContainsKey(group.Trim()))
                        throw new InvalidOperationException("Item type " + group + " occurs in multiple blocks. Keep each type in one contiguous block.");
                    names.Add(group.Trim(), true);
                    current = new ItemTypeInfo(group, row + 1);
                    data.Types.Add(current);
                }
                double serial;
                if (!Double.TryParse(Convert.ToString(values.GetValue(row, 1), CultureInfo.InvariantCulture),
                    NumberStyles.Float, CultureInfo.InvariantCulture, out serial) ||
                    Double.IsNaN(serial) || serial < 1 || serial > WorkbookLayout.MaximumSerial || serial != Math.Floor(serial) ||
                    (current.Rows.Count != 0 && serial <= current.LastSerial))
                    throw new InvalidOperationException("Serial numbers must be increasing positive whole numbers with at most 15 digits within each type. Check ITEMS row " +
                        (row + 1).ToString(CultureInfo.InvariantCulture) + ".");
                object[] fields = new object[7];
                object[] fieldFormulas = new object[7];
                for (int c = 0; c < 7; c++)
                {
                    fields[c] = values.GetValue(row, c + 2);
                    fieldFormulas[c] = formulas.GetValue(row, c + 2);
                }
                ItemRow itemRow = new ItemRow((long)serial, fields, fieldFormulas);
                current.Rows.Add(itemRow);
            }
            if (!validateOutputs)
                return data;
            for (int i = 1; i < 3; i++)
            {
                if (LastRow(excel, sheets[i], "A") != last)
                    throw new InvalidOperationException("All three worksheets must have matching allocated row counts.");
                int columns = WorkbookLayout.Headers[i].Length;
                Array outputFormulas = Matrix(excel, sheets[i], WorkbookLayout.Address(2, last, columns), "FormulaR1C1");
                Array outputValues = Matrix(excel, sheets[i], WorkbookLayout.Address(2, last, columns), "Value2");
                for (int row = 1; row < last; row++)
                {
                    for (int c = 0; c < columns; c++)
                    {
                        object formula = outputFormulas.GetValue(row, c + 1);
                        string location = WorkbookLayout.SheetNames[i] + "!" + ((char)('A' + c)).ToString() +
                            (row + 1).ToString(CultureInfo.InvariantCulture);
                        if (!String.Equals(formula as string,
                            WorkbookLayout.OutputFormulas[i - 1][c], StringComparison.OrdinalIgnoreCase))
                            throw new InvalidOperationException("The rebuilt formula is incorrect at " + location + ".");
                        object value = outputValues.GetValue(row, c + 1);
                        if (value is ErrorWrapper || (value is int && (int)value >= -2146826288 && (int)value <= -2146826245))
                            throw new InvalidOperationException("The rebuilt formula has an error at " + location + ". Check the source ITEMS data.");
                    }
                }
                if (i == 1)
                {
                    int row = 1;
                    foreach (ItemTypeInfo type in data.Types)
                    {
                        foreach (ItemRow item in type.Rows)
                        {
                            string alias = ExcelTrim(type.Name).ToUpperInvariant() + item.Serial.ToString("D5", CultureInfo.InvariantCulture);
                            if (!String.Equals(outputValues.GetValue(row, 7) as string, alias, StringComparison.Ordinal))
                                throw new InvalidOperationException("Barcode results are not calculated correctly. Check row " +
                                    (row + 1).ToString(CultureInfo.InvariantCulture) + ".");
                            row++;
                        }
                    }
                }
            }
            return data;
        }

        private static string ExcelTrim(string text)
        {
            string trimmed = text.Trim(' ');
            while (trimmed.IndexOf("  ", StringComparison.Ordinal) >= 0)
                trimmed = trimmed.Replace("  ", " ");
            return trimmed;
        }

        private static void Resize(ExcelSession excel, ChangePlan plan)
        {
            for (int i = plan.Types.Count - 1; i >= 0; i--)
            {
                TypeChange change = plan.Types[i];
                int first = change.Original.FirstRow;
                int oldLast = first + change.Original.Allocated - 1;
                int difference = change.FinalCount - change.Original.Allocated;
                if (difference > 0)
                {
                    for (int s = 0; s < 3; s++)
                    {
                        object sheet = excel.Sheet(s);
                        object inserted = excel.Get(excel.Range(sheet,
                            "A" + (oldLast + 1).ToString(CultureInfo.InvariantCulture) + ":A" +
                            (oldLast + difference).ToString(CultureInfo.InvariantCulture)), "EntireRow");
                        excel.Call(inserted, "Insert", -4121);
                        int columns = WorkbookLayout.Headers[s].Length;
                        object template = excel.Range(sheet, WorkbookLayout.Address(oldLast, oldLast, columns));
                        object destination = excel.Range(sheet, WorkbookLayout.Address(oldLast + 1, oldLast + difference, columns));
                        excel.Call(template, "Copy", destination);
                        excel.Set(destination, "RowHeight", excel.Get(template, "RowHeight"));
                    }
                }
                else if (difference < 0)
                {
                    for (int s = 0; s < 3; s++)
                    {
                        object rows = excel.Get(excel.Range(excel.Sheet(s), "A" +
                            (first + change.FinalCount).ToString(CultureInfo.InvariantCulture) + ":A" +
                            oldLast.ToString(CultureInfo.InvariantCulture)), "EntireRow");
                        excel.Call(rows, "Delete", -4162);
                    }
                }
                if (change.NewSerials.Length != 0)
                {
                    int writeFirst = plan.Continuation ? first : oldLast + 1;
                    WriteSlots(excel, change.Original.Name, writeFirst, change.NewSerials);
                }
            }
            excel.Set(excel.Application, "CutCopyMode", false);
        }

        private static void WriteSlots(ExcelSession excel, string group, int first, long[] serials)
        {
            int last = first + serials.Length - 1;
            object[,] inputs = new object[serials.Length, 9];
            for (int i = 0; i < serials.Length; i++)
            {
                inputs[i, 0] = (double)serials[i];
                inputs[i, 8] = group;
            }
            object items = excel.Sheet(0);
            object groupRange = excel.Range(items, "I" + first.ToString(CultureInfo.InvariantCulture) +
                ":I" + last.ToString(CultureInfo.InvariantCulture));
            excel.Set(groupRange, "NumberFormat", "@");
            excel.Set(excel.Range(items, WorkbookLayout.Address(first, last, 9)), "Value2", inputs);
        }

        private static void RebuildOutputs(ExcelSession excel, int count)
        {
            for (int s = 1; s < 3; s++)
            {
                object sheet = excel.Sheet(s);
                excel.Call(excel.Get(sheet, "UsedRange"), "ClearContents");
                string[] names = WorkbookLayout.Headers[s];
                object[,] headers = new object[1, names.Length];
                for (int c = 0; c < names.Length; c++)
                    headers[0, c] = names[c];
                excel.Set(excel.Range(sheet, WorkbookLayout.Address(1, 1, names.Length)), "Value2", headers);
                string[] template = WorkbookLayout.OutputFormulas[s - 1];
                object[,] formulas = new object[count, template.Length];
                for (int r = 0; r < count; r++)
                    for (int c = 0; c < template.Length; c++)
                        formulas[r, c] = template[c];
                excel.Set(excel.Range(sheet, WorkbookLayout.Address(2, count + 1, template.Length)), "FormulaR1C1", formulas);
            }
        }

        private static void ValidateResult(ChangePlan plan, WorkbookData actual)
        {
            int index = 0;
            foreach (TypeChange change in plan.Types)
            {
                if (change.FinalCount == 0)
                    continue;
                if (index >= actual.Types.Count)
                    throw new InvalidOperationException("An item type is missing after maintenance.");
                ItemTypeInfo found = actual.Types[index++];
                if (found.Name != change.Original.Name || found.Allocated != change.FinalCount)
                    throw new InvalidOperationException("The saved item allocations do not match the requested plan.");
                int existing = plan.Continuation ? 0 : change.Original.Allocated;
                for (int i = 0; i < existing; i++)
                    CompareRow(change.Original.Rows[i], found.Rows[i]);
                for (int i = 0; i < change.NewSerials.Length; i++)
                {
                    ItemRow row = found.Rows[existing + i];
                    if (row.Serial != change.NewSerials[i] || row.IsOccupied)
                        throw new InvalidOperationException("A new slot has an incorrect serial number or is not empty.");
                }
            }
            if (index != actual.Types.Count || actual.Allocated != plan.FinalCount)
                throw new InvalidOperationException("Unexpected item allocations remain after maintenance.");
        }

        private static void CompareData(WorkbookData expected, WorkbookData actual)
        {
            if (expected.Types.Count != actual.Types.Count)
                throw new IOException("The source workbook changed. Inspect it again.");
            for (int i = 0; i < expected.Types.Count; i++)
            {
                ItemTypeInfo a = expected.Types[i];
                ItemTypeInfo b = actual.Types[i];
                if (a.Name != b.Name || a.Allocated != b.Allocated)
                    throw new IOException("The source allocations changed. Inspect the workbook again.");
                for (int r = 0; r < a.Rows.Count; r++)
                    CompareRow(a.Rows[r], b.Rows[r]);
            }
        }

        private static void CompareRow(ItemRow expected, ItemRow actual)
        {
            if (expected.Serial != actual.Serial)
                throw new InvalidOperationException("An existing serial number changed. The original workbook was not replaced.");
            for (int i = 0; i < expected.Values.Length; i++)
                if (!Object.Equals(expected.Values[i], actual.Values[i]) ||
                    !Object.Equals(expected.Formulas[i], actual.Formulas[i]))
                    throw new InvalidOperationException("An existing input value or formula changed. The original workbook was not replaced.");
        }
    }
}
