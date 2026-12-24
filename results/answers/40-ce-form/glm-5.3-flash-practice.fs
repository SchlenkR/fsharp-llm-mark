module Solution

open Given

let ensure problem condition : Result<unit, Issue<'p> list> =
    if condition then Ok () else Error [{ Path = []; Problem = problem }]

let field name (check: Result<'a, Issue<'p> list>) : Result<'a, Issue<'p> list> =
    check |> Result.mapError (fun issues ->
        issues |> List.map (fun issue -> { issue with Path = name :: issue.Path }))

let each (f: 'a -> Result<'b, Issue<'p> list>) (items: 'a list) : Result<'b list, Issue<'p> list> =
    let folder index (acc: Result<'b list, Issue<'p> list>) (item: 'a) =
        match f item with
        | Ok value ->
            acc |> Result.map (fun values -> values @ [value])
        | Error issues ->
            let issues = issues |> List.map (fun issue -> { issue with Path = string index :: issue.Path })
            match acc with
            | Ok _ -> Error issues
            | Error accIssues -> Error (accIssues @ issues)
    let rec go index acc items =
        match items with
        | [] -> acc
        | item :: rest -> go (index + 1) (folder index acc item) rest
    go 0 (Ok []) items

type ValidateBuilder() =
    member _.Return(value: 'a) : Result<'a, Issue<'p> list> = Ok value
    member _.ReturnFrom(check: Result<'a, Issue<'p> list>) = check
    member _.Zero() : Result<unit, Issue<'p> list> = Ok ()
    member _.Bind(source: Result<'a, Issue<'p> list>, next: 'a -> Result<'b, Issue<'p> list>) : Result<'b, Issue<'p> list> =
        match source with
        | Ok value -> next value
        | Error issues -> Error issues
    member _.BindReturn(source: Result<'a, Issue<'p> list>, convert: 'a -> 'b) : Result<'b, Issue<'p> list> =
        source |> Result.map convert
    member _.MergeSources(left: Result<'a, Issue<'p> list>, right: Result<'b, Issue<'p> list>) : Result<'a * 'b, Issue<'p> list> =
        match left, right with
        | Ok a, Ok b -> Ok (a, b)
        | Error l, Ok _ -> Error l
        | Ok _, Error r -> Error r
        | Error l, Error r -> Error (l @ r)
    member _.Delay(body: unit -> Result<'a, Issue<'p> list>) = body
    member _.Run(body: unit -> Result<'a, Issue<'p> list>) = body ()
    member _.Combine(first: Result<unit, Issue<'p> list>, rest: unit -> Result<'a, Issue<'p> list>) : Result<'a, Issue<'p> list> =
        match first with
        | Ok () -> rest ()
        | Error issues -> Error issues

let validate = ValidateBuilder()
