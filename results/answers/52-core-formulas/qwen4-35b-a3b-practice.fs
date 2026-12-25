module Solution

open Given

(* ----------------------------------------------------------------------
   Simplification

   Every rule removes nodes (it never creates a new node around them),
   so a single bottom-up pass already reaches a normal form: the result
   never has more nodes than the input and nothing forbidden is left.
   ---------------------------------------------------------------------- *)

/// Whole-number power, used to fold a power whose base is a number.
let private power (value: int) (exponent: int) : int =
    let rec loop acc e =
        if e <= 0 then acc else loop (acc * value) (e - 1)
    loop 1 exponent

/// An expression with the same value, free of the patterns that are
/// not allowed to remain.
let rec simplify (expression: Expression) : Expression =
    match expression with
    | Number _ | Variable _ -> expression
    | Sum (a, b) ->
        let a, b = simplify a, simplify b
        match a, b with
        | Number m, Number n -> Number (m + n)
        | Number 0, _ -> b
        | _, Number 0 -> a
        | _ -> Sum (a, b)
    | Difference (a, b) ->
        let a, b = simplify a, simplify b
        match a, b with
        | Number m, Number n -> Number (m - n)
        | _, Number 0 -> a
        | _ when a = b -> Number 0
        | _ -> Difference (a, b)
    | Product (a, b) ->
        let a, b = simplify a, simplify b
        match a, b with
        | Number m, Number n -> Number (m * n)
        | Number 0, _ | _, Number 0 -> Number 0
        | Number 1, _ -> b
        | _, Number 1 -> a
        | _ -> Product (a, b)
    | Power (a, exponent) ->
        let a = simplify a
        match exponent with
        | 0 -> Number 1
        | 1 -> a
        | _ ->
            match a with
            | Number n -> Number (power n exponent)
            | _ -> Power (a, exponent)

(* ----------------------------------------------------------------------
   Differentiation

   d/dv of a sum and of a difference is taken term by term, of a product
   by the product rule, of a power by the power rule; numbers and the
   other variables are constants.
   ---------------------------------------------------------------------- *)

let rec private differentiate (name: string) (expression: Expression) : Expression =
    match expression with
    | Number _ -> Number 0
    | Variable v -> if v = name then Number 1 else Number 0
    | Sum (a, b) -> Sum (differentiate name a, differentiate name b)
    | Difference (a, b) -> Difference (differentiate name a, differentiate name b)
    | Product (a, b) -> Sum (Product (differentiate name a, b), Product (a, differentiate name b))
    | Power (a, exponent) ->
        match exponent with
        | 0 -> Number 0
        | _ -> Product (Number exponent, Product (Power (a, exponent - 1), differentiate name a))

/// The derivative with respect to a variable, simplified.
let derive (name: string) (expression: Expression) : Expression =
    differentiate name expression |> simplify

(* ----------------------------------------------------------------------
   Formatting

   Precedence: ^ binds most tightly, then *, then + and - which share
   one strength and are read from the left.  Parentheses appear only
   where the text would otherwise be read as another tree; a power used
   as a base of a power and every negative number are always parenthesised.
   ---------------------------------------------------------------------- *)

/// 1 for the additive operators, 2 for the product, 3 for the rest.
let private strength (expression: Expression) : int =
    match expression with
    | Sum _ | Difference _ -> 1
    | Product _ -> 2
    | Power _ | Number _ | Variable _ -> 3

/// A number, in parentheses when it is negative.
let private literal (n: int) : string =
    if n < 0 then "(" + string n + ")" else string n

let rec private text (expression: Expression) : string =
    match expression with
    | Number n -> literal n
    | Variable name -> name
    | Sum (a, b) ->
        // the left operand is read first, so it never needs parentheses
        let right = text b
        text a + " + " + (if strength b = 1 then "(" + right + ")" else right)
    | Difference (a, b) ->
        let right = text b
        text a + " - " + (if strength b = 1 then "(" + right + ")" else right)
    | Product (a, b) ->
        let left, right = text a, text b
        (if strength a < 2 then "(" + left + ")" else left)
        + " * "
        + (if strength b <= 2 then "(" + right + ")" else right)
    | Power (a, exponent) ->
        let baseText = text a
        let baseText =
            match a with
            | Sum _ | Difference _ | Product _ | Power _ -> "(" + baseText + ")"
            | _ -> baseText
        baseText + "^" + literal exponent

/// An expression as text.
let format (expression: Expression) : string = text expression
