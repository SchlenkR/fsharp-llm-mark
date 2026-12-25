module Solution

open Given
open FParsec

let isLowerLetter (c: char) : bool =
    c >= 'a' && c <= 'z'

let isDigit (c: char) : bool =
    c >= '0' && c <= '9'

let ws : Parser<unit, unit> = skipSpaces

let fieldName : Parser<string, unit> =
    (ws >>. many1Satisfy isLowerLetter) >>= fun s ->
        if s = "and" || s = "or" || s = "not" then
            pzero
        else
            preturn s

let compOp : Parser<Comparison, unit> =
    ws >>. ((pchar '=' |>> fun _ -> Equal) ||< (pchar '<' |>> fun _ -> Less) ||< (pchar '>' |>> fun _ -> Greater))

let numberLiteral : Parser<Literal, unit> =
    ws >>. attempt (
        opt (pchar '-') >>= fun sign ->
            many1Satisfy isDigit >>= fun digits ->
                let text = (if Option.isSome sign then "-" else "") + digits
                match System.Int32.TryParse(text) with
                | true, value -> preturn (Literal.Number value)
                | false, _ -> pzero
    )

let textLiteral : Parser<Literal, unit> =
    (ws >>. pchar '\'' >>. manySatisfy (fun c -> c <> '\'') .>> pchar '\'') |>> fun s -> Literal.Text s

let literal : Parser<Literal, unit> =
    attempt numberLiteral ||< textLiteral

let comparison : Parser<Filter, unit> =
    fieldName >>= fun field ->
        compOp >>= fun op ->
            literal |>> fun lit -> Compare(field, op, lit)

let keyword (word: string) : Parser<string, unit> =
    attempt (ws >>. pstring word .>> notFollowedBy (satisfy isLowerLetter))

let andOp : Parser<Filter -> Filter -> Filter, unit> =
    keyword "and" |>> fun _ -> (fun left right -> And(left, right))

let orOp : Parser<Filter -> Filter -> Filter, unit> =
    keyword "or" |>> fun _ -> (fun left right -> Or(left, right))

let rec pOr : Parser<Filter, unit> =
    chainl1 pAnd orOp
and pAnd : Parser<Filter, unit> =
    chainl1 pNot andOp
and pNot : Parser<Filter, unit> =
    attempt (keyword "not" >>. pNot) ||< pPrimary
and pPrimary : Parser<Filter, unit> =
    ws >>. (attempt (pchar '(' >>. pOr .>> ws .>> pchar ')') ||< comparison)

let filterParser : Parser<Filter, unit> =
    pOr .>> ws .>> eof

let parse (text: string) : Result<Filter, string> =
    match runParserOnString filterParser () "" text with
    | Success (result, _, _) -> Ok result
    | Failure (message, _, _) -> Error message
    | FatalError (message, _, _) -> Error message

let rec matches (filter: Filter) (row: Map<string, Literal>) : Result<bool, FilterError> =
    match filter with
    | Compare (field, op, lit) ->
        match Map.tryFind field row with
        | None -> Error (UnknownField field)
        | Some value ->
            match value, lit with
            | Literal.Number n1, Literal.Number n2 ->
                match op with
                | Equal -> Ok (n1 = n2)
                | Less -> Ok (n1 < n2)
                | Greater -> Ok (n1 > n2)
            | Literal.Text t1, Literal.Text t2 ->
                match op with
                | Equal -> Ok (System.String.CompareOrdinal(t1, t2) = 0)
                | Less -> Ok (System.String.CompareOrdinal(t1, t2) < 0)
                | Greater -> Ok (System.String.CompareOrdinal(t1, t2) > 0)
            | Literal.Number _, Literal.Text _ -> Error (TypeMismatch field)
            | Literal.Text _, Literal.Number _ -> Error (TypeMismatch field)
    | Not f ->
        match matches f row with
        | Ok b -> Ok (not b)
        | Error e -> Error e
    | And (left, right) ->
        match matches left row with
        | Error e -> Error e
        | Ok false -> Ok false
        | Ok true -> matches right row
    | Or (left, right) ->
        match matches left row with
        | Error e -> Error e
        | Ok true -> Ok true
        | Ok false -> matches right row
