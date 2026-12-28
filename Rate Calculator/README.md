# VT Rate Calculator

Current release: **1.0.0**, displayed in the window title and heading.
Executable version metadata is maintained in `Properties\AssemblyInfo.cs`.

Standalone Windows Forms application for **Visual Studio 2005, C# 2.0 and
.NET Framework 2.0**. It does not change or depend on the label-printing
application, Crystal Reports, or installed Excel.

## VT branding

![VT calculator logo](VTCalculator.png)

`VTCalculator.ico` contains the original VT calculator logo at 16, 24, 32,
48, 64, 128 and 256 pixels. The project embeds it into the executable; the
main window also uses the embedded executable icon for its title bar and
taskbar. No external image files are needed when distributing the executable.

## Build and run

1. Open `RateCalculator.sln` in Visual Studio 2005.
2. Set `RateCalculator` as the startup project and build the solution.
3. Press F5, or run `bin\Debug\VT Rate Calculator.exe`.

From a VS 2005 command prompt:

```bat
msbuild "RateCalculator.sln" /p:Configuration=Release
"Tests\bin\Release\RateCalculator.Tests.exe"
"bin\Release\VT Rate Calculator.exe"
```

The test project is a dependency-free console runner covering workbook examples,
rounding, additions, invalid inputs, overflow, and Windows Forms input/output behavior.

## Usage

Enter the shared addition and percentage for each of **5, 6, 7 and MRP**.
In the item table, enter one **cost price per row**; use the blank bottom
row to add another item. **Press Enter after entering or changing a cost
price** to automatically calculate only that row and move to the next row.
Finishing an edit with Tab or a mouse click also calculates only that row:
**Sno. | Cost price | 5 | 6 | 7 | MRP**. The Sno. column stays narrow as the
window is resized. Each item's MRP uses that item's
calculated rate 7. The same addition/percentage rules apply to every item.

Only cost-price cells and the eight shared rule inputs are editable.
Serial numbers and calculated rates are read-only. Select cells and press
Ctrl+C to copy only the selected values, without column names. To remove an item, select its row
header and press Delete. Editing a cost price clears only that row's results.
Adding or deleting rows preserves other rows' results. Changing a shared
addition or percentage clears all results; use F2 to recalculate all items.
Press Enter within the
table to finish editing and move to the next cost-price row.

### Keyboard shortcuts

- On opening the calculator, focus starts in **5%**.
- **Enter** moves through **5% -> 6% -> 7% -> MRP%**, then to the
  **first item's cost price** beside Sno. 1 (Sno. remains read-only).
- In the item table, **Enter** commits the current cost price, automatically
  calculates only that item, and moves to the next row's cost price,
  adding rows as needed. Invalid inputs display an error instead of advancing.
- **Tab or clicking another cell/control** finishes a cost-price edit and
  recalculates only that row, regardless of how editing started. Errors are
  shown beside the row and in the status area without stealing mouse/Tab focus.
- **F2** calculates all items from any field, including an active cost-price
  edit. Normal validation still applies.
- **Clear** resets the form and returns focus to **5%**.

These shortcuts are also displayed below the table in the application.

Click **Clear** to remove every item and calculated result, reset all
addition fields to **0**, and blank all percentage fields.
Clear also cancels an in-progress cost-price edit and removes validation
messages. The empty bottom row remains available for entering new items.

Addition defaults to 0. All four percentage fields start **blank on every
launch** and must be entered by the user before calculating; no percentages
are automatically supplied or restored. All inputs are required, accept decimals using
the Windows regional decimal separator, and must be non-negative. Enter
`11` for 11%, not `0.11`; percentages above 100 are supported. The table
starts empty. The blank bottom placeholder is ignored when calculating, but
a blank cost price in an added item row is invalid. Invalid or excessively
large calculations identify the affected item and leave the entire matrix
uncalculated rather than showing partial results. Inputs are not saved
between application sessions.

## Spreadsheet calculation rules

The formulas in Sheet1 of the supplied `Calculator.xlsx` are implemented
without requiring the workbook at runtime:

```text
5   = RoundRate(cost price, addition for 5, percentage for 5)
6   = RoundRate(cost price, addition for 6, percentage for 6)
7   = RoundRate(cost price, addition for 7, percentage for 7)
MRP = RoundRate(calculated 7, addition for MRP, percentage for MRP)

RoundRate(base, addition, percentage):
    amount  = (base + addition) * (1 + percentage / 100)
    rounded = ROUND(amount, 0)       [midpoints away from zero]
    result  = CEILING(rounded / 5) * 5
```

**MRP uses the already rounded rate 7, not cost price.** Rounding to a
whole number happens before rounding upwards to a multiple of 5: 10.49
becomes 10, whereas 10.50 becomes 15. Decimal arithmetic avoids binary
floating-point artifacts in prices.

With additions of 0 and user-entered percentages of **11, 30, 35 and 110**
for 5, 6, 7 and MRP respectively, the workbook examples are:

| Cost price | 5 | 6 | 7 | MRP |
| ---: | ---: | ---: | ---: | ---: |
| 580 | 645 | 755 | 785 | 1650 |
| 410 | 455 | 535 | 555 | 1170 |
| 590 | 655 | 770 | 800 | 1680 |
| 475 | 530 | 620 | 645 | 1355 |
