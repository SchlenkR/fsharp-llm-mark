module Solution

open Given

let ensure (problem: 'p) (condition: bool) : Result<unit, Issue<'p> list> =
    if condition then Ok ()
    else Error [ { Path = []; Problem = problem } ]

let field (name: string) (check: Result<'a, Issue<'p> list>) : Result<'a, Issue<'p> list> =
    match check with
    | Ok v -> Ok v
    | Error issues -> Error (issues |> List.map (fun issue -> { issue with Path = name :: issue.Path }))

let each (f: 'a -> Result<'b, Issue<'p> list>) (xs: 'a list) : Result<'b list, Issue<'p> list> =
    let results =
        xs
        |> List.mapi (fun i x ->
            match f x with
            | Ok v -> Ok v
            | Error issues ->
                Error (issues |> List.map (fun issue -> { issue with Path = string i :: issue.Path }))
        )
    let issues = results |> List.collect (function Error e -> e | Ok _ -> [])
    if issues.IsEmpty then
        Ok (results |> List.choose (function Ok v -> Some v | Error _ -> None))
    else
        Error issues

type ValidateBuilder() =
    member _.Bind(m: Result<'a, Issue<'p> list>, f: 'a -> Result<'b, Issue<'p> list>) : Result<'b, Issue<'p> list> =
        match m with
        | Ok v -> f v
        | Error e -> Error e

    member _.Return(x: 'a) : Result<'a, Issue<'p> list> = Ok x

    member _.ReturnFrom(m: Result<'a, Issue<'p> list>) : Result<'a, Issue<'p> list> = m

    member _.MergeSources(a: Result<'a, Issue<'p> list>, b: Result<'b, Issue<'p> list>) : Result<'a * 'b, Issue<'p> list> =
        match a, b with
        | Ok x, Ok y -> Ok (x, y)
        | Error e1, Ok _ -> Error e1
        | Ok _, Error e2 -> Error e2
        | Error e1, Error e2 -> Error (e1 @ e2)

    member _.BindReturn(m: Result<'a, Issue<'p> list>, f: 'a -> 'b) : Result<'b, Issue<'p> list> =
        match m with
        | Ok v -> Ok (f v)
        | Error e -> Error e

    member _.Zero() : Result<unit, Issue<'p> list> = Ok ()

    member _.Combine(a: Result<unit, Issue<'p> list>, b: Result<'a, Issue<'p> list>) : Result<'a, Issue<'p> list> =
        match a with
        | Ok () -> b
        | Error e -> Error e

let validate = ValidateBuilder()
