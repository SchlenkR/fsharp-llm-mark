module Solution

open Given
open FParsec

let private spaces = Char.spaces

let private isLower (c: char) = c >= 'a' && c <= 'z'
let private isDigit (c: char) = c >= '0' && c <= '9'

let private keyword (kw: string) : Parser<unit, unit> =
    spaces >>. attempt (pstring kw .>> notFollowedBy (satisfy isLower))

let private fieldName : Parser<string, unit> =
    spaces >>. many1Satisfy isLower
    >>= fun name ->
        if name = "and" || name = "or" || name = "not" then
            failwith "reserved word"
        else
            preturn name

let private numberLiteral : Parser<Literal, unit> =
    opt (pchar '-') >>. many1Satisfy isDigit
    >>= fun (sign, digits) ->
        let text = (if sign = Some '-' then "-" else "") + digits
        match System.Int32.TryParse text with
        | true, value -> preturn (Number value)
        | false, _ -> failwith "number out of range"

let private textLiteral : Parser<Literal, unit> =
    pchar '\'' >>. manySatisfy (fun c -> c <> '\'') .>> pchar '\''
    |>> Text

let private literal : Parser<Literal, unit> =
    numberLiteral <|> textLiteral

let private comparisonOp : Parser<Comparison, unit> =
    pstring "=" |>> fun _ -> Equal
    <|> pstring "<" |>> fun _ -> Less
    <|> pstring ">" |>> fun _ -> Greater

let rec private orExpr : Parser<Filter, unit> =
    andExpr
    >>= fun first ->
        let rest =
            keyword "or" >>. andExpr
            |>> fun right -> right
        many rest
        |>> fun rights -> List.fold (fun acc right -> Or(acc, right)) first rights

and private andExpr : Parser<Filter, unit> =
    unary
    >>= fun first ->
        many (keyword "and" >>. unary)
        |>> fun rights -> List.fold (fun acc right -> And(acc, right)) first rights

and private unary : Parser<Filter, unit> =
    attempt (keyword "not" >>. unary |>> Not)
    <|> primary

and private primary : Parser<Filter, unit> =
    attempt (spaces >>. pchar '(' >>. orExpr .>> spaces .>> pchar ')')
    <|> comparison

and private comparison : Parser<Filter, unit> =
    fieldName
    >>= fun field ->
        spaces >>. comparisonOp
        >>= fun op ->
            spaces >>. literal
            |>> fun lit -> Compare(field, op, lit)

let parse (text: string) : Result<Filter, string> =
    let parser = spaces >>. orExpr .>> spaces .>> eof
    match runParserOnString parser () "" text with
    | Success(result, _, _) -> Ok result
    | Failure(message, _, _) -> Error message
    | PartialInput(message, _, _) -> Error message

let matches (row: Map<string, Literal>) (filter: Filter) : Result<bool, FilterError> =
    match filter with
    | Compare(field, op, expected) ->
        match Map.tryFind field row with
        | None -> Error(UnknownField field)
        | Some actual ->
            match actual, expected with
            | Number a, Number b ->
                match op with
                | Equal -> Ok(a = b)
                | Less -> Ok(a < b)
                | Greater -> Ok(a > b)
            | Text a, Text b ->
                match op with
                | Equal -> Ok(System.String.CompareOrdinal(a, b) = 0)
                | Less -> Ok(System.String.CompareOrdinal(a, b) < 0)
                | Greater -> Ok(System.String.CompareOrdinal(a, b) > 0)
            | Number _, Text _
            | Text _, Number _ -> Error(TypeMismatch field)
    | Not inner ->
        match matches row inner with
        | Ok value -> Ok(not value)
        | Error error -> Error error
    | And(left, right) ->
        match matches row left with
        | Ok false -> Ok false
        | Ok true -> matches row right
        | Error error -> Error error
    | Or(left, right) ->
        match matches row left with
        | Ok true -> Ok true
        | Ok false -> matches row right
        | Error error -> Error error
