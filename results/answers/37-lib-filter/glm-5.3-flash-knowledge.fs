module Solution

open Given
open FParsec

let private reserved = set [ "and"; "or"; "not" ]

let private pidentifier =
    let isLetter c = c >= 'a' && c <= 'z'
    many1Satisfy isLetter
    |>> fun name ->
        if Set.contains name reserved then
            fail "reserved word"
        else
            name

let private pnumber =
    let isDigit c = c >= '0' && c <= '9'
    let digits = many1Satisfy isDigit
    optional '-' >>= fun sign ->
        digits |>> fun ds ->
            let n = if sign = Some '-' then "-" + ds else ds
            Number (int n)

let private ptext =
    between (pchar '\'') (pchar '\'') (manySatisfy (fun c -> c <> '\''))
    |>> Text

let private pliteral = pnumber <|> ptext

let private pcomparison =
    choice [
        pstring "=" >>% Equal
        pstring "<" >>% Less
        pstring ">" >>% Greater
    ]

let private pcompare =
    pidentifier .>> spaces1 .>>. pcomparison .>> spaces1 .>>. pliteral
    |>> fun ((field, cmp), lit) -> Compare (field, cmp, lit)

let rec private pexpr = por

and private por =
    pipe3 pand (spaces >>. pstring "or" .>> spaces1 >>. spaces) pand
        (fun l _ r -> Or (l, r))
    <|> pand
    |> fun p -> p

and private pand =
    pipe3 pnot (spaces >>. pstring "and" .>> spaces1 >>. spaces) pnot
        (fun l _ r -> And (l, r))
    <|> pnot

and private pnot =
    (pstring "not" .>> spaces1 .>> spaces >>= fun _ -> spaces >>. pnot |>> Not)
    <|> patom

and private patom =
    (pchar '(' .>> spaces >>= fun _ -> pexpr .>> spaces .>> pchar ')')
    <|> pcompare

let private pfilter =
    spaces >>. pexpr .>> spaces .>> eof

let parse (text: string) : Result<Filter, string> =
    match run pfilter text with
    | Success (f, _, _) -> Ok f
    | Failure (msg, _, _) -> Error msg

let rec matches (row: Map<string, Literal>) (filter: Filter) : Result<bool, FilterError> =
    match filter with
    | Compare (field, cmp, lit) ->
        match Map.tryFind field row with
        | None -> Error (UnknownField field)
        | Some value ->
            match value, lit with
            | Number a, Number b ->
                Ok (match cmp with
                    | Equal -> a = b
                    | Less -> a < b
                    | Greater -> a > b)
            | Text a, Text b ->
                Ok (match cmp with
                    | Equal -> a = b
                    | Less -> a < b
                    | Greater -> a > b)
            | _ -> Error (TypeMismatch field)
    | Not f -> matches row f |> Result.map not
    | And (l, r) ->
        match matches row l with
        | Error e -> Error e
        | Ok false -> Ok false
        | Ok true -> matches row r
    | Or (l, r) ->
        match matches row l with
        | Error e -> Error e
        | Ok true -> Ok true
        | Ok false -> matches row r
