Build the core of a tiny spreadsheet. Implement run taking a list of command lines and returning one reply string per line. Every call starts with an empty sheet. No I/O. Tokens are separated by exactly one space. A cell is one letter A to Z followed by one digit 1 to 9, for example B7.

- SET cell content stores the content and replies OK. The content is either a number, with an optional minus sign followed by digits, or a formula. A formula is = followed by one or more terms joined by +. A term is a cell or a number without a sign, for example =A1+B2+10. It contains no spaces.
- GET cell replies with the current value of the cell. A cell without content has the value 0. Values follow later changes of the cells they refer to.
- If a SET would make a cell depend on itself, directly or through other cells, reply CYCLE and leave the sheet unchanged.
- All other lines reply INVALID and leave the sheet unchanged.

Numbers fit into a 32-bit signed integer, as do all values. Design the internal types and functions yourself.
