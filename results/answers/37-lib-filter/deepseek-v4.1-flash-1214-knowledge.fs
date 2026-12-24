module Solution

open Given
open FParsec

let ws = spaces

let keyword (s: string) =
    attempt (pstring s >>. notFollowedBy asciiLower)

let pField =
    many1Chars asciiLower >>= fun s ->
        if s = "and" || s = "or" || s = "not" then
            fail "reserved word"
        else
            preturn s

let isAsciiDigit c = c >= '0' && c <= '9'

let pNumber =
    opt (pchar '-') .>>. many1Satisfy isAsciiDigit
    >>= fun (sign, digits) ->
        let s = (if sign.IsSome then "-" else "") + digits
        let mutable v = 0
        if System.Int32.TryParse(s, &v) then
            preturn (Number v)
        else
            fail "number out of range"

let pText =
    between (pchar '\'') (pchar '\'') (manyChars (noneOf "'"))
    |>> Text

let pLiteral = pNumber <|> pText

let pOp =
    (pchar '=' |>> fun _ -> Equal)
    <|> (pchar '<' |>> fun _ -> Less)
    <|> (pchar '>' |>> fun _ -> Greater)

let pComparison =
    ((pField .>> ws) .>>. (pOp .>> ws)) .>>. pLiteral
    |>> fun ((field, comp), lit) -> Compare(field, comp, lit)

let pExpr, pExprRef = createParserForwardedToRef<Filter, unit>()

let pPrimary =
    (between (pchar '(' .>> ws) (ws >>. pchar ')') pExpr)
    <|> pComparison

let pNot, pNotRef = createParserForwardedToRef<Filter, unit>()

let pNotImpl =
    (keyword "not" .>> ws >>. pNot) <|> pPrimary

do pNotRef := pNotImpl

let pAndOp = attempt (ws >>. keyword "and") .>> ws

let pAnd =
    pNot .>>. many (pAndOp .>>. pNot)
    |>> fun (first, rest) ->
        rest |> List.fold (fun acc (_, rhs) -> And(acc, rhs)) first

let pOrOp = attempt (ws >>. keyword "or") .>> ws

let pOr =
    pAnd .>>. many (pOrOp .>>. pAnd)
    |>> fun (first, rest) ->
        rest |> List.fold (fun acc (_, rhs) -> Or(acc, rhs)) first

do pExprRef := pOr

let pFilter = ws >>. pExpr .>> ws .>> eof

let parse (text: string) : Result<Filter, string> =
    match run pFilter text with
    | Success (filter, _, _) -> Ok filter
    | Failure (error, _, _) -> Error (error.ToString())

let compareValues (field: string) (comp: Comparison) (left: Literal) (right: Literal) =
    match left, right with
    | Number a, Number b ->
        match comp with
        | Equal -> Ok (a = b)
        | Less -> Ok (a < b)
        | Greater -> Ok (a > b)
    | Text a, Text b ->
        let c = System.String.CompareOrdinal(a, b)
        match comp with
        | Equal -> Ok (c = 0)
        | Less -> Ok (c < 0)
        | Greater -> Ok (c > 0)
    | Number _, Text _ -> Error (TypeMismatch field)
    | Text _, Number _ -> Error (TypeMismatch field)

let rec eval (row: Map<string, Literal>) (filter: Filter) : Result<bool, FilterError> =
    match filter with
    | Compare (field, comp, lit) ->
        match Map.tryFind field row with
        | None -> Error (UnknownField field)
        | Some value -> compareValues field comp value lit
    | Not inner ->
        match eval row inner with
        | Ok b -> Ok (not b)
        | Error e -> Error e
    | And (left, right) ->
        match eval row left with
        | Error e -> Error e
        | Ok false -> Ok false
        | Ok true -> eval row right
    | Or (left, right) ->
        match eval row left with
        | Error e -> Error e
        | Ok true -> Ok true
        | Ok false -> eval row right

let matches (row: Map<string, Literal>) (filter: Filter) : Result<bool, FilterError> =
    eval row filter
