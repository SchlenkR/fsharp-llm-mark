module Solution

open Given

type ValidateBuilder() =
    member _.Return(value: 'a) : Result<'a, Issue<'p> list> = Ok value
    member _.ReturnFrom(x: Result<'a, Issue<'p> list>) : Result<'a, Issue<'p> list> = x
    member _.Zero() : Result<unit, Issue<'p> list> = Ok ()
    member _.Delay(body: unit -> Result<'a, Issue<'p> list>) : Result<'a, Issue<'p> list> = body ()
    member _.Run(x: Result<'a, Issue<'p> list>) : Result<'a, Issue<'p> list> = x
    member _.Bind(x: Result<'a, Issue<'p> list>, next: 'a -> Result<'b, Issue<'p> list>) : Result<'b, Issue<'p> list> =
        match x with
        | Ok v -> next v
        | Error errs -> Error errs
    member _.BindReturn(x: Result<'a, Issue<'p> list>, f: 'a -> 'b) : Result<'b, Issue<'p> list> =
        match x with
        | Ok v -> Ok (f v)
        | Error errs -> Error errs
    member _.MergeSources(left: Result<'a, Issue<'p> list>, right: Result<'b, Issue<'p> list>) : Result<'a * 'b, Issue<'p> list> =
        match left, right with
        | Ok a, Ok b -> Ok (a, b)
        | Error e1, Error e2 -> Error (e1 @ e2)
        | Error e1, _ -> Error e1
        | _, Error e2 -> Error e2
    member _.Combine(first: Result<unit, Issue<'p> list>, rest: Result<'a, Issue<'p> list>) : Result<'a, Issue<'p> list> =
        match first with
        | Ok () -> rest
        | Error errs -> Error errs

let validate = ValidateBuilder()

let ensure (problem: 'problem) (condition: bool) : Result<unit, Issue<'problem> list> =
    if condition then Ok () else Error [ { Path = []; Problem = problem } ]

let field (name: string) (check: Result<'a, Issue<'p> list>) : Result<'a, Issue<'p> list> =
    match check with
    | Ok v -> Ok v
    | Error errs -> Error (errs |> List.map (fun e -> { e with Path = name :: e.Path }))

let each (f: 'item -> Result<'a, Issue<'p> list>) (items: 'item list) : Result<'a list, Issue<'p> list> =
    let results = items |> List.mapi (fun i item -> f item |> Result.mapError (List.map (fun e -> { e with Path = string i :: e.Path })))
    let errs = results |> List.collect (function Error e -> e | Ok _ -> [])
    if errs.IsEmpty then Ok (results |> List.map (function Ok v -> v | Error _ -> failwith "unreachable"))
    else Error errs
