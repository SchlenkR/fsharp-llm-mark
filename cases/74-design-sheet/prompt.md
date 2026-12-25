Write the core of a small spreadsheet: the types Cell and Sheet with a module each.

- Cell.tryParse takes a text and returns a Cell option. A cell is one letter A to Z followed by one digit 1 to 9, for example B7. Everything else is None.
- Sheet.empty has no content.
- Sheet.edit takes a cell, the text somebody typed into it, and a sheet. It returns a Result with the new sheet or a Problem. The sheet passed in stays as it was.
- Sheet.value takes a cell and a sheet and returns the current value as an int. A cell without content has the value 0. Values follow later changes of the cells they refer to.

All arguments are curried. The text is either a number, with an optional minus sign followed by digits, or a formula. A formula is = followed by one or more terms joined by +. A term is a cell or a number without a sign, for example =A1+B2+10. Neither contains spaces.

The problems of Sheet.edit:

- Unreadable if the text is neither a number nor a formula.
- Cycle if the cell would depend on itself, directly or through other cells.

All values fit into an int. A number that does not fit is unreadable. Other files get a Cell only from Cell.tryParse and a Sheet only from the functions above. They can neither build nor change one in another way. The text is parsed once, when it is typed. The representation is up to you.

This file is compiled before yours. Open it and do not repeat its types:

```fsharp
module Given

type Problem =
    | Unreadable
    | Cycle
```
