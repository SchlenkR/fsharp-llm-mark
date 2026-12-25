Write a filter language for table rows with FParsec 1.1.1. An example: `price < 20 and not (color = 'red' or sold = 1)`.

parse takes a text and returns a Result with a Filter or the message of FParsec.

- A comparison is a field name, one of the operators = < > and a literal.
- A field name is one or more lowercase letters a to z. and, or and not are reserved words, but a name may begin with one of them, such as order.
- A literal is a whole number that fits into an int, with an optional minus sign, or a text in single quotes. A text may be empty and holds any character but a single quote. Decimal digits only, no plus sign.
- not binds tighter than and, and binds tighter than or. and and or are left-associative. not can be repeated. Parentheses group.
- Spaces are allowed at the start, at the end and between all parts. Spaces inside quotes belong to the text. Anything left over is an error.

matches takes a Filter and a row of type Map<string, Literal> as curried arguments and returns Result<bool, FilterError>.

- Two numbers or two texts are compared, texts ordinally. Comparing a number with a text gives TypeMismatch, a field that is not in the row gives UnknownField.
- The left side is evaluated first. The right side of and and or is evaluated only if the left side does not decide the result. The first error ends the evaluation.

More cases will be added to Filter and to Comparison. matches must then cause a compiler warning for the missing case.

This file is compiled before yours. Open it and do not repeat its types:

```fsharp
module Given

[<RequireQualifiedAccess>]
type Literal =
    | Number of int
    | Text of string

type Comparison =
    | Equal
    | Less
    | Greater

type Filter =
    | Compare of field: string * Comparison * Literal
    | Not of Filter
    | And of Filter * Filter
    | Or of Filter * Filter

type FilterError =
    | UnknownField of string
    | TypeMismatch of field: string
```
