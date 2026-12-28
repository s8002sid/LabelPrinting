using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Text.RegularExpressions;

namespace ExcelMaintenance
{
    internal sealed class ItemRow
    {
        internal readonly long Serial;
        internal readonly object[] Values;
        internal readonly object[] Formulas;

        internal ItemRow(long serial, object[] values, object[] formulas)
        {
            Serial = serial;
            Values = values;
            Formulas = formulas;
        }

        internal bool IsOccupied
        {
            get
            {
                for (int i = 0; i < Values.Length; i++)
                {
                    if (HasValue(Values[i]) || IsFormula(Formulas[i]))
                        return true;
                }
                return false;
            }
        }

        internal static bool HasValue(object value)
        {
            return value != null && Convert.ToString(value, CultureInfo.InvariantCulture).Trim().Length != 0;
        }

        internal static bool IsFormula(object value)
        {
            string text = value as string;
            return text != null && text.StartsWith("=", StringComparison.Ordinal);
        }
    }

    internal sealed class ItemTypeInfo
    {
        internal readonly string Name;
        internal readonly int FirstRow;
        internal readonly List<ItemRow> Rows = new List<ItemRow>();

        internal ItemTypeInfo(string name, int firstRow)
        {
            Name = name;
            FirstRow = firstRow;
        }

        internal int Allocated { get { return Rows.Count; } }
        internal long LastSerial { get { return Rows[Rows.Count - 1].Serial; } }
        internal int Occupied
        {
            get
            {
                int count = 0;
                foreach (ItemRow row in Rows)
                    if (row.IsOccupied)
                        count++;
                return count;
            }
        }

        internal int Empty { get { return Allocated - Occupied; } }
        internal int TrailingEmpty
        {
            get
            {
                int count = 0;
                for (int i = Rows.Count - 1; i >= 0 && !Rows[i].IsOccupied; i--)
                    count++;
                return count;
            }
        }

        internal long FirstAvailable
        {
            get
            {
                for (int i = Rows.Count - 1; i >= 0; i--)
                    if (Rows[i].IsOccupied)
                        return Rows[i].Serial + 1;
                return Rows[0].Serial;
            }
        }

        internal long[] Allocate(int count, bool continuation)
        {
            if (count < 0 || count > 99999)
                throw new InvalidOperationException("Slot counts must be between 0 and 99,999.");
            List<long> serials = new List<long>(count);
            long next = continuation ? FirstAvailable : LastSerial + 1;
            while (serials.Count < count)
            {
                if (next > WorkbookLayout.MaximumSerial)
                    throw new InvalidOperationException(Name + ": serials cannot exceed 999,999,999,999,999 because Excel preserves only 15 significant digits.");
                serials.Add(next++);
            }
            return serials.ToArray();
        }
    }

    internal sealed class WorkbookData
    {
        internal readonly List<ItemTypeInfo> Types = new List<ItemTypeInfo>();
        internal int Allocated
        {
            get
            {
                int count = 0;
                foreach (ItemTypeInfo type in Types)
                    count += type.Allocated;
                return count;
            }
        }
    }

    internal sealed class WorkbookSnapshot
    {
        internal readonly string Path;
        internal readonly long Length;
        internal readonly DateTime LastWriteUtc;
        internal readonly WorkbookData Data;

        internal WorkbookSnapshot(string path, WorkbookData data)
        {
            FileInfo file = new FileInfo(path);
            Path = file.FullName;
            Length = file.Length;
            LastWriteUtc = file.LastWriteTimeUtc;
            Data = data;
        }

        internal void CheckUnchanged()
        {
            FileInfo file = new FileInfo(Path);
            if (!file.Exists || file.Length != Length || file.LastWriteTimeUtc != LastWriteUtc)
                throw new IOException("The workbook changed after inspection. Browse and inspect it again before continuing.");
        }
    }

    internal sealed class TypeChange
    {
        internal readonly ItemTypeInfo Original;
        internal readonly long[] NewSerials;
        internal readonly int FinalCount;

        internal TypeChange(ItemTypeInfo original, int requested, bool continuation)
        {
            Original = original;
            NewSerials = original.Allocate(requested, continuation);
            FinalCount = continuation ? requested : original.Allocated + requested;
        }
    }

    internal sealed class ChangePlan
    {
        internal readonly bool Continuation;
        internal readonly List<TypeChange> Types = new List<TypeChange>();
        internal readonly int FinalCount;
        internal readonly int RequestedCount;

        internal ChangePlan(WorkbookData data, IList<int> requested, bool continuation)
            : this(data, requested, continuation, false)
        {
        }

        internal ChangePlan(WorkbookData data)
            : this(data, new int[data.Types.Count], false, true)
        {
        }

        private ChangePlan(WorkbookData data, IList<int> requested, bool continuation, bool repair)
        {
            if (requested.Count != data.Types.Count)
                throw new InvalidOperationException("Provide one slot count for each item type.");
            Continuation = continuation;
            for (int i = 0; i < data.Types.Count; i++)
            {
                TypeChange change = new TypeChange(data.Types[i], requested[i], continuation);
                Types.Add(change);
                FinalCount = checked(FinalCount + change.FinalCount);
                RequestedCount = checked(RequestedCount + requested[i]);
            }
            if (RequestedCount == 0 && !repair)
                throw new InvalidOperationException("Request at least one slot.");
            if (FinalCount > 1048575)
                throw new InvalidOperationException("The requested slots exceed Excel's worksheet row limit.");
        }
    }

    internal static class VersionedPath
    {
        internal static string Next(string path)
        {
            string stem = System.IO.Path.GetFileNameWithoutExtension(path);
            Match match = Regex.Match(stem, @"^(.*)([ .]v)([0-9]+)$", RegexOptions.IgnoreCase);
            int version = 1;
            string separator = ".v";
            if (match.Success)
            {
                int old;
                if (!Int32.TryParse(match.Groups[3].Value, NumberStyles.None, CultureInfo.InvariantCulture, out old) || old == Int32.MaxValue)
                    throw new InvalidOperationException("The workbook version number is too large.");
                version = old + 1;
                stem = match.Groups[1].Value;
                separator = match.Groups[2].Value;
            }
            return System.IO.Path.Combine(System.IO.Path.GetDirectoryName(System.IO.Path.GetFullPath(path)),
                stem + separator + version.ToString(CultureInfo.InvariantCulture) + ".xlsx");
        }
    }

    internal static class WorkbookLayout
    {
        internal const long MaximumSerial = 999999999999999L;
        internal static readonly string[] SheetNames = { "ITEMS", "Barcode", "PasteInBusy" };
        internal static readonly string[][] Headers = {
            new string[] { "Sno", "Item Name", "Company Name", "Wholesale Price (A)", "Semi Wholesale Price (B)",
                "Retail Price (C)", "MRP (D)", "Stock", "Item Group" },
            new string[] { "Item Name", "Wholesale Price (A)", "Semi Wholesale Price (B)", "Retail Price (C)",
                "MRP (D)", "Stock", "Alias", "Item Name" },
            new string[] { "Item Name", "Alias", "Print Name", "Wholesale Price" }
        };
        internal static readonly string[][] OutputFormulas = {
            new string[] {
                "=TRIM(CONCATENATE(UPPER(TRIM(RC[6])),\" \",UPPER(TRIM(ITEMS!RC[1])),\" \",UPPER(TRIM(ITEMS!RC[2]))))",
                "=ITEMS!RC[2]", "=ITEMS!RC[2]", "=ITEMS!RC[2]", "=ITEMS!RC[2]", "=ITEMS!RC[2]",
                "=TRIM(CONCATENATE(UPPER(TRIM(ITEMS!RC[2])),TEXT(ITEMS!RC[-6],\"00000\")))",
                "=ITEMS!RC[-6]"
            },
            new string[] {
                "=Barcode!RC", "=Barcode!RC[5]",
                "=TRIM(CONCATENATE(UPPER(TRIM(RC[-1])),\" \",UPPER(TRIM(ITEMS!RC[-1]))))", "=ITEMS!RC"
            }
        };

        internal static string Address(int first, int last, int columns)
        {
            return "A" + first.ToString(CultureInfo.InvariantCulture) + ":" +
                ((char)('A' + columns - 1)).ToString() + last.ToString(CultureInfo.InvariantCulture);
        }
    }
}
