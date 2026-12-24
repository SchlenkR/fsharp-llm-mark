module Solution

open Given

let ensure (problem: 'problem) (condition: bool) : Result<unit, Issue<'problem> list> =
    if condition then Ok ()
    else Error [ { Path = []; Problem = problem } ]

let field (name: string) (check: Result<'a, Issue<'problem> list>) : Result<'a, Issue<'problem> list> =
    check
    |> Result.mapError (List.map (fun issue -> { issue with Path = name :: issue.Path }))

let each (f: 'a -> Result<'b, Issue<'problem> list>) (items: 'a list) : Result<'b list, Issue<'problem> list> =
    let mutable values = []
    let mutable errors = []
    let mutable failed = false
    let mutable index = 0
    for item in items do
        match f item with
        | Ok value -> values <- value :: values
        | Error issues ->
            failed <- true
            for issue in issues do
                errors <- { issue with Path = string index :: issue.Path } :: errors
        index <- index + 1
    if failed then Error (List.rev errors)
    else Ok (List.rev values)

type ValidateBuilder() =
    member _.Return(value: 'a) : Result<'a, Issue<'problem> list> = Ok value

    member _.ReturnFrom(check: Result<'a, Issue<'problem> list>) : Result<'a, Issue<'problem> list> = check

    member _.Bind
        (check: Result<'a, Issue<'problem> list>, next: 'a -> Result<'b, Issue<'problem> list>)
        : Result<'b, Issue<'problem> list> =
        match check with
        | Ok value -> next value
        | Error issues -> Error issues

    member _.BindReturn
        (check: Result<'a, Issue<'problem> list>, mapping: 'a -> 'b)
        : Result<'b, Issue<'problem> list> =
        match check with
        | Ok value -> Ok (mapping value)
        | Error issues -> Error issues

    member _.MergeSources
        (left: Result<'a, Issue<'problem> list>, right: Result<'b, Issue<'problem> list>)
        : Result<'a * 'b, Issue<'problem> list> =
        match left, right with
        | Ok a, Ok b -> Ok (a, b)
        | Error e, Ok _ -> Error e
        | Ok _, Error e -> Error e
        | Error e1, Error e2 -> Error (e1 @ e2)

    member _.Zero() : Result<unit, Issue<'problem> list> = Ok ()

    member _.Delay(body: unit -> Result<'a, Issue<'problem> list>) = body

    member _.Run(body: unit -> Result<'a, Issue<'problem> list>) : Result<'a, Issue<'problem> list> = body ()

    member _.Combine
        (first: Result<unit, Issue<'problem> list>, rest: unit -> Result<'a, Issue<'problem> list>)
        : Result<'a, Issue<'problem> list> =
        match first with
        | Ok () -> rest ()
        | Error issues -> Error issues

let validate = ValidateBuilder()
