module Solution

open Given
open FParsec

let parse (text: string) : Result<Filter, string> =
    let isDigit c = c >= '0' && c <= '9'
    let isLowerAscii c = c >= 'a' && c <= 'z'
    let lexeme (p: Parser<'a, unit>) : Parser<'a, unit> = p .>> spaces
    let keyword (s: string) : Parser<unit, unit> =
        attempt (pstring s .>> notFollowedBy (satisfy isLowerAscii)) .>> spaces
    let fieldNameParser : Parser<string, unit> =
        many1 (satisfy isLowerAscii) >>= fun chars ->
            let name = System.String(chars |> List.toArray)
            if name = "and" || name = "or" || name = "not" then
                fail (sprintf "reserved word '%s'" name)
            else
                preturn name
    let comparisonOperatorParser : Parser<Comparison, unit> =
        choice [
            pstring "=" |>> fun _ -> Equal
            pstring "<" |>> fun _ -> Less
            pstring ">" |>> fun _ -> Greater
        ]
    let numberLiteral : Parser<Literal, unit> =
        opt (pstring "-") >>= fun sign ->
            many1 (satisfy isDigit) >>= fun digits ->
                let digitsString = System.String(digits |> List.toArray)
                let numberText = if Option.isSome sign then "-" + digitsString else digitsString
                match System.Int32.TryParse(numberText) with
                | true, n -> preturn (Literal.Number n)
                | false, _ -> fail "number does not fit into an int"
    let textLiteral : Parser<Literal, unit> =
        between (pchar '\'') (pchar '\'') (many (satisfy (fun c -> c <> '\'')))
        |>> fun chars -> Literal.Text (System.String(chars |> List.toArray))
    let literalParser : Parser<Literal, unit> =
        lexeme (choice [ numberLiteral; textLiteral ])
    let comparisonParser : Parser<Filter, unit> =
        lexeme fieldNameParser >>= fun field ->
            lexeme comparisonOperatorParser >>= fun comp ->
                literalParser >>= fun lit ->
                    preturn (Compare (field, comp, lit))
    let rec orExprFunc () =
        delay (fun () ->
            chainl1 (andExprFunc ()) (keyword "or" |>> fun () -> fun l r -> Or(l, r)))
    and andExprFunc () =
        delay (fun () ->
            chainl1 (notExprFunc ()) (keyword "and" |>> fun () -> fun l r -> And(l, r)))
    and notExprFunc () =
        delay (fun () ->
            choice [
                keyword "not" >>. (notExprFunc ()) |>> fun f -> Not f
                primaryFunc ()
            ])
    and primaryFunc () =
        delay (fun () ->
            choice [
                between (lexeme (pchar '(')) (lexeme (pchar ')')) (orExprFunc ())
                comparisonParser
            ])
    let orExpr = orExprFunc ()
    let parser = spaces >>. orExpr .>> spaces >>. eof
    match run parser text with
    | Success (filter, _, _) -> Ok filter
    | Failure (error, _, _) -> Error error.Message

let rec matches (filter: Filter) (row: Map<string, Literal>) : Result<bool, FilterError> =
    match filter with
    | Compare (field, comparison, literal) ->
        match row.TryFind field with
        | None -> Error (UnknownField field)
        | Some actual ->
            match actual, literal with
            | Literal.Number a, Literal.Number b ->
                let cmp = a.CompareTo b
                match comparison with
                | Equal -> Ok (cmp = 0)
                | Less -> Ok (cmp < 0)
                | Greater -> Ok (cmp > 0)
            | Literal.Text a, Literal.Text b ->
                let cmp = System.String.CompareOrdinal(a, b)
                match comparison with
                | Equal -> Ok (cmp = 0)
                | Less -> Ok (cmp < 0)
                | Greater -> Ok (cmp > 0)
            | Literal.Number _, Literal.Text _ | Literal.Text _, Literal.Number _ ->
                Error (TypeMismatch field)
    | Not sub ->
        match matches sub row with
        | Error e -> Error e
        | Ok b -> Ok (not b)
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
