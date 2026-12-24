module Solution

open Given
open FParsec

let private spaces : Parser<unit, unit> = skipMany (pchar ' ')

let private isLowerLetter (c: char) : bool = c >= 'a' && c <= 'z'

let private isDigit (c: char) : bool = c >= '0' && c <= '9'

let private keyword (word: string) : Parser<unit, unit> =
    ((spaces >>. pstring word) .>> notFollowedBy (satisfy System.Char.IsLetter)) .>> spaces

let private fieldName : Parser<string, unit> =
    many1Satisfy isLowerLetter >>= fun name ->
    match name with
    | "and" | "or" | "not" -> failWith "Reserved word cannot be used as a field name"
    | _ -> preturn name

let private numberLiteral : Parser<Literal, unit> =
    opt (pchar '-') .>>. many1Satisfy isDigit
    |>> fun (sign, digits) ->
        match sign with
        | Some _ -> "-" + digits
        | None -> digits
    >>= fun text ->
        let mutable value = 0
        if System.Int32.TryParse(text, &value) then
            preturn value
        else
            failWith "The integer literal does not fit into an Int32"
    |>> Number

let private textLiteral : Parser<Literal, unit> =
    (pchar '\'' >>. manySatisfy (fun c -> c <> '\'') .>> pchar '\'') |>> Text

let private literal : Parser<Literal, unit> = numberLiteral <|> textLiteral

let private comparison : Parser<Filter, unit> =
    let operator =
        (pstring "=" >>% Equal) <|> (pstring "<" >>% Less) <|> (pstring ">" >>% Greater)
    (spaces >>. fieldName) >>= fun field ->
    (spaces >>. operator) >>= fun cmp ->
    (spaces >>. literal) >>= fun value ->
    preturn (Compare (field, cmp, value))

let rec parseOr : Parser<Filter, unit> =
    parseAnd >>= fun left -> parseOrRest left
and parseOrRest (left: Filter) : Parser<Filter, unit> =
    ((keyword "or" >>= fun _ -> parseAnd) >>= fun right -> parseOrRest (Or (left, right)))
    <|> preturn left
and parseAnd : Parser<Filter, unit> =
    parseNot >>= fun left -> parseAndRest left
and parseAndRest (left: Filter) : Parser<Filter, unit> =
    ((keyword "and" >>= fun _ -> parseNot) >>= fun right -> parseAndRest (And (left, right)))
    <|> preturn left
and parseNot : Parser<Filter, unit> =
    (keyword "not" >>= fun _ -> parseNot |>> Not) <|> parsePrimary
and parsePrimary : Parser<Filter, unit> =
    ((spaces >>. pchar '(') >>= fun _ ->
     (spaces >>. parseOr) >>= fun inner ->
     (pchar ')' .>> spaces) |>> fun _ -> inner)
    <|> comparison

let private expression : Parser<Filter, unit> =
    ((spaces >>. parseOr) .>> spaces) .>> eof

let parse (text: string) : Result<Filter, string> =
    run expression text

let rec matches (row: Map<string, Literal>) (filter: Filter) : Result<bool, FilterError> =
    match filter with
    | Compare (field, op, lit) ->
        match Map.tryFind field row with
        | None -> Error (UnknownField field)
        | Some value ->
            match op with
            | Equal ->
                match value, lit with
                | Number a, Number b -> Ok (a = b)
                | Text a, Text b -> Ok (a = b)
                | Number _, Text _ -> Error (TypeMismatch field)
                | Text _, Number _ -> Error (TypeMismatch field)
            | Less ->
                match value, lit with
                | Number a, Number b -> Ok (a < b)
                | Text a, Text b -> Ok (System.String.CompareOrdinal a b < 0)
                | Number _, Text _ -> Error (TypeMismatch field)
                | Text _, Number _ -> Error (TypeMismatch field)
            | Greater ->
                match value, lit with
                | Number a, Number b -> Ok (a > b)
                | Text a, Text b -> Ok (System.String.CompareOrdinal a b > 0)
                | Number _, Text _ -> Error (TypeMismatch field)
                | Text _, Number _ -> Error (TypeMismatch field)
    | Not inner ->
        match matches row inner with
        | Ok true -> Ok false
        | Ok false -> Ok true
        | Error error -> Error error
    | And (left, right) ->
        match matches row left with
        | Error error -> Error error
        | Ok false -> Ok false
        | Ok true -> matches row right
    | Or (left, right) ->
        match matches row left with
        | Error error -> Error error
        | Ok true -> Ok true
        | Ok false -> matches row right
