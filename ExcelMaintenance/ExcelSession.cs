using System;
using System.Collections.Generic;
using System.Globalization;
using System.Reflection;
using System.Runtime.InteropServices;

namespace ExcelMaintenance
{
    internal sealed class ExcelSession : IDisposable
    {
        private readonly List<object> references = new List<object>();
        private object application;
        private object workbook;

        internal ExcelSession()
        {
            Type excel = Type.GetTypeFromProgID("Excel.Application");
            if (excel == null)
                throw new InvalidOperationException("Microsoft Excel 2007 or later must be installed to manage XLSX workbooks.");
            try
            {
                application = Track(Activator.CreateInstance(excel));
                Set(application, "Visible", false);
                Set(application, "DisplayAlerts", false);
                Set(application, "ScreenUpdating", false);
                Set(application, "EnableEvents", false);
                Set(application, "AskToUpdateLinks", false);
                Set(application, "AutomationSecurity", 3);
            }
            catch
            {
                Dispose();
                throw;
            }
        }

        internal object Application { get { return application; } }
        internal object Workbook { get { return workbook; } }

        internal void Open(string path)
        {
            object books = Get(application, "Workbooks");
            workbook = Call(books, "Open", path, 0, false, Type.Missing, "", "", true,
                Type.Missing, Type.Missing, false, false, Type.Missing, false, true, 0);
            if (Convert.ToBoolean(Get(workbook, "ReadOnly"), CultureInfo.InvariantCulture))
                throw new InvalidOperationException("Excel opened the working copy read-only. Check file permissions and close Excel before retrying.");
            if (Call(workbook, "LinkSources", 1) != null)
                throw new InvalidOperationException("External workbook links are not supported.");
        }

        internal object Sheet(int index)
        {
            return Get(Get(workbook, "Worksheets"), "Item", index + 1);
        }

        internal object Range(object sheet, string address)
        {
            return Get(sheet, "Range", address);
        }

        internal object Get(object target, string name, params object[] arguments)
        {
            return Invoke(target, name, BindingFlags.GetProperty, arguments);
        }

        internal void Set(object target, string name, object value)
        {
            Invoke(target, name, BindingFlags.SetProperty, new object[] { value });
        }

        internal object Call(object target, string name, params object[] arguments)
        {
            return Invoke(target, name, BindingFlags.InvokeMethod, arguments);
        }

        private object Invoke(object target, string name, BindingFlags flags, object[] arguments)
        {
            try
            {
                return Track(target.GetType().InvokeMember(name, flags, null, target, arguments,
                    CultureInfo.GetCultureInfo("en-US")));
            }
            catch (TargetInvocationException error)
            {
                throw new InvalidOperationException("Excel could not complete " + name + ": " +
                    error.InnerException.Message, error.InnerException);
            }
        }

        private object Track(object value)
        {
            if (value != null && Marshal.IsComObject(value))
                references.Add(value);
            return value;
        }

        public void Dispose()
        {
            Exception failure = null;
            try
            {
                if (workbook != null)
                    Call(workbook, "Close", false);
            }
            catch (Exception error)
            {
                failure = error;
            }
            try
            {
                if (application != null)
                    Call(application, "Quit");
            }
            catch (Exception error)
            {
                if (failure == null)
                    failure = error;
            }
            for (int i = references.Count - 1; i >= 0; i--)
            {
                try
                {
                    Marshal.ReleaseComObject(references[i]);
                }
                catch (Exception error)
                {
                    if (failure == null)
                        failure = error;
                }
            }
            references.Clear();
            workbook = null;
            application = null;
            if (failure != null)
                throw new InvalidOperationException("Excel cleanup failed. Close the utility's Excel instance before retrying.", failure);
        }
    }

    internal sealed class SheetProtection
    {
        private static readonly string[] PermissionNames = {
            "AllowFormattingCells", "AllowFormattingColumns", "AllowFormattingRows",
            "AllowInsertingColumns", "AllowInsertingRows", "AllowInsertingHyperlinks",
            "AllowDeletingColumns", "AllowDeletingRows", "AllowSorting", "AllowFiltering", "AllowUsingPivotTables"
        };
        private readonly object[] options = new object[16];
        private readonly int selection;
        internal readonly bool IsProtected;

        internal SheetProtection(ExcelSession excel, object sheet)
        {
            options[1] = excel.Get(sheet, "ProtectDrawingObjects");
            options[2] = excel.Get(sheet, "ProtectContents");
            options[3] = excel.Get(sheet, "ProtectScenarios");
            options[4] = false;
            IsProtected = (bool)options[1] || (bool)options[2] || (bool)options[3];
            selection = Convert.ToInt32(excel.Get(sheet, "EnableSelection"), CultureInfo.InvariantCulture);
            object protection = excel.Get(sheet, "Protection");
            for (int i = 0; i < PermissionNames.Length; i++)
                options[i + 5] = excel.Get(protection, PermissionNames[i]);
        }

        internal void Unlock(ExcelSession excel, object sheet, string password)
        {
            if (IsProtected)
                excel.Call(sheet, "Unprotect", password);
        }

        internal void Restore(ExcelSession excel, object sheet, string password)
        {
            if (IsProtected)
            {
                options[0] = password;
                try
                {
                    excel.Call(sheet, "Protect", options);
                }
                finally
                {
                    options[0] = null;
                }
                excel.Set(sheet, "EnableSelection", selection);
            }
        }

        internal bool Matches(SheetProtection other)
        {
            if (IsProtected != other.IsProtected)
                return false;
            if (!IsProtected)
                return true;
            if (selection != other.selection)
                return false;
            for (int i = 1; i < options.Length; i++)
                if (!Object.Equals(options[i], other.options[i]))
                    return false;
            return true;
        }
    }
}
