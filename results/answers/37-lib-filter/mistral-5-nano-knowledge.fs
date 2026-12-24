module Solution

open System
open FParsec
open Given

let private isLower (c: char) = c >= 'a' && c <= 'z'
let private isDigit (c: char) = c >= '0' && c <= '9'

let private ws = skipMany (pstring " ")

let private keyword (word: string) =
    attempt (pstring word >>. notFollowedBy (satisfy isLower))
    >>. ws

let private field =
    many1 (satisfy isLower)
    |>> fun chars -> String(List.toArray chars)
    >>= fun name ->
        if name = "and" || name = "or" || name = "not" then
            fail ("Reserved word cannot be used as a field name: " + name)
        else
            preturn name

let private integerLiteral =
    (opt (pstring "-") .>>. many1 (satisfy isDigit))
    >>= fun (sign, digits) ->
        let value =
            (match sign with
             | Some sign -> sign
             | None -> "")
            + String(List.toArray digits)

        match Int32.TryParse(value) with
        | true, number -> preturn (Number number)
        | false, _ -> fail ("Integer literal does not fit into an int: " + value)

let private textLiteral =
    between (pstring "'") (pstring "'") (manySatisfy (fun c -> c <> '\''))
    |>> fun value -> Text value

let private literal = integerLiteral <|> textLiteral

let private comparisonOperator =
    choice [
        pstring "=" >>. preturn Equal
        pstring "<" >>. preturn Less
        pstring ">" >>. preturn Greater
    ]

let private filterParser = createParserForwardedTo<Filter>()
let private notParser = createParserForwardedTo<Filter>()

let private parenthesized =
    pstring "(" >>. ws >>. filterParser .>> (pstring ")" >>. ws)

let private comparison =
    (field .>> ws .>>. comparisonOperator .>> ws .>>. literal .>> ws)
    |>> fun ((name, comparison), value) ->
        Compare(name, comparison, value)

let private primary = parenthesized <|> comparison

notParser.Value <-
    (keyword "not" >>. notParser |>> fun inner -> Not inner)
    <|> primary

let private andParser =
    chainl1
        notParser
        (keyword "and" >>. preturn (fun left right -> And(left, right)))

let private orParser =
    chainl1
        andParser
        (keyword "or" >>. preturn (fun left right -> Or(left, right)))

filterParser.Value <- orParser

let parse (text: string) : Result<Filter, string> =
    let parser = ws >>. filterParser .>> ws >>. eof

    match run parser text with
    | Success (filter, _, _) -> Ok filter
    | Failure (_, error, _) -> Error error.Message

let matches (row: Map<string, Literal>) (filter: Filter) : Result<bool, FilterError> =
    let compareValues field comparison left right =
        match left, right with
        | Number leftNumber, Number rightNumber ->
            let result =
                match comparison with
                | Equal -> leftNumber = rightNumber
                | Less -> leftNumber < rightNumber
                | Greater -> leftNumber > rightNumber

            Ok result
        | Text leftText, Text rightText ->
            let order = String.CompareOrdinal(leftText, rightText)

            let result =
                match comparison with
                | Equal -> order = 0
                | Less -> order < 0
                | Greater -> order > 0

            Ok result
        | Number _, Text _ -> Error(TypeMismatch field)
        | Text _, Number _ -> Error(TypeMismatch field)

    let rec evaluate current =
        match current with
        | Compare(field, comparison, literal) ->
            match row.TryFind field with
            | None -> Error(UnknownField field)
            | Some value -> compareValues field comparison value literal
        | Not inner ->
            evaluate inner |> Result.map not
        | And(left, right) ->
            match evaluate left with
            | Error error -> Error error
            | Ok false -> Ok false
            | Ok true -> evaluate right
        | Or(left, right) ->
            match evaluate left with
            | Error error -> Error error
            | Ok true -> Ok true
            | Ok false -> evaluate right

    evaluate filter
