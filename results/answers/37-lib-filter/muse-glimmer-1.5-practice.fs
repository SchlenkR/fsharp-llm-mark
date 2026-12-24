module Solution

open FParsec
open Given

let private ws : Parser<unit, unit> = skipMany (pchar ' ')

let private kw (s: string) : Parser<unit, unit> =
    attempt (pstring s >>? notFollowedBy asciiLower) .>> ws

let private fieldName : Parser<string, unit> =
    many1SatisfyL isAsciiLower "field name" .>> ws
    >>= fun name ->
        if name = "and" || name = "or" || name = "not" then pzero else preturn name

let private opParser : Parser<Comparison, unit> =
    choice [
        pstring "=" .>> ws |>> fun _ -> Equal
        pstring "<" .>> ws |>> fun _ -> Less
        pstring ">" .>> ws |>> fun _ -> Greater
    ]

let private textLiteral : Parser<Literal, unit> =
    pchar '\'' >>. manySatisfy (fun c -> c <> '\'') .>> pchar '\'' .>> ws
    |>> Text

let private numberLiteral : Parser<Literal, unit> =
    (opt (pchar '-') .>>. many1SatisfyL isDigit "number") .>> ws
    >>= fun (sign, digits) ->
        let s = (if sign.IsSome then "-" else "") + digits
        match System.Int32.TryParse(s) with
        | true, v -> preturn (Number v)
        | _ -> pzero

let private literal : Parser<Literal, unit> = choice [ textLiteral; numberLiteral ]

let private comparison : Parser<Filter, unit> =
    pipe3 fieldName opParser literal (fun f op lit -> Compare (f, op, lit))

let private expr, exprRef = createParserForwardedToRef<Filter, unit>()
let private unary, unaryRef = createParserForwardedToRef<Filter, unit>()

let private primary : Parser<Filter, unit> =
    choice [ pchar '(' >>. ws >>. expr .>> ws .>> pchar ')' .>> ws; comparison ]

do unaryRef := choice [ kw "not" >>. unary |>> Not; primary ]

let private andParser : Parser<Filter, unit> =
    chainl1 unary (kw "and" >>% (fun l r -> And (l, r)))

let private orParser : Parser<Filter, unit> =
    chainl1 andParser (kw "or" >>% (fun l r -> Or (l, r)))

do exprRef := orParser

let private top : Parser<Filter, unit> = ws >>. expr .>> ws .>> eof

let parse (text: string) : Result<Filter, string> =
    match run top text with
    | Success (result, _, _) -> Result.Ok result
    | Failure (msg, _, _) -> Result.Error msg

let rec matches (row: Map<string, Literal>) (filter: Filter) : Result<bool, FilterError> =
    match filter with
    | Compare (field, op, lit) ->
        match Map.tryFind field row with
        | None -> Result.Error (UnknownField field)
        | Some (Number a) ->
            match lit with
            | Number b ->
                let res =
                    match op with
                    | Equal -> a = b
                    | Less -> a < b
                    | Greater -> a > b
                Result.Ok res
            | Text _ -> Result.Error (TypeMismatch field)
        | Some (Text a) ->
            match lit with
            | Text b ->
                let c = System.String.CompareOrdinal(a, b)
                let res =
                    match op with
                    | Equal -> c = 0
                    | Less -> c < 0
                    | Greater -> c > 0
                Result.Ok res
            | Number _ -> Result.Error (TypeMismatch field)
    | Not f ->
        match matches row f with
        | Result.Ok b -> Result.Ok (not b)
        | Result.Error e -> Result.Error e
    | And (l, r) ->
        match matches row l with
        | Result.Ok false -> Result.Ok false
        | Result.Ok true -> matches row r
        | Result.Error e -> Result.Error e
    | Or (l, r) ->
        match matches row l with
        | Result.Ok true -> Result.Ok true
        | Result.Ok false -> matches row r
        | Result.Error e -> Result.Error e
