module Solution

open Given

/// Bottom-up rewrite of an expression tree. Children are simplified first,
/// then the local rules are applied at the node, so one pass is enough:
/// every rule yields either a number or an already simplified subtree.
/// Every rule only removes nodes, so the result is never larger than the input.
let rec simplify (expr: Expression): Expression =
    match expr with
    | Number _ -> expr
    | Variable _ -> expr
    | Sum (left, right) ->
        let l = simplify left
        let r = simplify right
        match l, r with
        | Number a, Number b -> Number (a + b)
        | Number 0, _ -> r
        | _, Number 0 -> l
        | _ -> Sum (l, r)
    | Difference (left, right) ->
        let l = simplify left
        let r = simplify right
        match l, r with
        | Number a, Number b -> Number (a - b)
        | _, Number 0 -> l
        | _ when l = r -> Number 0
        | _ -> Difference (l, r)
    | Product (left, right) ->
        let l = simplify left
        let r = simplify right
        match l, r with
        | Number a, Number b -> Number (a * b)
        | Number 0, _ | _, Number 0 -> Number 0
        | Number 1, _ -> r
        | _, Number 1 -> l
        | _ -> Product (l, r)
    | Power (baseExpr, exponent) ->
        let b = simplify baseExpr
        if exponent = 0 then Number 1       // a^0 = 1 for every a
        elif exponent = 1 then b
        else
            match b with
            | Number a -> Number (pown a exponent)
            | _ -> Power (b, exponent)

/// Derivative before simplification.
let rec deriv (name: string) (expr: Expression): Expression =
    match expr with
    | Number _ -> Number 0
    | Variable v -> if v = name then Number 1 else Number 0
    | Sum (a, b) -> Sum (deriv name a, deriv name b)
    | Difference (a, b) -> Difference (deriv name a, deriv name b)
    | Product (a, b) -> Sum (Product (deriv name a, b), Product (a, deriv name b))
    | Power (a, n) ->
        if n = 0 then Number 0              // constant 1
        else Product (Product (Number n, Power (a, n - 1)), deriv name a)

/// Derivative with respect to the named variable, simplified.
let derive (name: string) (expr: Expression): Expression =
    simplify (deriv name expr)

/// Text form of an expression. Binding strengths:
/// 0 additive (+ -), 1 multiplicative (*), 2 power (^), 3 atoms.
/// A subexpression is parenthesized when it binds more weakly than its
/// context requires; because the operators read from the left, a right
/// operand needs one more level of strength than a left operand.
let format (expr: Expression): string =
    let rec go prec e =
        let parens p text = if p < prec then "(" + text + ")" else text
        match e with
        | Number n -> if n < 0 then "(" + string n + ")" else string n
        | Variable v -> v
        | Sum (a, b) -> parens 0 (go 0 a + " + " + go 1 b)
        | Difference (a, b) -> parens 0 (go 0 a + " - " + go 1 b)
        | Product (a, b) -> parens 1 (go 1 a + " * " + go 2 b)
        | Power (a, n) -> parens 2 (go 3 a + "^" + string n)
    go 0 expr
