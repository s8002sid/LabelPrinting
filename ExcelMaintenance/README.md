# VTExcelMaintainance (Visual Studio 2005)

A separate C# 2.0 / .NET Framework 2.0 Windows Forms executable for maintaining
the existing Busy entry XLSX workbook. The label-printing application is not
changed.

The original VT spreadsheet-and-wrench logo appears in the application header,
window/taskbar icon, and executable icon. The PNG and multi-resolution BMP-based
ICO are embedded, so no additional logo files are needed for deployment.

## Requirements and build

- Windows, .NET Framework 2.0, and installed desktop Microsoft Excel 2007 or
  later with XLSX support. Excel must already be configured for this user.
- Open `VTExcelMaintainance.sln` in **Visual Studio 2005** and build Release.
  No upgrade, package restore, Office interop reference, or Crystal Reports
  dependency is needed. All UI controls are standard Windows Forms controls.
- Alternatively, from this directory:

  ```powershell
  & "$env:WINDIR\Microsoft.NET\Framework\v2.0.50727\MSBuild.exe" .\VTExcelMaintainance.sln /p:Configuration=Release /nologo
  ```

- Copy `bin\Release\VTExcelMaintainance.exe` **and the accompanying
  `VTExcelMaintainance.local.config`** to the same folder on the shop computer. Excel and the
  framework are prerequisites, not bundled dependencies. The Any CPU build
  uses out-of-process Excel automation and does not embed an Office bitness.

## Use

1. Save and close the workbook in Excel. Click **Browse** and select its XLSX
   file. Inspection does not alter it.
2. The grid shows each type's **allocated**, **occupied**, **empty (all)**,
   **trailing free**, and **new file starts at** figures.
3. Choose an operation:
   - **Extend existing workbook**: enter additional slot counts (default zero).
     Adds slots after each type's current allocation.
   - **Generate new workbook**: enter the total empty slots wanted for each
     type (default its current allocation). Zero omits that type.
4. Confirm the plan. Wait for **Workbook saved and verified** before opening
   the output in Excel.

### Excel Repair

After browsing a workbook, click **Excel Repair** to rebuild the formulas in
Barcode and PasteInBusy without extending allocations or generating a version.
This button always repairs the selected file, regardless of the selected
extend/generate mode or requested slot counts. Save and close Excel first.

Repair restores the two output headers, replaces incorrect/missing formulas,
removes stale output contents, recalculates, and restores worksheet protection.
It preserves ITEMS entries, serials, formulas, and allocated slots; it does not
need to unlock ITEMS. An original backup is retained under
`ExcelMaintenanceBackups`, and success is reported only after save/reopen
verification. The fixed password is used automatically, without a prompt.

The utility automatically uses the fixed worksheet password from
`VTExcelMaintainance.local.config`; it never asks the user to enter a password.
This local configuration is already provisioned for this installation, is
excluded from version control, and is copied alongside the executable during
builds. Keep both deployment files together. A missing or empty configuration
produces an explicit error, never a password prompt or an empty-password retry.
For a fresh source checkout, provision the local file before deployment using
the following structure and the agreed worksheet password:

```xml
<configuration>
  <appSettings>
    <add key="SheetPassword" value="REPLACE_WITH_WORKSHEET_PASSWORD" />
  </appSettings>
</configuration>
```

The local configuration is plaintext, not a secret store; worksheet protection
is used to prevent accidental editing. Do not commit the provisioned file.

New files use `original.v1.xlsx`, then `original.v2.xlsx`, etc. An existing
`original v2.xlsx` becomes `original v3.xlsx`. Existing destinations are never
overwritten: select the current version instead.

### Numbering

An occupied slot has any value (including zero) or formula in ITEMS columns
B:H. Even a formula displaying blank reserves the slot. Whitespace-only
literal fields count as empty.

New workbooks start **immediately after the last occupied serial of each
type**. Earlier empty gaps are never reused. If the entire type is empty, its
original first serial is retained. Numbers continue consecutively beyond the
old allocation if necessary. A full type starts after its last allocated
serial.

Aliases preserve the existing **five-digit minimum**, not a five-digit maximum:
`SAREE00042`, `SAREE10000`, `SAREE100000`. The formula uses
`TEXT(serial,"00000")`, which automatically expands for larger serials without
negative padding, truncation, or scientific notation. This applies to every
item type, not only SAREE, and leaves existing aliases unchanged. Serial values
may contain up to 15 digits, Excel's exact numeric precision limit. Requests
are still limited to 99,999 slots per type per operation; that is a capacity
request limit, not a serial-number limit.

For example: allocated serials 10 through 15, with entries at 10 and 12,
produce a continuation starting at **13**, not 11 or 16. Extension instead
adds slots beginning at **16**.

**After generating a new file, retire the old file for new entries.** The old
and new workbooks share trailing unused numbers. Independent use or extension
of both files can create duplicate barcodes; the utility cannot police edits
made outside it.

## Safety and supported layout

- Supports exactly ITEMS, Barcode, and PasteInBusy, in that order. ITEMS is
  authoritative and must have the supported input headers.
- Item types must form contiguous blocks, with increasing positive serials.
  Unsupported input layouts cause an explicit failure.
- Inspection ignores the contents of Barcode and PasteInBusy, including
  incorrect headers, missing formulas, stale rows, overrides, and formula
  errors. These do not produce warnings or affect allocation/numbering.
- Every repair, extension, and new-file operation rebuilds both derived sheets from
  ITEMS: restores their headers, replaces all output formulas with the standard
  relative formulas, and removes stale contents beyond the allocated rows.
  The rebuilt sheets are calculated and verified before saving is reported as
  successful. Inspection alone does not repair or modify the source.
- The source must be closed in other programs. A changed file must be
  inspected again; unsaved Excel edits cannot be included.
- Excel works on a temporary copy. Corresponding blocks on all three sheets
  are resized together, existing inputs and identifiers are verified, and the
  original protection states/permissions are restored. An editable ITEMS
  sheet remains editable; this utility does not impose a new entry workflow.
- Published workbooks use automatic calculation, so subsequent item entries
  immediately update the two output sheets without a manual recalculation.
- The temporary workbook is saved, closed, reopened, and validated before
  publication. Extensions atomically replace the source on supported Windows
  filesystems and retain the original in `ExcelMaintenanceBackups`.
  New versions leave the source untouched.
- If an operation fails, the UI reports the error, not success. Do not select
  a leftover `.maintenance-*.xlsx` file as the authoritative workbook after
  terminating the utility or a power failure.
- To restore an extension backup: close Excel and the utility, preserve the
  current workbook separately, then copy the chosen backup to the original
  path. Backups on the same disk do not protect against disk loss.
- Protection uses Excel's normal password API. Password-encrypted workbooks,
  macros, and external workbook links are not supported.

This tool does not fix forgotten everyday Excel saves, synchronize Busy, or
change the label-printing software.

## Tests

After building Release, from this directory:

```powershell
.\Tests\bin\Release\VTExcelMaintainance.Tests.exe
.\Tests\bin\Release\VTExcelMaintainance.Tests.exe --integration "..\4th excel for busy entry.xlsx"
```

The first command tests allocation, numbering, validation, version naming, and
WinForms mode defaults. Integration tests require Excel and create disposable
fixtures with runtime-generated protection passwords. They exercise real
saves/reopens, complete derived-sheet repair, inserted formulas/results, protection, unchanged source data,
backups, file locks, stale inspection, and destination collisions. The optional
second argument inspects the supplied 48-type, 13,600-slot workbook read-only.
Digit-growth tests exercise both SAREE and other types across four/five/six
digits and at the 15-digit precision limit, including continuation workbooks.
Configuration tests cover missing/empty settings and the absence of a password
field. Integration tests also extend and generate a workbook using the actual
local fixed-password configuration, without a password argument.
If `EXCEL_MAINTENANCE_TEST_PASSWORD` is set in the test process environment, it
also extends and generates a full-size continuation from a disposable copy of
that workbook, then verifies that the supplied original is byte-for-byte
unchanged and every existing alias is preserved. Never put the password in
source control or a saved script.

See [IMPLEMENTATION.md](IMPLEMENTATION.md) for the implementation and acceptance
test plan. Final shop acceptance should include actual Excel copy/paste into
Busy and the unchanged label application, plus opening the solution in the
VS 2005 IDE.
