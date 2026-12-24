module Solution

open FParsec
open Given

let ws = spaces

let pfield : Parser<string, unit> =
    let isLower c = c >= 'a' && c <= 'z'
    attempt (
        many1Satisfy isLower .>> ws
        >>= fun name ->
            if name = "and" || name = "or" || name = "not" then
                fail "reserved word"
            else preturn name)
    <?> "field name"

let pnumber : Parser<Literal, unit> =
    attempt (
        pipe2 (opt (skipChar '-')) (many1Satisfy (fun c -> c >= '0' && c <= '9'))
              (fun sign digits ->
                  let s = (if sign.IsSome then "-" else "") + digits
                  match System.Int32.TryParse s with
                  | true, n -> preturn (Number n)
                  | _ -> fail "number out of range"))
    .>> ws
    >>= id

let ptext : Parser<Literal, unit> =
    between (skipChar '\'') (skipChar '\'')
            (manySatisfy (fun c -> c <> '\''))
    .>> ws
    |>> Text

let pliteral : Parser<Literal, unit> = ptext <|> pnumber

let pcomparison : Parser<Comparison, unit> =
    (skipString "=" >>% Equal)
    <|> (skipString "<" >>% Less)
    <|> (skipString ">" >>% Greater)
    .>> ws

let pexpr, pexprRef = createParserForwardedToRef<Filter, unit>()

let pprimary : Parser<Filter, unit> =
    choice [
        between (skipChar '(' >>. ws) (skipChar ')' >>. ws) pexpr
        pipe3 pfield pcomparison pliteral (fun f c l -> Compare (f, c, l))
    ]

let pnot, pnotRef = createParserForwardedToRef<Filter, unit>()

do pnotRef :=
    (attempt (skipString "not" >>. nextCharSatisfiesNot (fun c -> c >= 'a' && c <= 'z') >>. ws >>. pnot |>> Not)) <|> pprimary

let pand = skipString "and" >>. ws >>% (fun a b -> And (a, b))
let por = skipString "or" >>. ws >>% (fun a b -> Or (a, b))

do pexprRef :=
    let pnotExpr = pnot .>> ws
    let pAnd = chainl1 pnotExpr pand
    let pOr = chainl1 pAnd por
    pOr

let parse (text: string) : Result<Filter, string> =
    match run (ws >>. pexpr .>> eof) text with
    | Success (f, _, _) -> Result.Ok f
    | Failure (msg, _, _) -> Result.Error msg

let rec matches (row: Map<string, Literal>) (filter: Filter) : Result<bool, FilterError> =
    match filter with
    | Compare (field, cmp, lit) ->
        match Map.tryFind field row with
        | None -> Result.Error (UnknownField field)
        | Some value ->
            match value, lit with
            | Number a, Number b ->
                Result.Ok (match cmp with
                           | Equal -> a = b
                           | Less -> a < b
                           | Greater -> a > b)
            | Text a, Text b ->
                Result.Ok (match cmp with
                           | Equal -> a = b
                           | Less -> a < b
                           | Greater -> a > b)
            | _ -> Result.Error (TypeMismatch field)
    | Not f -> matches row f |> Result.map not
    | And (a, b) ->
        match matches row a with
        | Result.Error e -> Result.Error e
        | Result.Ok false -> Result.Ok false
        | Result.Ok true -> matches row b
    | Or (a, b) ->
        match matches row a with
        | Result.Error e -> Result.Error e
        | Result.Ok true -> Result.Ok true
        | Result.Ok false -> matches row b
