Work with formulas. An Expression is a tree of whole numbers, variables, sums, differences, products and powers. Exponents are never negative. a ^ 0 is 1 for every a. Write three functions.

simplify takes an expression and returns one with the same value for all values of the variables. None of the following may be left anywhere in the result:

- a sum, difference or product of two numbers, or a power of a number,
- adding or subtracting 0 on the right, adding 0 on the left,
- multiplying by 0 or 1 on either side,
- a difference of two equal expressions,
- the exponents 0 and 1.

The result never has more nodes than the input.

derive takes the name of a variable and an expression as curried arguments and returns the derivative with respect to this variable. All other variables are constants. The result is simplified.

format returns an expression as text. An example is `(x + 2) * y^3 - 4`.

- + - * have one space on each side, ^ has none.
- ^ binds most tightly, then *, then + and - with equal strength. Operators of equal strength are read from the left.
- Parentheses stand only where the text would otherwise be read as a different tree. So Sum (a, Sum (b, c)) is `a + (b + c)`, and Sum (Sum (a, b), c) is `a + b + c`. A power as the base of a power is always in parentheses.
- A negative number is always in parentheses.

This file is compiled before yours. Open it and do not repeat its types:

```fsharp
module Given

type Expression =
    | Number of int
    | Variable of string
    | Sum of Expression * Expression
    | Difference of Expression * Expression
    | Product of Expression * Expression
    | Power of Expression * exponent: int
```
