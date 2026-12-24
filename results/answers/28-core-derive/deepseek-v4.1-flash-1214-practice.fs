module Solution

open Given

let rec simplify (expr: Expression) : Expression =
    match expr with
    | Number n -> Number n
    | Variable v -> Variable v
    | Sum (a, b) ->
        let a = simplify a
        let b = simplify b
        match a, b with
        | Number x, Number y -> Number (x + y)
        | Number 0, _ -> b
        | _, Number 0 -> a
        | _ -> Sum (a, b)
    | Difference (a, b) ->
        let a = simplify a
        let b = simplify b
        match a, b with
        | Number x, Number y -> Number (x - y)
        | _, Number 0 -> a
        | _ when a = b -> Number 0
        | _ -> Difference (a, b)
    | Product (a, b) ->
        let a = simplify a
        let b = simplify b
        match a, b with
        | Number x, Number y -> Number (x * y)
        | Number 0, _ | _, Number 0 -> Number 0
        | Number 1, _ -> b
        | _, Number 1 -> a
        | _ -> Product (a, b)
    | Power (a, n) ->
        let a = simplify a
        match n with
        | 0 -> Number 1
        | 1 -> a
        | _ ->
            match a with
            | Number x -> Number (pown x n)
            | _ -> Power (a, n)

let rec private deriveRaw (name: string) (expr: Expression) : Expression =
    match expr with
    | Number _ -> Number 0
    | Variable v -> if v = name then Number 1 else Number 0
    | Sum (a, b) -> Sum (deriveRaw name a, deriveRaw name b)
    | Difference (a, b) -> Difference (deriveRaw name a, deriveRaw name b)
    | Product (a, b) ->
        Sum (Product (deriveRaw name a, b), Product (a, deriveRaw name b))
    | Power (a, n) ->
        if n = 0 then
            Number 0
        else
            Product (Product (Number n, Power (a, n - 1)), deriveRaw name a)

let derive (name: string) (expr: Expression) : Expression =
    simplify (deriveRaw name expr)

let rec format (expr: Expression) : string =
    match expr with
    | Number n -> if n < 0 then "(" + string n + ")" else string n
    | Variable v -> v
    | Sum (a, b) -> formatChild a 1 false + " + " + formatChild b 1 true
    | Difference (a, b) -> formatChild a 1 false + " - " + formatChild b 1 true
    | Product (a, b) -> formatChild a 2 false + " * " + formatChild b 2 true
    | Power (a, n) ->
        let baseText =
            match a with
            | Number k -> if k < 0 then "(" + string k + ")" else string k
            | Variable v -> v
            | _ -> "(" + format a + ")"
        baseText + "^" + string n

and formatChild (child: Expression) (parentPrec: int) (isRight: bool) : string =
    let p =
        match child with
        | Sum _ | Difference _ -> 1
        | Product _ -> 2
        | Power _ -> 3
        | Number _ | Variable _ -> 4
    let needParens = if isRight then p <= parentPrec else p < parentPrec
    if needParens then "(" + format child + ")" else format child
