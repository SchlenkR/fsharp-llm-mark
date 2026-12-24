module Solution

open Given

type ValidateBuilder() =
    member _.Return(x: 'a) : Result<'a, Issue<'p> list> = Ok x

    member _.ReturnFrom(x: Result<'a, Issue<'p> list>) : Result<'a, Issue<'p> list> = x

    member _.Bind(x: Result<'a, Issue<'p> list>, f: 'a -> Result<'b, Issue<'p> list>) : Result<'b, Issue<'p> list> =
        match x with
        | Ok value -> f value
        | Error issues -> Error issues

    member _.Delay(f: unit -> Result<'a, Issue<'p> list>) : Result<'a, Issue<'p> list> = f ()

    member _.Run(x: Result<'a, Issue<'p> list>) : Result<'a, Issue<'p> list> = x

    member _.Zero() : Result<unit, Issue<'p> list> = Ok ()

    member _.IfThenElse(b: bool, t: unit -> Result<'a, Issue<'p> list>, e: unit -> Result<'a, Issue<'p> list>) : Result<'a, Issue<'p> list> =
        if b then t () else e ()

    member _.And(x: unit -> Result<'a, Issue<'p> list>, y: unit -> Result<'b, Issue<'p> list>) : Result<'a * 'b, Issue<'p> list> =
        match x (), y () with
        | Ok a, Ok b -> Ok (a, b)
        | Error e1, Error e2 -> Error (e1 @ e2)
        | Error e, _ -> Error e
        | _, Error e -> Error e

let validate = ValidateBuilder()

let ensure (problem: 'problem) (condition: bool) : Result<unit, Issue<'problem> list> =
    if condition then
        Ok ()
    else
        Error [ { Path = []; Problem = problem } ]

let field (name: string) (check: Result<'a, Issue<'problem> list>) : Result<'a, Issue<'problem> list> =
    match check with
    | Ok value -> Ok value
    | Error issues -> Error (issues |> List.map (fun issue -> { issue with Path = name :: issue.Path }))

let each (f: 'a -> Result<'b, Issue<'problem> list>) (items: 'a list) : Result<'b list, Issue<'problem> list> =
    let results =
        items
        |> List.indexed
        |> List.map (fun (index, item) ->
            match f item with
            | Ok value -> Ok value
            | Error issues ->
                Error (issues |> List.map (fun issue -> { issue with Path = string index :: issue.Path })))

    let rec loop values issues results =
        match results with
        | [] ->
            match issues with
            | [] -> Ok (List.rev values)
            | _ -> Error (List.rev issues |> List.concat)
        | Ok value :: rest -> loop (value :: values) issues rest
        | Error errs :: rest -> loop values (errs :: issues) rest

    loop [] [] results
