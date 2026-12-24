module Solution

open Given

type ValidateBuilder() =
    member _.Return(value : 'a) : Result<'a, 'error list> =
        Ok value

    member _.ReturnFrom(result : Result<'a, 'error list>) : Result<'a, 'error list> =
        result

    member _.Bind
        (result : Result<'a, 'error list>,
         binder : 'a -> Result<'b, 'error list>) : Result<'b, 'error list> =
        match result with
        | Ok value -> binder value
        | Error issues -> Error issues

    member _.MergeSources
        (first : Result<'a, 'error list>,
         second : Result<'b, 'error list>) : Result<'a * 'b, 'error list> =
        match first, second with
        | Ok a, Ok b -> Ok (a, b)
        | Error firstIssues, Error secondIssues ->
            Error (firstIssues @ secondIssues)
        | Error issues, Ok _ -> Error issues
        | Ok _, Error issues -> Error issues

    member _.Zero() : Result<unit, 'error list> =
        Ok ()

    member _.Delay(f : unit -> 'a) : 'a =
        f()

let validate = ValidateBuilder()

let ensure (problem : 'problem) (condition : bool) :
    Result<unit, Issue<'problem> list> =
    if condition then
        Ok ()
    else
        Error [ { Path = []; Problem = problem } ]

let field (name : string) (check : Result<'a, Issue<'problem> list>) :
    Result<'a, Issue<'problem> list> =
    match check with
    | Ok value -> Ok value
    | Error issues ->
        issues
        |> List.map (fun issue -> { issue with Path = name :: issue.Path })
        |> Error

let each (f : 'item -> Result<'a, Issue<'problem> list>) (items : 'item list) :
    Result<'a list, Issue<'problem> list> =
    let rec loop index remaining values issueGroups =
        match remaining with
        | [] ->
            if List.isEmpty issueGroups then
                Ok (List.rev values)
            else
                issueGroups
                |> List.rev
                |> List.collect (fun group -> group)
                |> Error
        | item :: rest ->
            match f item with
            | Ok value ->
                loop (index + 1) rest (value :: values) issueGroups
            | Error issues ->
                let prefixed =
                    issues
                    |> List.map (fun issue ->
                        { issue with Path = string index :: issue.Path })
                loop (index + 1) rest values (prefixed :: issueGroups)

    loop 0 items [] []
