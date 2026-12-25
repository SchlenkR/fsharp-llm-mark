module Given

type Expression =
    | Number of int
    | Variable of string
    | Sum of Expression * Expression
    | Difference of Expression * Expression
    | Product of Expression * Expression
    | Power of Expression * exponent: int
