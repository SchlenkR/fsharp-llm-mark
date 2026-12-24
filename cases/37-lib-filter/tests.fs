open Given

let compareField field number = Compare (field, Equal, Number number)
let a, b, c = compareField "a" 1, compareField "b" 2, compareField "c" 3

equal
    (Ok (And (Compare ("price", Less, Number 20), Not (Or (Compare ("color", Equal, Text "red"), compareField "sold" 1)))))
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
    "order > -5", Compare ("order", Greater, Number -5)
    "android = 1 and notes = 1", And (compareField "android" 1, compareField "notes" 1)
    "a = ''", Compare ("a", Equal, Text "")
    "a = ' and B1 '", Compare ("a", Equal, Text " and B1 ")
    "a = -2147483648", compareField "a" Int32.MinValue
]

for text, expected in accepted do
    equal (text, Ok expected) (text, parse text)

// The LLM does not see the checks from here on.

for text in [""; "a"; "a ="; "a = b"; "= 1"; "a = 1 b = 2"; "a = 1 and"; "(a = 1"; "a = 1)"; "a = 'x"; "A = 1"; "and = 1"; "not"; "a = 2147483648"; "a = 0x1F"; "a = +1"; "a = 1.5"; "a == 1"] do
    match parse text with
    | Error message -> equal (text, false) (text, String.IsNullOrWhiteSpace message)
    | Ok found -> failwithf "Expected an error for \"%s\", got %A" text found

let row = Map ["price", Number 12; "color", Text "blue"]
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
    equal (text, [expected]) (text, results text)

let rec anyFilter depth (random: Random) =
    match (if depth = 0 then 0 else random.Next 5) with
    | 1 -> Not (anyFilter (depth - 1) random)
    | 2 -> And (anyFilter (depth - 1) random, anyFilter (depth - 1) random)
    | 3 -> Or (anyFilter (depth - 1) random, anyFilter (depth - 1) random)
    | _ ->
        let literal = pick random [Number (random.Next(-3, 4)); Text (pick random [""; "x"; "or 1"])]
        Compare (pick random ["a"; "b"; "or" + "a"], pick random [Equal; Less; Greater], literal)

let rec show filter =
    match filter with
    | Compare (field, comparison, literal) ->
        let symbol = match comparison with Equal -> "=" | Less -> "<" | Greater -> ">"
        let value = match literal with Number it -> string it | Text it -> $"'{it}'"
        $"{field} {symbol} {value}"
    | Not inner -> $"not ({show inner})"
    | And (left, right) -> $"({show left}) and ({show right})"
    | Or (left, right) -> $"({show left}) or ({show right})"

samples 300 (anyFilter 4) (fun filter -> equal (Ok filter) (parse (show filter)))

let numbers (random: Random) = Map [for field in ["a"; "b"; "ora"] -> field, pick random [Number (random.Next(-3, 4)); Text "x"]]

samples 300 (fun random -> numbers random, anyFilter 3 random, anyFilter 3 random) (fun (row, left, right) ->
    equal (matches row (Not (And (left, right)))) (matches row (Or (Not left, Not right)))
    equal (matches row left) (matches row (Not (Not left))))
