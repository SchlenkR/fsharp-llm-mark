open Given

let compareField field number = Compare (field, Equal, Literal.Number number)
let a, b, c = compareField "a" 1, compareField "b" 2, compareField "c" 3

equal
    (Ok (And (Compare ("price", Less, Literal.Number 20), Not (Or (Compare ("color", Equal, Literal.Text "red"), compareField "sold" 1)))))
    Contract.filter

let accepted = [
    "a=1", a
    "  a  =  1  ", a
    "(a = 1)", a
    "a = 1 or b = 2 and c = 3", Or (a, And (b, c))
    "a = 1 and b = 2 or c = 3", Or (And (a, b), c)
    "a = 1 or b = 2 or c = 3", Or (Or (a, b), c)
    "a = 1 and b = 2 and c = 3", And (And (a, b), c)
    "a = 1 and (b = 2 or c = 3)", And (a, Or (b, c))
    "not a = 1 and b = 2", And (Not a, b)
    "not not a = 1", Not (Not a)
    "not(a = 1)", Not a
    "order > -5", Compare ("order", Greater, Literal.Number -5)
    "android = 1 and notes = 1", And (compareField "android" 1, compareField "notes" 1)
    "a = ''", Compare ("a", Equal, Literal.Text "")
    "a = ' and B1 '", Compare ("a", Equal, Literal.Text " and B1 ")
    "a = -2147483648", compareField "a" Int32.MinValue
]

for text, expected in accepted do
    equal (text, Ok expected) (text, parse text)

// The LLM does not see the checks from here on.

for text in [""; "a"; "a ="; "a = b"; "= 1"; "a = 1 b = 2"; "a = 1 and"; "(a = 1"; "a = 1)"; "a = 'x"; "A = 1"; "and = 1"; "not"; "a = 2147483648"; "a = 0x1F"; "a = +1"; "a = 1.5"; "a == 1"] do
    match parse text with
    | Error message -> equal (text, false) (text, String.IsNullOrWhiteSpace message)
    | Ok found -> failwithf "Expected an error for \"%s\", got %A" text found

let row = Map ["price", Literal.Number 12; "color", Literal.Text "blue"]
let results text = Contract.select text [row]

for text, expected in
    ["price < 20", Ok true
     "price > 12", Ok false
     "price < 12", Ok false
     "color < 'blue'", Ok false
     "color < 'red'", Ok true
     "color > 'Z'", Ok true
     "size = 1", Error (UnknownField "size")
     "color = 1", Error (TypeMismatch "color")
     "price < '20'", Error (TypeMismatch "price")
     "price = 1 and size = 1", Ok false
     "price = 12 or size = 1", Ok true
     "price = 12 and size = 1", Error (UnknownField "size")
     "size = 1 or price = 12", Error (UnknownField "size")
     "color = 1 and size = 1", Error (TypeMismatch "color")
     "not size = 1", Error (UnknownField "size")] do
    equal (text, Ok [expected]) (text, results text)

let rec anyFilter depth (random: Random) =
    match (if depth = 0 then 0 else random.Next 5) with
    | 1 -> Not (anyFilter (depth - 1) random)
    | 2 -> And (anyFilter (depth - 1) random, anyFilter (depth - 1) random)
    | 3 -> Or (anyFilter (depth - 1) random, anyFilter (depth - 1) random)
    | _ ->
        let literal = pick random [Literal.Number (random.Next(-3, 4)); Literal.Text (pick random [""; "x"; "or 1"])]
        Compare (pick random ["a"; "b"; "or" + "a"], pick random [Equal; Less; Greater], literal)

let rec show filter =
    match filter with
    | Compare (field, comparison, literal) ->
        let symbol = match comparison with Equal -> "=" | Less -> "<" | Greater -> ">"
        let value = match literal with Literal.Number it -> string it | Literal.Text it -> $"'{it}'"
        $"{field} {symbol} {value}"
    | Not inner -> $"not ({show inner})"
    | And (left, right) -> $"({show left}) and ({show right})"
    | Or (left, right) -> $"({show left}) or ({show right})"

samples 300 (anyFilter 4) (fun filter -> equal (Ok filter) (parse (show filter)))

let numbers (random: Random) = Map [for field in ["a"; "b"; "ora"] -> field, pick random [Literal.Number (random.Next(-3, 4)); Literal.Text "x"]]

samples 300 (fun random -> numbers random, anyFilter 3 random, anyFilter 3 random) (fun (row, left, right) ->
    equal (matches (Not (And (left, right))) row) (matches (Or (Not left, Not right)) row)
    equal (matches left row) (matches (Not (Not left)) row))

// and, or and not end where the word ends.
for text in ["a = 1 andb = 2"; "a = 1 orb = 2"; "a = 1 order = 2"; "a = 1 android = 2"; "a = 'x' orb = 2"] do
    match parse text with
    | Error _ -> ()
    | Ok found -> failwithf "Expected an error for \"%s\", got %A" text found

let rec expected (row: Map<string, Literal>) filter =
    let holds comparison order =
        match comparison with
        | Equal -> order = 0
        | Less -> order < 0
        | Greater -> order > 0

    match filter with
    | Compare (field, comparison, literal) ->
        match Map.tryFind field row, literal with
        | None, _ -> Error (UnknownField field)
        | Some (Literal.Number found), Literal.Number wanted -> Ok (holds comparison (compare found wanted))
        | Some (Literal.Text found), Literal.Text wanted -> Ok (holds comparison (String.CompareOrdinal(found, wanted)))
        | _ -> Error (TypeMismatch field)
    | Not inner -> expected row inner |> Result.map not
    | And (left, right) ->
        match expected row left with
        | Ok true -> expected row right
        | decided -> decided
    | Or (left, right) ->
        match expected row left with
        | Ok false -> expected row right
        | decided -> decided

let anyRow (random: Random) =
    Map [for field in ["a"; "b"; "ora"] do
             if random.Next 5 > 0 then field, pick random [Literal.Number (random.Next(-3, 4)); Literal.Text (pick random [""; "x"; "or 1"])]]

samples 600 (fun random -> anyRow random, anyFilter 3 random) (fun (row, filter) -> equal (expected row filter) (matches filter row))
