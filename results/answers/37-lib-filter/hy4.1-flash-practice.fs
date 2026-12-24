module Solution

open System
open System.Globalization
open System.Text
open FParsec
open Given

type P<'t> = Parser<'t, unit>

let ws : P<unit> = skipMany (pchar ' ')

let fieldName : P<string> =
    fun stream ->
        let state = stream.State
        let sb = StringBuilder()
        let mutable c = stream.Peek()
        while c >= 'a' && c <= 'z' do
            sb.Append(c) |> ignore
            stream.Skip()
            c <- stream.Peek()
        let name = sb.ToString()
        if name.Length = 0 then
            Reply(ReplyStatus.Error, expected "field name")
        elif name = "and" || name = "or" || name = "not" then
            stream.BacktrackTo(state)
            Reply(ReplyStatus.Error, expected "field name")
        else
            Reply(name)

let keyword (s: string) : P<unit> =
    fun stream ->
        let state = stream.State
        if stream.Skip(s) then
            let c = stream.Peek()
            if c >= 'a' && c <= 'z' then
                stream.BacktrackTo(state)
                Reply(ReplyStatus.Error, expected s)
            else
                Reply(())
        else
            Reply(ReplyStatus.Error, expected s)

let intLiteral : P<Literal> =
    fun stream ->
        let state = stream.State
        let sb = StringBuilder()
        if stream.Peek() = '-' then
            sb.Append(stream.Read()) |> ignore
        let mutable c = stream.Peek()
        if c < '0' || c > '9' then
            stream.BacktrackTo(state)
            Reply(ReplyStatus.Error, expected "integer literal")
        else
            while c >= '0' && c <= '9' do
                sb.Append(stream.Read()) |> ignore
                c <- stream.Peek()
            match System.Int32.TryParse(sb.ToString(), NumberStyles.AllowLeadingSign, CultureInfo.InvariantCulture) with
            | true, value -> Reply(Number value)
            | false, _ ->
                stream.BacktrackTo(state)
                Reply(ReplyStatus.Error, messageError "integer literal out of range")

let textLiteral : P<Literal> =
    fun stream ->
        if not (stream.Skip('\'')) then
            Reply(ReplyStatus.Error, expected "'")
        else
            let sb = StringBuilder()
            let mutable status = 0
            while status = 0 do
                if stream.IsEndOfStream then
                    status <- 2
                else
                    let c = stream.Read()
                    if c = '\'' then
                        status <- 1
                    elif c = '\r' then
                        sb.Append('\r') |> ignore
                        if stream.Peek() = '\n' then
                            sb.Append(stream.Read()) |> ignore
                        stream.RegisterNewline() |> ignore
                    elif c = '\n' then
                        sb.Append('\n') |> ignore
                        stream.RegisterNewline() |> ignore
                    else
                        sb.Append(c) |> ignore
            if status = 1 then
                Reply(Text (sb.ToString()))
            else
                Reply(ReplyStatus.Error, expected "'")

let literal : P<Literal> = intLiteral <|> textLiteral

let comparisonOperator : P<Comparison> =
    choice [
        pchar '=' >>% Equal
        pchar '<' >>% Less
        pchar '>' >>% Greater
    ]

let comparison : P<Filter> =
    pipe3 (fieldName .>> ws)
          (comparisonOperator .>> ws)
          (literal .>> ws)
          (fun field op value -> Compare (field, op, value))

let expr, exprRef = createParserForwardedToRef<Filter, unit>()

let parenthesized : P<Filter> =
    between (pchar '(' .>> ws) (pchar ')' .>> ws) expr

let primary : P<Filter> = comparison <|> parenthesized

let notExpr : P<Filter> =
    pipe2 (many (keyword "not" .>> ws)) primary
          (fun nots f -> List.foldBack (fun _ acc -> Not acc) nots f)

let andOp : P<Filter -> Filter -> Filter> =
    (keyword "and" .>> ws) >>% (fun left right -> And (left, right))

let orOp : P<Filter -> Filter -> Filter> =
    (keyword "or" .>> ws) >>% (fun left right -> Or (left, right))

let andExpr : P<Filter> = chainl1 notExpr andOp
let orExpr : P<Filter> = chainl1 andExpr orOp

do exprRef := orExpr

let filterParser : P<Filter> = ws >>. expr .>> eof

let parse (text: string) : Result<Filter, string> =
    match run filterParser text with
    | Success (result, _, _) -> Result.Ok result
    | Failure (message, _, _) -> Result.Error message

let matches (row: Map<string, Literal>) (filter: Filter) : Result<bool, FilterError> =
    let rec eval f =
        match f with
        | Compare (field, op, expected) ->
            match Map.tryFind field row with
            | None -> Result.Error (UnknownField field)
            | Some actual ->
                match actual, expected with
                | Number left, Number right ->
                    match op with
                    | Equal -> Result.Ok (left = right)
                    | Less -> Result.Ok (left < right)
                    | Greater -> Result.Ok (left > right)
                | Text left, Text right ->
                    let cmp = System.String.CompareOrdinal(left, right)
                    match op with
                    | Equal -> Result.Ok (cmp = 0)
                    | Less -> Result.Ok (cmp < 0)
                    | Greater -> Result.Ok (cmp > 0)
                | Number _, Text _ -> Result.Error (TypeMismatch field)
                | Text _, Number _ -> Result.Error (TypeMismatch field)
        | Not inner ->
            match eval inner with
            | Result.Ok b -> Result.Ok (not b)
            | Result.Error e -> Result.Error e
        | And (left, right) ->
            match eval left with
            | Result.Error e -> Result.Error e
            | Result.Ok false -> Result.Ok false
            | Result.Ok true -> eval right
        | Or (left, right) ->
            match eval left with
            | Result.Error e -> Result.Error e
            | Result.Ok true -> Result.Ok true
            | Result.Ok false -> eval right
    eval filter
