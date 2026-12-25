module Solution

open FParsec
open Given

type private P<'t> = Parser<'t, unit>

let private ws : P<unit> = spaces

/// Skips trailing whitespace after a token, so that spaces are allowed
/// between all parts of a filter.
let private token (p: P<'a>) : P<'a> = p .>> ws

let private isFieldNameChar (c: char) = 'a' <= c && c <= 'z'

let private reservedWords = Set.ofList [ "and"; "or"; "not" ]

/// Parses a keyword plus trailing whitespace. The keyword must not be
/// followed by a lowercase letter, so that field names such as "notes",
/// "android" or "order" are not mistaken for the keywords "and", "or" and
/// "not".
let private pkeyword (keyword: string) : P<unit> =
    token (attempt (skipString keyword >>. nextCharSatisfiesNot isFieldNameChar))

let private pfieldName : P<string> =
    let core : P<string> =
        many1SatisfyL isFieldNameChar "field name"
        >>= fun name ->
            if Set.contains name reservedWords then
                fail (sprintf "field name expected, but '%s' is a reserved word" name)
            else preturn name
    token (attempt core)

let private pnumber : P<Literal> =
    (opt (skipChar '-')) .>>. many1SatisfyL isDigit "decimal digit"
    >>= fun (minus, digits) ->
        let text = (if minus.IsSome then "-" else "") + digits
        let mutable number = 0
        let parsed =
            System.Int32.TryParse(
                text,
                System.Globalization.NumberStyles.Integer,
                System.Globalization.CultureInfo.InvariantCulture,
                &number)
        if parsed then
            preturn (Literal.Number number)
        else
            fail "integer number does not fit into an int"

let private ptext : P<Literal> =
    between (skipChar '\'') (skipChar '\'') (manySatisfy (fun c -> c <> '\''))
    |>> Literal.Text

let private pliteral : P<Literal> = token (pnumber <|> ptext)

let private poperator : P<Comparison> =
    token
        (choice
            [ stringReturn "=" Equal
              stringReturn "<" Less
              stringReturn ">" Greater ])

let private pcomparison : P<Filter> =
    pipe3 pfieldName poperator pliteral
          (fun field operator literal -> Compare (field, operator, literal))

let private pexpr, pexprRef = createParserForwardedToRef<Filter, unit>()

let private pprimary : P<Filter> =
    pcomparison
    <|> between (token (skipChar '(')) (token (skipChar ')')) pexpr

let private pnotExpr : P<Filter> =
    pipe2 (many (pkeyword "not")) pprimary
          (fun nots expr -> List.fold (fun f _ -> Not f) expr nots)

let private pandExpr : P<Filter> =
    pipe2 pnotExpr (many (pkeyword "and" >>. pnotExpr))
          (fun first rest -> List.fold (fun acc f -> And (acc, f)) first rest)

let private porExpr : P<Filter> =
    pipe2 pandExpr (many (pkeyword "or" >>. pandExpr))
          (fun first rest -> List.fold (fun acc f -> Or (acc, f)) first rest)

do pexprRef := porExpr

let private pfilter : P<Filter> = ws >>. (porExpr .>> ws .>> eof)

let parse (text: string) : Result<Filter, string> =
    match run pfilter text with
    | Success (filter, _, _) -> Result.Ok filter
    | Failure (message, _, _) -> Result.Error message

let rec matches (filter: Filter) (row: Map<string, Literal>) : Result<bool, FilterError> =
    match filter with
    | Compare (field, op, literal) ->
        match Map.tryFind field row with
        | None ->
            Result.Error (UnknownField field)
        | Some value ->
            match value, literal with
            | Literal.Number x, Literal.Number y ->
                Result.Ok
                    (match op with
                     | Equal -> x = y
                     | Less -> x < y
                     | Greater -> x > y)
            | Literal.Text x, Literal.Text y ->
                let order = System.String.CompareOrdinal(x, y)
                Result.Ok
                    (match op with
                     | Equal -> order = 0
                     | Less -> order < 0
                     | Greater -> order > 0)
            | Literal.Number _, Literal.Text _
            | Literal.Text _, Literal.Number _ ->
                Result.Error (TypeMismatch field)
    | Not f ->
        matches f row |> Result.map not
    | And (left, right) ->
        match matches left row with
        | Result.Ok true -> matches right row
        | Result.Ok false -> Result.Ok false
        | Result.Error error -> Result.Error error
    | Or (left, right) ->
        match matches left row with
        | Result.Ok true -> Result.Ok true
        | Result.Ok false -> matches right row
        | Result.Error error -> Result.Error error
