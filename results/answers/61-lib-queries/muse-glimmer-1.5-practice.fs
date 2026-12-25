module Solution

open Given
open FParsec

let ws : Parser<unit, unit> = spaces

let fieldName : Parser<string, unit> =
    (many1SatisfyL isAsciiLower "field name"
     >>= fun name ->
         if name = "and" || name = "or" || name = "not" then
             fail "reserved word"
         else
             preturn name)
    .>> ws

let comparisonOp : Parser<Comparison, unit> =
    (choice [ stringReturn "=" Equal
              stringReturn "<" Less
              stringReturn ">" Greater ])
    .>> ws

let pNumber : Parser<Literal, unit> =
    (tuple2 (opt (pchar '-')) (many1SatisfyL isDigit "number")
     >>= fun (sign, digits) ->
         let text =
             match sign with
             | Some _ -> "-" + digits
             | None -> digits
         match System.Int32.TryParse(text) with
         | true, value -> preturn (Literal.Number value)
         | false, _ -> fail "integer out of range")
    .>> ws

let pText : Parser<Literal, unit> =
    fun stream ->
        if not (stream.Skip('\'')) then
            Reply(Error, expectedString "'")
        else
            let sb = System.Text.StringBuilder()
            let mutable finished = false
            let mutable closed = false
            while not finished do
                if stream.IsEndOfStream then
                    finished <- true
                    closed <- false
                elif stream.Peek() = '\'' then
                    stream.Skip()
                    finished <- true
                    closed <- true
                else
                    sb.Append(stream.Peek()) |> ignore
                    stream.Skip()
            if closed then
                Reply(Literal.Text (sb.ToString()))
            else
                Reply(Error, expectedString "'")

let literalParser : Parser<Literal, unit> = (choice [ pNumber; pText ]) .>> ws

let comparisonParser : Parser<Filter, unit> =
    pipe3 fieldName comparisonOp literalParser (fun field op lit -> Compare(field, op, lit))

let keyword (kw: string) : Parser<unit, unit> =
    attempt (skipString kw .>> notFollowedBy asciiLower .>> ws)

let pExpr, pExprRef = createParserForwardedToRef<Filter, unit>()
let pAnd, pAndRef = createParserForwardedToRef<Filter, unit>()
let pNot, pNotRef = createParserForwardedToRef<Filter, unit>()
let pPrimary, pPrimaryRef = createParserForwardedToRef<Filter, unit>()

do
    pPrimaryRef :=
        choice [ skipChar '(' .>> ws >>. pExpr .>> skipChar ')' .>> ws
                 comparisonParser ]

do
    pNotRef := choice [ (keyword "not" >>. pNot) |>> Not; pPrimary ]

do
    pAndRef := chainl1 pNot (keyword "and" >>% (fun left right -> And(left, right)))

do
    pExprRef := chainl1 pAnd (keyword "or" >>% (fun left right -> Or(left, right)))

let pFilter : Parser<Filter, unit> = ws >>. pExpr .>> eof

let parse (text: string) : Result<Filter, string> =
    match run pFilter text with
    | Success(result, _, _) -> Result.Ok result
    | Failure(errorMsg, _, _) -> Result.Error errorMsg

let rec matches (filter: Filter) (row: Map<string, Literal>) : Result<bool, FilterError> =
    match filter with
    | Compare(field, comparison, literal) ->
        match Map.tryFind field row with
        | None -> Result.Error (UnknownField field)
        | Some value ->
            match value, literal with
            | Literal.Number n1, Literal.Number n2 ->
                match comparison with
                | Equal -> Result.Ok (n1 = n2)
                | Less -> Result.Ok (n1 < n2)
                | Greater -> Result.Ok (n1 > n2)
            | Literal.Text t1, Literal.Text t2 ->
                let cmp = System.String.CompareOrdinal(t1, t2)
                match comparison with
                | Equal -> Result.Ok (cmp = 0)
                | Less -> Result.Ok (cmp < 0)
                | Greater -> Result.Ok (cmp > 0)
            | Literal.Number _, Literal.Text _ -> Result.Error (TypeMismatch field)
            | Literal.Text _, Literal.Number _ -> Result.Error (TypeMismatch field)
    | Not inner ->
        match matches inner row with
        | Result.Ok b -> Result.Ok (not b)
        | Result.Error e -> Result.Error e
    | And(left, right) ->
        match matches left row with
        | Result.Ok false -> Result.Ok false
        | Result.Ok true -> matches right row
        | Result.Error e -> Result.Error e
    | Or(left, right) ->
        match matches left row with
        | Result.Ok true -> Result.Ok true
        | Result.Ok false -> matches right row
        | Result.Error e -> Result.Error e
