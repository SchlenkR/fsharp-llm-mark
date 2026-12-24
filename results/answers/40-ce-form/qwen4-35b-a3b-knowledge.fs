module Solution

open Given

type ValidateBuilder() =
    member _.Bind(check: Result<'a, Issue<'error> list>, binder: 'a -> Result<'b, Issue<'error> list>) : Result<'b, Issue<'error> list> =
        match check with
        | Ok value -> binder value
        | Error issues -> Error issues

    member _.Return(value: 'a) : Result<'a, Issue<'error> list> =
        Ok value

    member _.ReturnFrom(check: Result<'a, Issue<'error> list>) : Result<'a, Issue<'error> list> =
        check

    member _.Zero() : Result<unit, Issue<'error> list> =
        Ok ()

    member _.Combine(first: Result<unit, Issue<'error> list>, second: Result<'a, Issue<'error> list>) : Result<'a, Issue<'error> list> =
        match first with
        | Ok () -> second
        | Error issues -> Error issues

    member _.Delay(thunk: unit -> Result<'a, Issue<'error> list>) : Result<'a, Issue<'error> list> =
        thunk ()

let validate = ValidateBuilder()

let ensure (problem: 'problem) (condition: bool) : Result<unit, Issue<'problem> list> =
    if condition then
        Ok ()
    else
        Error [ { Path = []; Problem = problem } ]

let field (name: string) (check: Result<'value, Issue<'problem> list>) : Result<'value, Issue<'problem> list> =
    match check with
    | Ok _ -> check
    | Error issues ->
        Error (List.map (fun issue -> { issue with Path = name :: issue.Path }) issues)

let each (check: 'item -> Result<'value, Issue<'problem> list>) (items: 'item list) : Result<'value list, Issue<'problem> list> =
    let evaluated = List.mapi (fun index item -> string index, check item) items
    let issues =
        List.collect (fun (index, result) ->
            match result with
            | Error found -> List.map (fun issue -> { issue with Path = index :: issue.Path }) found
            | Ok _ -> []) evaluated
    if List.isEmpty issues then
        Ok (List.choose (fun (_, result) ->
            match result with
            | Ok value -> Some value
            | Error _ -> None) evaluated)
    else
        Error issues
