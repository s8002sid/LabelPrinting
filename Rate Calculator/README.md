# VT Rate Calculator

Current release: **1.2.3**, displayed in the window title and heading.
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
price** to automatically calculate only that row and move to **Stock**.
Finishing an edit with Tab or a mouse click also calculates only that row:
**Sno. | Cost price | 5 | 6 | 7 | MRP | Stock**. The Sno. column stays narrow as the
window is resized. Each item's MRP uses that item's
calculated rate 7. The same addition/percentage rules apply to every item.

Only cost-price cells, Stock cells, and the eight shared rule inputs are editable.
Stock is optional and is preserved when prices/rules are recalculated.
Serial numbers and calculated rates are read-only. Select cells and press
Ctrl+C to copy only the selected values, without column names. To remove an item, select its row
header and press Delete. Editing a cost price clears only that row's results.
Adding or deleting rows preserves other rows' results. Changing a shared
addition or percentage clears all results; use F2 to recalculate all items.
Press Enter in Stock to finish editing and move to the next cost-price row;
this also works when Stock is empty.

### Copy for Busy

Select the calculated rate cells from **one item row**, then click
**Copy for Busy**. The selected values are copied vertically, in
5 / 6 / 7 / MRP column order, without headers, cost price, Sno., or Stock.
Selecting an entire row also works; only its rates are copied.
For example, selecting 645, 755, 785 and 1650 copies:

```text
645
755
785
1650
```

Multiple rows or blank/uncalculated selected rates display an error and
leave the clipboard unchanged. Normal Ctrl+C still copies horizontally.

### Keyboard shortcuts

- On opening the calculator, focus starts in **5%**.
- **Enter** moves through **5% -> 6% -> 7% -> MRP%**, then to the
  **first item's cost price** beside Sno. 1 (Sno. remains read-only).
- In the item table, **Enter** commits the current cost price, automatically
  calculates only that item, and moves to **Stock in the same row**.
  **Enter in Stock** moves to the next row's cost price, adding rows as needed.
  Blank Stock is allowed. Invalid prices display an error instead of advancing.
- **Tab** follows the same sequence. **Shift+Tab** moves backward:
  Stock -> same row's Cost price -> previous row's Stock. From the first
  cost price it returns to MRP%, then backward through the percentages.
- **Tab or clicking another cell/control** finishes a cost-price edit and
  recalculates only that row, regardless of how editing started. Errors are
  shown beside the row and in the status area without stealing mouse/Tab focus.
- **F2** calculates all items from any field, including an active cost-price
  edit. Normal validation still applies.
- **Clear** resets the form and returns focus to **5%**.

These shortcuts are also displayed below the table in the application.

Click **Clear** to remove every item, Stock entry, and calculated result, reset all
addition fields to **0**, and blank all percentage fields.
Clear also cancels an in-progress cost-price edit and removes validation
messages. The empty bottom row remains available for entering new items.

Addition defaults to 0. All four percentage fields start **blank on every
launch** and must be entered by the user before calculating; no percentages
are automatically supplied or restored. All price/rule inputs are required, accept decimals using
the Windows regional decimal separator, and must be non-negative. Enter
`11` for 11%, not `0.11`; percentages above 100 are supported. The table
starts empty. The blank bottom placeholder is ignored when calculating, but
a blank cost price in an added item row is invalid. Invalid or excessively
large calculations identify the affected item and leave the entire matrix
uncalculated rather than showing partial results. Inputs are not saved
between application sessions.

## Spreadsheet calculation rules

The base formulas in Sheet1 of the supplied `Calculator.xlsx` are implemented
without requiring the workbook at runtime, with the additional 7/MRP price-ending rules:

```text
5   = RoundRate(cost price, addition for 5, percentage for 5)
6   = RoundRate(cost price, addition for 6, percentage for 6)
7   = AdjustedRate(cost price, addition for 7, percentage for 7)
MRP = AdjustedRate(calculated 7, addition for MRP, percentage for MRP)

RoundRate(base, addition, percentage):
    amount  = (base + addition) * (1 + percentage / 100)
    rounded = ROUND(amount, 0)       [midpoints away from zero]
    result  = CEILING(rounded / 5) * 5
    if result >= 100 and result MOD 100 is 0: result = result - 1

AdjustedRate(base, addition, percentage):
    rounded = ROUND((base + addition) * (1 + percentage / 100), 0)
    ending  = rounded MOD 100
    if ending is 99: return rounded
    if rounded > 100 and ending is 00-09: return rounded - ending - 1
    if rounded > 100 and ending is 10-24: return rounded - ending + 25
    result = CEILING(rounded / 5) * 5
    if result >= 100 and result MOD 100 is 0: return result - 1
    otherwise: return result
```

**MRP uses the already rounded rate 7, not cost price.** Rounding to a
whole number happens before rounding upwards to a multiple of 5: 10.49
becomes 10, whereas 10.50 becomes 15. Decimal arithmetic avoids binary
floating-point artifacts in prices. For 7/MRP the ending is checked **before**
the multiple-of-5 step, allowing 105 -> 99, 202 -> 199, 1107 -> 1099,
110 -> 125, 111 -> 125, 216 -> 225 and 1121 -> 1125. Prices ending in
99 are preserved, including 99 itself, so MRP with zero markup does not
turn rate 7's 99 into 100. If normal rounding reaches a whole hundred,
**all four rates** use the preceding 99: 96 -> 99, 100 -> 99 and 196 -> 199.
For 5/6, only this whole-hundred correction is applied; the special
00-09 / 10-24 rules remain limited to 7/MRP.
For example, 101 -> 105 and 201 -> 205 in 5/6: values above a hundred
retain normal rounding unless they land on the next whole hundred.

With all additions and percentages at 0: cost price **110** yields
**5=110, 6=110, 7=125, MRP=125**; cost price **109** yields
**5=110, 6=110, 7=99, MRP=99**.

With additions of 0 and user-entered percentages of **11, 30, 35 and 110**
for 5, 6, 7 and MRP respectively, the original workbook inputs now produce
(rate 7 for cost price 590 reflects the new whole-hundred rule):

| Cost price | 5 | 6 | 7 | MRP |
| ---: | ---: | ---: | ---: | ---: |
| 580 | 645 | 755 | 785 | 1650 |
| 410 | 455 | 535 | 555 | 1170 |
| 590 | 655 | 770 | 799 | 1680 |
| 475 | 530 | 620 | 645 | 1355 |

## Test the new price-ending rules

Set all additions to **0** and percentages **5=0, 6=0, 7=0, MRP=110**.
Enter these cost prices; press Enter to see rates and move to Stock, then
enter Stock or leave it blank and press Enter to enter the next item.

| Cost price | 5 | 6 | 7 | MRP |
| ---: | ---: | ---: | ---: | ---: |
| 50 | 50 | 50 | 50 | 99 |
| 55 | 55 | 55 | 55 | 125 |
| 105 | 105 | 105 | 99 | 199 |
| 111 | 115 | 115 | 125 | 265 |
| 202 | 205 | 205 | 199 | 425 |
| 216 | 220 | 220 | 225 | 475 |
| 1107 | 1110 | 1110 | 1099 | 2299 |
| 1121 | 1125 | 1125 | 1125 | 2365 |
