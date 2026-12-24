module Solution

open Given

type ValidateBuilder() =
    member _.Bind(result: Result<'a, Issue<'p> list>, f: 'a -> Result<'b, Issue<'p> list>) : Result<'b, Issue<'p> list> =
        match result with
        | Ok v -> f v
        | Error issues -> Error issues

    member _.Return(x: 'a) : Result<'a, Issue<'p> list> = Ok x

    member _.ReturnFrom(result: Result<'a, Issue<'p> list>) : Result<'a, Issue<'p> list> = result

    member _.Zero() : Result<unit, Issue<'p> list> = Ok ()

    member _.MergeSources(a: Result<'a, Issue<'p> list>, b: Result<'b, Issue<'p> list>) : Result<'a * 'b, Issue<'p> list> =
        match a, b with
        | Ok va, Ok vb -> Ok(va, vb)
        | Error ea, Error eb -> Error(ea @ eb)
        | Error ea, _ -> Error ea
        | _, Error eb -> Error eb

    member _.MergeSources2(a, b, c) = MergeSources(MergeSources(a, b), c)

    member _.MergeSources3(a, b, c, d) = MergeSources(MergeSources(MergeSources(a, b), c), d)

let validate = ValidateBuilder()

let ensure (problem: 'problem) (condition: bool) : Result<unit, Issue<'problem> list> =
    if condition then Ok () else Error [ { Path = []; Problem = problem } ]

let field (name: string) (check: Result<'a, Issue<'problem> list>) : Result<'a, Issue<'problem> list> =
    match check with
    | Ok v -> Ok v
    | Error issues ->
        Error
            [ for issue in issues -> { Path = name :: issue.Path; Problem = issue.Problem } ]

let each (checkItem: 'a -> Result<'b, Issue<'problem> list>) (items: 'a list) : Result<'b list, Issue<'problem> list> =
    let step (acc: Result<'b list, Issue<'problem> list>) (index: int, item: 'a) =
        match acc, checkItem item with
        | Ok vs, Ok v -> Ok (v :: vs)
        | Error es, Error e -> Error (es @ e)
        | Error es, _ -> Error es
        | _, Error e -> Error e

    let indexed = List.indexed items

    match List.fold step (Ok []) indexed with
    | Ok vs -> Ok (List.rev vs)
    | Error e -> Error e
