open Given

let x, y = Variable "x", Variable "y"

equal "(x + 2) * y^3 - 4" Contract.text
equal x Contract.short
equal "y^3" Contract.slope

equal
    ["x - (y - 1)"; "x - y - 1"; "x * (y * 2)"; "x * y * 2"; "(x + y)^2"; "(x^2)^3"; "(-3) + x"; "x - (-1)"; "(-2)^2"; "x * y^2 + 1"]
    (List.map format [
        Difference (x, Difference (y, Number 1))
        Difference (Difference (x, y), Number 1)
        Product (x, Product (y, Number 2))
        Product (Product (x, y), Number 2)
        Power (Sum (x, y), 2)
        Power (Power (x, 2), 3)
        Sum (Number -3, x)
        Difference (x, Number -1)
        Power (Number -2, 2)
        Sum (Product (x, Power (y, 2)), Number 1)
    ])

equal (Number 0) (simplify (Product (Sum (x, y), Difference (Number 2, Number 2))))

// The LLM does not see the checks from here on.

equal (Number 0) (simplify (Difference (Sum (x, Number 0), Product (x, Number 1))))
equal (Number 1) (simplify (Power (Product (x, Number 5), 0)))
equal (Number 81) (simplify (Power (Sum (Number 1, Number 2), 4)))
equal (Number 0) (derive "x" (Power (y, 2)))
equal (Number 1) (derive "x" x)

let rec value (values: Map<string, bigint>) expression =
    let value = value values
    match expression with
    | Number number -> bigint number
    | Variable name -> values[name]
    | Sum (a, b) -> value a + value b
    | Difference (a, b) -> value a - value b
    | Product (a, b) -> value a * value b
    | Power (a, exponent) -> bigint.Pow (value a, exponent)

let rec nodes expression =
    expression :: (match expression with
                   | Number _ | Variable _ -> []
                   | Sum (a, b) | Difference (a, b) | Product (a, b) -> nodes a @ nodes b
                   | Power (a, _) -> nodes a)

let isLeftOver expression =
    match expression with
    | Sum (Number _, Number _) | Difference (Number _, Number _) | Product (Number _, Number _) | Power (Number _, _)
    | Sum (_, Number 0) | Difference (_, Number 0) | Sum (Number 0, _)
    | Product (_, Number (0 | 1)) | Product (Number (0 | 1), _)
    | Power (_, (0 | 1)) -> true
    | Difference (a, b) -> a = b
    | _ -> false

let rec anyExpression depth (random: Random) =
    let next () = anyExpression (depth - 1) random
    match random.Next(if depth = 0 then 3 else 8) with
    | 0 -> Number (random.Next(-2, 4))
    | 1 -> x
    | 2 -> y
    | 3 -> Sum (next (), next ())
    | 4 -> Difference (next (), next ())
    | 5 | 6 -> Product (next (), next ())
    | _ -> Power (next (), random.Next 4)

let settings = [for a in [-2; 0; 1; 3] do for b in [-1; 0; 2] do Map ["x", bigint a; "y", bigint b]]
let sameValue a b = for values in settings do equal (value values a) (value values b)
let isClean expression = equal [] (nodes expression |> List.filter isLeftOver)

samples 400 (anyExpression 3) (fun expression ->
    let short = simplify expression
    sameValue expression short
    isClean short
    equal true ((nodes short).Length <= (nodes expression).Length)
    isClean (derive "x" expression))

/// The slope of a polynomial, found without any rule for derivatives: the linear part at x + h.
let rec dual expression at =
    match expression with
    | Number number -> bigint number, 0I
    | Variable name -> Map.find name at, (if name = "x" then 1I else 0I)
    | Sum (a, b) -> let (a, da), (b, db) = dual a at, dual b at in a + b, da + db
    | Difference (a, b) -> let (a, da), (b, db) = dual a at, dual b at in a - b, da - db
    | Product (a, b) -> let (a, da), (b, db) = dual a at, dual b at in a * b, da * b + a * db
    | Power (a, exponent) -> List.replicate exponent a |> List.fold (fun product it -> Product (product, it)) (Number 1) |> fun it -> dual it at

samples 200 (anyExpression 2) (fun expression ->
    for values in settings do
        equal (snd (dual expression values)) (value values (derive "x" expression)))

/// Reads a formula back, None if the text is none.
let read (text: string) =
    let mutable at = 0
    let next () = if at < text.Length then text[at] else ' '

    let accept (part: string) =
        let found = String.CompareOrdinal(text, at, part, 0, part.Length) = 0
        if found then at <- at + part.Length
        found

    let digits () =
        let start = at
        while Char.IsAsciiDigit (next ()) do at <- at + 1
        int text[start .. at - 1]

    let rec sum () =
        let mutable left = product ()
        let mutable reading = true

        while reading do
            if accept " + " then left <- Sum (left, product ())
            elif accept " - " then left <- Difference (left, product ())
            else reading <- false

        left

    and product () =
        let mutable left = power ()
        while accept " * " do left <- Product (left, power ())
        left

    and power () =
        let operand = atom ()
        if accept "^" then Power (operand, digits ()) else operand

    and atom () =
        if accept "(-" then
            let number = digits ()
            if accept ")" then Number -number else failwith "Expected )"
        elif accept "(" then
            let inner = sum ()
            if accept ")" then inner else failwith "Expected )"
        elif Char.IsAsciiLetter (next ()) then
            at <- at + 1
            Variable (string text[at - 1])
        else
            Number (digits ())

    try
        let found = sum ()
        if at = text.Length then Some found else None
    with _ -> None

let withoutPair (text: string) start =
    let depths = text[start..] |> Seq.scan (fun depth it -> match it with '(' -> depth + 1 | ')' -> depth - 1 | _ -> depth) 0 |> Seq.tail
    text.Remove(start + Seq.findIndex ((=) 0) depths, 1).Remove(start, 1)

for text, expression in
    ["(x * y)^2", Power (Product (x, y), 2)
     "x * (y + 1)", Product (x, Sum (y, Number 1))
     "x + (y + 1)", Sum (x, Sum (y, Number 1))
     "x + (y - 1)", Sum (x, Difference (y, Number 1))
     "x * y + 1", Sum (Product (x, y), Number 1)] do
    equal text (format expression)

// The text reads back as the same tree, and no pair of parentheses can be left out.
samples 300 (anyExpression 3) (fun expression ->
    let text = format expression
    equal (text, Some expression) (text, read text)

    for start in text |> Seq.indexed |> Seq.filter (snd >> (=) '(') |> Seq.map fst do
        let shorter = withoutPair text start
        if read shorter = Some expression then failwithf "Expected %s, got %s" shorter text)
