# VTExcelMaintainance: implementation and test plan

## Scope and compatibility

- Separate executable and Visual Studio 2005 solution; C# 2.0, .NET Framework
  2.0, standard Windows Forms controls. Do not modify the printing application.
- Automate an installed desktop Excel 2007 or later through late binding. No
  Office interop assembly, database, NuGet package, or newer .NET runtime is
  required. Excel handles XLSX formulas, references, formatting, and protection.
- Support the existing three-sheet XLSX layout: ITEMS (A:I), Barcode (A:H),
  PasteInBusy (A:D). Reject unsupported layouts rather than guessing.
- Automatically use the agreed fixed worksheet password from the git-ignored
  `VTExcelMaintainance.local.config` alongside the executable. Never prompt for
  it or embed it in source. Copy the provisioned local configuration on build
  and deployment; fail explicitly if it is missing or empty.

## Numbering and capacity

1. Inspect each contiguous item-type block. Show allocated, occupied, total
   empty, trailing empty, next available serial, and an editable slot count.
2. A slot is occupied if any B:H input contains a value, including zero, or a
   formula. Partially completed records are not reusable.
3. Extension adds the requested number of slots after the type's existing
   allocation. Existing records and identifiers remain unchanged.
   The separate Excel Repair action uses no slot changes: it repairs both
   derived sheets in place, retaining a backup and leaving ITEMS untouched.
4. A continuation workbook contains only empty slots. Start immediately after
   the last occupied serial, never reuse holes before occupied records, and
   allocate consecutive serials. If a type has no occupied records, retain its
   first allocated serial. If full, start after its last allocated serial.
5. Preserve increasing positive serials and existing aliases. Keep a five-digit
   minimum with `TEXT(serial,"00000")`, automatically expanding for larger
   numbers for every item type. Support serials through 999,999,999,999,999;
   reject larger values before editing to avoid Excel precision loss.
6. In continuation mode, requested counts default to current allocations.
   A zero count omits that type; at least one total slot is required.
7. Generate `name.v1.xlsx`; increment an existing `.vN` or ` vN` suffix while
   preserving its separator. Refuse an existing destination, never overwrite.
   "Sheet" in this workflow means a workbook file, not an extra worksheet.

## Workbook operations and safety

1. Require the selected workbook to be saved and closed in Excel. Take a file
   guard that excludes readers/writers during inspection or maintenance.
2. Check that the selected file has not changed since inspection.
3. Make a uniquely named working copy beside the source. Never edit the source
   through Excel. Open only the copy, with macros/events/link updates disabled.
4. Validate ITEMS headers, contiguous blocks, and serials before editing.
   Ignore all existing derived-sheet contents during inspection; incorrect
   headers, formulas, cached results, or row counts do not produce warnings.
5. Resize corresponding type blocks on all three sheets, from bottom to top.
   Copy the type's existing formatting and write new input slots. Rebuild both
   derived sheets completely from ITEMS: restore headers, replace all formulas,
   and clear stale output contents beyond the allocation.
6. Restore each sheet's original protection state and supported permissions;
   preserve editable ITEMS behavior. Re-enable automatic calculation, fully
   calculate, and save the working copy.
7. Close/reopen it. Verify the planned allocations, serials, existing input
   values/formulas, all output formulas and cached results, and protection.
8. Extension uses Windows file replacement and retains a uniquely named
   pre-change backup under `ExcelMaintenanceBackups`. Continuation uses a
   no-overwrite move. Show success only after the final file exists.
9. On failure, show an actionable error, retain the original, and clean up the
   operation's temporary copy. Do not create recovery-name alternatives.

The original must be retired for new entries after generating a continuation:
both workbooks otherwise contain reusable empty identifiers. This utility
cannot coordinate later edits or copies made independently in Excel.

## Implementation sequence

1. Add a testable capacity/numbering model and filename planner.
2. Add Excel automation, workbook validation, block resizing, and safe saves.
3. Add a browse/inspect grid, mode selection, automatic fixed-password loading,
   destination preview, confirmation, and explicit success/error UI.
4. Document build, deployment, usage, recovery, and known limitations.

## Automated verification

- Build both projects with the .NET 2.0 MSBuild/compiler.
- Console tests (no external test framework): empty/partial/zero-valued input,
  allocation counts, full types, ignored empty slots before occupied rows,
  extension versus continuation, serial limits, invalid counts, filename
  increments, collisions, and culture-independent numbering. Cover five-to-six
  digit allocation and the 15-digit precision limit without arithmetic overflow.
- Excel integration tests on disposable fixtures: unequal type capacities,
  extension in multiple blocks, continuation with holes and omitted types,
  later-block identifier preservation, relative formulas and cached results,
  formatting, protection permissions, wrong password, open/changed source,
  output collision, backup correctness, and temporary-copy cleanup. Corrupt
  output headers, formulas, aliases, and row counts; verify inspection ignores
  them and saved operations repair both derived sheets. Verify automatic digit
  growth for SAREE and another type, no scientific notation, continuation across
  a digit boundary, and preservation of all existing supplied-workbook aliases.
- Verify no password entry control is present, missing/empty configuration
  fails explicitly, and both operations use the provisioned fixed password
  without user input while restoring sheet protection.
- Verify the Excel Repair button is disabled before inspection and available
  in either mode afterwards, without requested slots. Exercise standalone
  repair on damaged derived sheets; verify unchanged ITEMS formulas/entries,
  allocations, serials, protection (including differently protected ITEMS),
  expanded SAREE aliases, backups, locks, stale snapshots, read-only files,
  wrong passwords, and temporary-copy cleanup.
- Read-only inspection of the supplied workbook: 48 types and 13,600 allocated
  slots, including the non-trailing empty SAREE slots.
- Smoke-test standard WinForms construction and mode changes. Manually verify
  browse, keyboard grid editing, confirmations, copy/paste from generated Excel,
  Busy paste, and a representative label preview on the shop computer.

## Boundaries

- Does not fix unsaved everyday Excel edits, recover lost edits, synchronize
  Busy, or change label printing.
- Does not edit encrypted workbooks or bypass protection. A valid sheet
  password is required through Excel's normal protection API.
- The two derived sheets are disposable outputs, not authoritative data.
  Existing errors are neither flagged nor preserved: they are ignored while
  inspecting and corrected whenever an extension or new-file operation saves
  a workbook. Actual ITEMS records, serials, and protection remain guarded.
- A machine without VS 2005 can validate C#/.NET 2.0 compatibility using the
  original framework compiler, but an actual VS 2005 IDE/deployment acceptance
  check remains a separate manual check.

## Verification results

- Release solution built with the original
  `Framework\v2.0.50727\MSBuild.exe` and C# compiler, not a newer Visual Studio.
  This machine reports an SDK registry-location warning, but framework
  references resolve and compilation succeeds.
- Automated allocation, occupancy, limits, naming, and WinForms default tests
  pass.
- Real Excel integration passes, including extension and continuation, source
  locks, stale snapshots, incorrect passwords, protected/unprotected ITEMS,
  permissions, automatic recalculation after subsequent item entry, exact
  backups, destination collisions, derived-sheet regeneration, and rollback
  after a post-edit input-preservation validation failure. Digit-growth tests
  cover 9,999 to 10,000, 99,999 to 100,000, and the 15-digit precision boundary.
- The supplied workbook has 48 types and 13,600 allocations. Its derived
  sheets are ignored during inspection and rebuilt during saved operations.
- On a disposable copy of that workbook, three blocks were extended to a
  total of 13,607 allocations with both derived sheets repaired, then a 48-type
  continuation was generated with no old item details. SAREE continuation
  starts at 11,338, ignoring earlier gaps.
- The supplied original remains byte-for-byte unchanged.
- Shop-machine Excel/Busy/label-printer acceptance and VS 2005 IDE checks
  remain manual; no higher Visual Studio IDE was used.
