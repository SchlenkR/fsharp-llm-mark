module Solution

open Given

let rec simplify (e: Expression) : Expression =
    match e with
    | Number n -> Number n
    | Variable v -> Variable v
    | Sum (a, b) ->
        let sa, sb = simplify a, simplify b
        match sa, sb with
        | Number x, Number y -> Number (x + y)
        | _, Number 0 -> sa
        | Number 0, _ -> sb
        | _ -> Sum (sa, sb)
    | Difference (a, b) ->
        let sa, sb = simplify a, simplify b
        match sa, sb with
        | Number x, Number y -> Number (x - y)
        | _, Number 0 -> sa
        | _ when sa = sb -> Number 0
        | _ -> Difference (sa, sb)
    | Product (a, b) ->
        let sa, sb = simplify a, simplify b
        match sa, sb with
        | Number x, Number y -> Number (x * y)
        | Number 0, _ | _, Number 0 -> Number 0
        | Number 1, _ -> sb
        | _, Number 1 -> sa
        | _ -> Product (sa, sb)
    | Power (a, e) ->
        let sa = simplify a
        match e, sa with
        | 0, _ -> Number 1
        | 1, _ -> sa
        | _, Number n -> Number (pown n e)
        | _ -> Power (sa, e)

let rec derive (name: string) (e: Expression) : Expression =
    let d = derive name
    match e with
    | Number _ -> Number 0
    | Variable v -> if v = name then Number 1 else Number 0
    | Sum (a, b) -> Sum (d a, d b)
    | Difference (a, b) -> Difference (d a, d b)
    | Product (a, b) -> Sum (Product (d a, b), Product (a, d b))
    | Power (a, e) ->
        match e with
        | 0 -> Number 0
        | 1 -> d a
        | n -> Product (Product (Number n, Power (a, n - 1)), d a)
    |> simplify

let prec = function
    | Sum _ | Difference _ -> 1
    | Product _ -> 2
    | Power _ -> 3
    | _ -> 4

let rec format (e: Expression) : string =
    let side p x = if prec x < p then "(" + format x + ")" else format x
    let sideR p x = if prec x <= p then "(" + format x + ")" else format x
    let base x =
        match x with
        | Power _ -> "(" + format x + ")"
        | _ -> side 3 x
    match e with
    | Number n -> if n < 0 then "(" + string n + ")" else string n
    | Variable v -> v
    | Sum (a, b) -> side 1 a + " + " + sideR 1 b
    | Difference (a, b) -> side 1 a + " - " + sideR 1 b
    | Product (a, b) -> side 2 a + " * " + sideR 2 b
    | Power (a, e) -> base a + "^" + string e
