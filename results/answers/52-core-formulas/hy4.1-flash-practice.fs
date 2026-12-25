module Solution

open Given

type private Canon =
    | CNum of int
    | CVar of string
    | CSum of Canon list
    | CProd of Canon list
    | CDiff of Canon * Canon
    | CPow of Canon * int

let rec private canon expr =
    match expr with
    | Number n -> CNum n
    | Variable v -> CVar v
    | Sum _ -> CSum (List.sort (sumTerms [] expr))
    | Product _ -> CProd (List.sort (prodFactors [] expr))
    | Difference (a, b) -> CDiff (canon a, canon b)
    | Power (b, e) -> CPow (canon b, e)
and private sumTerms acc expr =
    match expr with
    | Sum (a, b) -> sumTerms (sumTerms acc a) b
    | _ -> canon expr :: acc
and private prodFactors acc expr =
    match expr with
    | Product (a, b) -> prodFactors (prodFactors acc a) b
    | _ -> canon expr :: acc

let private intPow (a: int) (n: int) : int =
    let rec loop acc b k =
        if k = 0 then acc
        elif k % 2 = 1 then loop (acc * b) (b * b) (k / 2)
        else loop acc (b * b) (k / 2)
    loop 1 a n

let rec simplify expr =
    match expr with
    | Number _ | Variable _ -> expr
    | Sum (a, b) ->
        let a = simplify a
        let b = simplify b
        match a, b with
        | Number x, Number y -> Number (x + y)
        | Number 0, y -> y
        | x, Number 0 -> x
        | _ -> Sum (a, b)
    | Difference (a, b) ->
        let a = simplify a
        let b = simplify b
        match a, b with
        | Number x, Number y -> Number (x - y)
        | x, Number 0 -> x
        | _ when a = b || canon a = canon b -> Number 0
        | _ -> Difference (a, b)
    | Product (a, b) ->
        let a = simplify a
        let b = simplify b
        match a, b with
        | Number x, Number y -> Number (x * y)
        | Number 0, _ -> Number 0
        | _, Number 0 -> Number 0
        | Number 1, y -> y
        | x, Number 1 -> x
        | _ -> Product (a, b)
    | Power (_, 0) -> Number 1
    | Power (b, 1) -> simplify b
    | Power (b, n) ->
        let b = simplify b
        match b with
        | Number x -> Number (intPow x n)
        | _ -> Power (b, n)

let rec private derivativeCore var expr =
    match expr with
    | Number _ -> Number 0
    | Variable v -> if v = var then Number 1 else Number 0
    | Sum (a, b) -> Sum (derivativeCore var a, derivativeCore var b)
    | Difference (a, b) -> Difference (derivativeCore var a, derivativeCore var b)
    | Product (a, b) ->
        Sum (Product (derivativeCore var a, b), Product (a, derivativeCore var b))
    | Power (_, 0) -> Number 0
    | Power (Number _, _) -> Number 0
    | Power (b, 1) -> derivativeCore var b
    | Power (b, n) ->
        Product (Product (Number n, Power (b, n - 1)), derivativeCore var b)

let derive var expr =
    let e = simplify expr
    simplify (derivativeCore var e)

let private precedence expr =
    match expr with
    | Sum _ | Difference _ -> 1
    | Product _ -> 2
    | Power _ -> 3
    | Number _ | Variable _ -> 4

let rec private emit minPrec expr =
    let p = precedence expr
    let text =
        match expr with
        | Number n -> if n < 0 then "(" + string n + ")" else string n
        | Variable v -> v
        | Sum (a, b) -> emit p a + " + " + emit (p + 1) b
        | Difference (a, b) -> emit p a + " - " + emit (p + 1) b
        | Product (a, b) -> emit p a + " * " + emit (p + 1) b
        | Power (b, e) -> emit (p + 1) b + "^" + string e
    if p < minPrec then "(" + text + ")" else text

let format expr = emit 0 expr
