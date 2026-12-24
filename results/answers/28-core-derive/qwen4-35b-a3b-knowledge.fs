module Solution

open Given

// ---------------------------------------------------------------------------
// Simplification
// ---------------------------------------------------------------------------

let rec private simplifyNode (expression: Expression) : Expression =
    match expression with
    | Number _ | Variable _ -> expression
    | Sum (left, right) ->
        let left = simplifyNode left
        let right = simplifyNode right
        match left, right with
        | Number m, Number n -> Number (m + n)
        | Number 0, _ -> left
        | _, Number 0 -> left
        | _ -> Sum (left, right)
    | Difference (left, right) ->
        let left = simplifyNode left
        let right = simplifyNode right
        match left, right with
        | Number m, Number n -> Number (m - n)
        | _, Number 0 -> left
        | _ when left = right -> Number 0
        | _ -> Difference (left, right)
    | Product (left, right) ->
        let left = simplifyNode left
        let right = simplifyNode right
        match left, right with
        | Number m, Number n -> Number (m * n)
        | Number 0, _ -> Number 0
        | _, Number 0 -> Number 0
        | Number 1, _ -> left
        | _, Number 1 -> left
        | _ -> Product (left, right)
    | Power (baseExpr, exponent) ->
        let baseExpr = simplifyNode baseExpr
        match exponent, baseExpr with
        | 0, _ -> Number 1
        | 1, _ -> baseExpr
        | _, Number value -> Number (pown value exponent)
        | _ -> Power (baseExpr, exponent)

/// Returns an expression with the same value for every assignment of the
/// variables, with every listed pattern removed.
let simplify (expression: Expression) : Expression =
    simplifyNode expression

// ---------------------------------------------------------------------------
// Differentiation
// ---------------------------------------------------------------------------

let rec private deriveNode (name: string) (expression: Expression) : Expression =
    match expression with
    | Number _ -> Number 0
    | Variable variable -> if variable = name then Number 1 else Number 0
    | Sum (left, right) -> Sum (deriveNode name left, deriveNode name right)
    | Difference (left, right) ->
        Difference (deriveNode name left, deriveNode name right)
    | Product (left, right) ->
        Sum (Product (deriveNode name left, right), Product (left, deriveNode name right))
    | Power (baseExpr, exponent) ->
        if exponent = 0 then
            Number 0
        else
            Product (Product (Number exponent, Power (baseExpr, exponent - 1)), deriveNode name baseExpr)

/// The derivative with respect to `name`; every other variable is constant.
let derive (name: string) (expression: Expression) : Expression =
    deriveNode name expression |> simplifyNode

// ---------------------------------------------------------------------------
// Rendering
// ---------------------------------------------------------------------------

/// Binding strength of a node: the larger, the more tightly it binds.
let private precedence (expression: Expression) : int =
    match expression with
    | Number _ | Variable _ -> 4
    | Power _ -> 3
    | Product _ -> 2
    | Sum _ | Difference _ -> 1

/// Renders `expression` as an operand of an operator with binding strength
/// `level`; `isRight` marks the right hand operand, which is read to the
/// right and therefore binds less loosely than its operator.
let rec private render (level: int) (isRight: bool) (expression: Expression) : string =
    let body =
        match expression with
        | Number value ->
            if value < 0 then "(" + value.ToString() + ")" else value.ToString()
        | Variable name -> name
        | Sum (left, right) -> render 1 false left + " + " + render 1 true right
        | Difference (left, right) -> render 1 false left + " - " + render 1 true right
        | Product (left, right) -> render 2 false left + " * " + render 2 true right
        | Power (baseExpr, exponent) ->
            let baseText =
                match baseExpr with
                | Power _ -> "(" + render 3 false baseExpr + ")"
                | _ -> render 3 false baseExpr
            baseText + "^" + exponent.ToString()
    let own = precedence expression
    if own < level || (isRight && own = level) then "(" + body + ")" else body

/// Renders an expression as text, adding parentheses only where the text
/// would otherwise be read as a different tree.
let format (expression: Expression) : string =
    render 0 false expression
