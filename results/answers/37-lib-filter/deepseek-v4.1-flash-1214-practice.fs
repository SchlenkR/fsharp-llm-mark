module Solution

open Given
open FParsec

let ws = spaces

let pfield =
    many1Satisfy isAsciiLower .>> ws
    >>= fun name ->
        match name with
        | "and" | "or" | "not" -> fail "reserved word"
        | _ -> preturn name

let poperator =
    anyOf "=<>" .>> ws
    |>> function
        | '=' -> Equal
        | '<' -> Less
        | '>' -> Greater
        | _ -> failwith "unreachable"

let pnumber =
    (pipe2 (opt (pchar '-')) (many1Satisfy isDigit)
        (fun sign digits -> (if sign.IsSome then "-" else "") + digits)
     .>> ws)
    >>= fun s ->
        let mutable v = 0
        if System.Int32.TryParse(s, &v) then preturn (Number v)
        else fail "number out of range"

let ptext =
    between (pchar '\'') (pchar '\'' .>> ws) (manySatisfy ((<>) '\''))
    |>> Given.Text

let pliteral = pnumber <|> ptext

let pcomparison =
    pipe3 pfield poperator pliteral (fun field op lit -> Compare(field, op, lit))

let expr, exprRef = createParserForwardedToRef<Filter, unit>()
let notExpr, notExprRef = createParserForwardedToRef<Filter, unit>()

let pprimary =
    pcomparison
    <|> between (pchar '(' .>> ws) (pchar ')' .>> ws) expr

let pkeyword kw =
    attempt (pstring kw .>> notFollowedBy asciiLower) .>> ws

let pnotKeyword = pkeyword "not"
let pandKeyword = pkeyword "and"
let porKeyword = pkeyword "or"

do notExprRef :=
    ((pnotKeyword >>. notExpr) |>> Not)
    <|> pprimary

let pandOp = pandKeyword >>% (fun l r -> And(l, r))
let porOp = porKeyword >>% (fun l r -> Or(l, r))

let pandExpr = chainl1 notExpr pandOp
let porExpr = chainl1 pandExpr porOp

do exprRef := porExpr

let parse (text: string) : Result<Filter, string> =
    match run (ws >>. expr .>> ws .>> eof) text with
    | Success (filter, _, _) -> Result.Ok filter
    | Failure (msg, _, _) -> Result.Error msg

let rec matches (row: Map<string, Literal>) (filter: Filter) : Result<bool, FilterError> =
    match filter with
    | Compare (field, op, lit) ->
        match Map.tryFind field row with
        | None -> Result.Error (UnknownField field)
        | Some value ->
            match value, lit with
            | Number a, Number b ->
                match op with
                | Equal -> Result.Ok (a = b)
                | Less -> Result.Ok (a < b)
                | Greater -> Result.Ok (a > b)
            | Text a, Text b ->
                let c = System.String.CompareOrdinal(a, b)
                match op with
                | Equal -> Result.Ok (c = 0)
                | Less -> Result.Ok (c < 0)
                | Greater -> Result.Ok (c > 0)
            | _ -> Result.Error (TypeMismatch field)
    | Not inner ->
        match matches row inner with
        | Result.Ok b -> Result.Ok (not b)
        | Result.Error e -> Result.Error e
    | And (left, right) ->
        match matches row left with
        | Result.Error e -> Result.Error e
        | Result.Ok false -> Result.Ok false
        | Result.Ok true -> matches row right
    | Or (left, right) ->
        match matches row left with
        | Result.Error e -> Result.Error e
        | Result.Ok true -> Result.Ok true
        | Result.Ok false -> matches row right
