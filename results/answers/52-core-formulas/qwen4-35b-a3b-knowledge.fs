module Solution

open System.Globalization
open Given

(* --------------------------------------------------------------------------
   Simplification
   -------------------------------------------------------------------------- *)

/// Rebuilds an expression, removing every node that is not meaningful.
/// The result has the same value as the input and never more nodes than it.
let rec simplify (expression: Expression) : Expression =
    match expression with
    | Number _ | Variable _ ->
        expression
    | Sum (left, right) ->
        let left = simplify left
        let right = simplify right
        match left, right with
        | Number x, Number y -> Number (x + y)
        | Number 0, _ -> right
        | _, Number 0 -> left
        | _ -> Sum (left, right)
    | Difference (left, right) ->
        let left = simplify left
        let right = simplify right
        match left, right with
        | Number x, Number y -> Number (x - y)
        | _, Number 0 -> left
        | _ when left = right -> Number 0
        | _ -> Difference (left, right)
    | Product (left, right) ->
        let left = simplify left
        let right = simplify right
        match left, right with
        | Number x, Number y -> Number (x * y)
        | Number 0, _ | _, Number 0 -> Number 0
        | Number 1, _ -> right
        | _, Number 1 -> left
        | _ -> Product (left, right)
    | Power (root, exponent) ->
        let root = simplify root
        match root, exponent with
        | Number value, _ when exponent >= 0 -> Number (pown value exponent)
        | _, 0 -> Number 1
        | _, 1 -> root
        | _ -> Power (root, exponent)

(* --------------------------------------------------------------------------
   Differentiation
   -------------------------------------------------------------------------- *)

/// Partial derivative with respect to the given variable; every other
/// variable behaves as a constant.  The result is simplified.
let rec derive (name: string) (expression: Expression) : Expression =
    let differentiated =
        match expression with
        | Number _ ->
            Number 0
        | Variable other ->
            if other = name then Number 1 else Number 0
        | Sum (left, right) ->
            Sum (derive name left, derive name right)
        | Difference (left, right) ->
            Difference (derive name left, derive name right)
        | Product (left, right) ->
            Sum (Product (derive name left, right), Product (left, derive name right))
        | Power (root, exponent) ->
            match exponent with
            | 0 -> Number 0
            | 1 -> derive name root
            | _ ->
                Product (Number exponent,
                         Product (Power (root, exponent - 1), derive name root))
    simplify differentiated

(* --------------------------------------------------------------------------
   Formatting
   -------------------------------------------------------------------------- *)

/// Binds more tightly: the larger the number, the tighter the binding.
let private precedenceOf (expression: Expression) : int =
    match expression with
    | Sum _ | Difference _ -> 1
    | Product _ -> 2
    | Power _ -> 3
    | Number _ | Variable _ -> 4

let private textOfNumber (value: int) : string =
    let digits = value.ToString(CultureInfo.InvariantCulture)
    if value < 0 then "(" + digits + ")" else digits

let private textOfExponent (value: int) : string =
    value.ToString(CultureInfo.InvariantCulture)

/// Renders an expression, wrapping it in parentheses whenever it binds less
/// tightly than the context asks for.
let rec private render (expression: Expression) (atLeast: int) : string =
    let text =
        match expression with
        | Number value -> textOfNumber value
        | Variable name -> name
        | Sum (left, right) -> render left 1 + " + " + render right 2
        | Difference (left, right) -> render left 1 + " - " + render right 2
        | Product (left, right) -> render left 2 + " * " + render right 3
        | Power (root, exponent) -> render root 4 + "^" + textOfExponent exponent
    if precedenceOf expression < atLeast then "(" + text + ")" else text

/// The expression as text, with the fewest parentheses possible.
let format (expression: Expression) : string =
    render expression 0
